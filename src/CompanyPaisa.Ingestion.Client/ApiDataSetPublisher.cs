using System.Security.Cryptography;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Sqlite;

namespace CompanyPaisa.Ingestion.Client;

/// <param name="Folder">Holds a copy of the published database between runs, so it is downloaded only when it changed.</param>
/// <param name="Version">The worker's version, named in each batch.</param>
/// <param name="RetryAfter">The waits before trying again when the server can't be reached.</param>
public sealed record PublisherSettings(string Folder, string Version, IReadOnlyList<TimeSpan>? RetryAfter = null)
{
    public IReadOnlyList<TimeSpan> Waits => RetryAfter ?? [.. new[] { 5, 15, 60, 120, 300 }.Select(s => TimeSpan.FromSeconds(s))];
}

/// <summary>
/// Publishes through the ingestion API: compares the database with the published one, sends the differences, then downloads
/// the result and compares again. Nothing has to be remembered between runs: whatever an earlier run couldn't send is
/// still a difference in the next one.
/// </summary>
public sealed class ApiDataSetPublisher(IIngestionApi api, PublisherSettings settings) : IPublishedData
{
    private string Published => Path.Combine(settings.Folder, "published.db");

    public async Task<string> DownloadAsync(string database, Action<string> log, CancellationToken ct = default)
    {
        Directory.CreateDirectory(settings.Folder);
        await SyncAsync(log, ct);
        File.Copy(Published, database, overwrite: true);
        return LocalRevision()!;
    }

    public Task<PublishResult> PublishAsync(string database, string job, Action<string> log, CancellationToken ct = default) => PublishAsync(database, null, job, log, ct);

    async Task<PublishResult> IPublishedData.PublishAsync(string database, string basedOn, string job, Action<string> log, CancellationToken ct) =>
        await PublishAsync(database, basedOn, job, log, ct);

    private async Task<PublishResult> PublishAsync(string database, string? basedOn, string job, Action<string> log, CancellationToken ct)
    {
        Directory.CreateDirectory(settings.Folder);
        var mine = Path.Combine(settings.Folder, "mine.db");
        var batch = Path.Combine(settings.Folder, "changes.batch");
        try
        {
            File.Copy(database, mine, overwrite: true);
            SqliteDataStore.Upgrade(mine);
            await SyncAsync(log, ct);
            // The batch names this revision, so the server refuses it too if the data moves on from here.
            if (basedOn is not null && LocalRevision() is var now && now != basedOn)
                throw new BatchRefusedException(RefusalCode.StaleRevision, $"This work started from revision {basedOn}, the published data is at {now}.");
            var (id, changes) = Compare(mine, batch, job);
            if (changes == 0)
            {
                var same = DataSetState.Revision(Published)!;
                log($"Nothing to send: revision {same} is the same in every table.");
                return new PublishResult(same, 0, new Dictionary<string, TableCounts>());
            }

            log($"Sending {changes:N0} changes ({new FileInfo(batch).Length / 1024.0:N0} KB) as batch {id:D}.");
            var result = await SendAsync(id, batch, log, ct);
            foreach (var (table, c) in result.Tables.OrderBy(t => t.Key, StringComparer.Ordinal))
                log($"  {table}: {c.Added:N0} added, {c.Changed:N0} changed, {c.Removed:N0} removed");

            await SyncAsync(log, ct);
            if (Compare(mine, batch, job).Changes is > 0 and var left)
                throw new InvalidOperationException($"Revision {DataSetState.Revision(Published)} still differs from this database in {left:N0} places after the update.");
            log($"Checked: revision {result.Revision} is the same as this database in every table.");
            return new PublishResult(result.Revision, changes, result.Tables);
        }
        finally
        {
            File.Delete(mine);
            File.Delete(batch);
        }
    }

    /// <summary>Makes the local copy the published revision.</summary>
    private async Task SyncAsync(Action<string> log, CancellationToken ct)
    {
        var revision = await RetryAsync(() => api.CurrentRevisionAsync(ct), log, ct);
        if (LocalRevision() == revision) return;
        var incoming = Published + ".incoming";
        try
        {
            var downloaded = await RetryAsync(() => api.DownloadSnapshotAsync(incoming, ct), log, ct);
            if (DataSetState.Revision(incoming) != downloaded) throw new InvalidDataException($"The downloaded copy isn't revision {downloaded}.");
            SqliteDataStore.Upgrade(incoming);
            File.Move(incoming, Published, overwrite: true);
            log($"Downloaded revision {downloaded}.");
        }
        finally
        {
            File.Delete(incoming);
        }
    }

    private string? LocalRevision()
    {
        if (!File.Exists(Published)) return null;
        try { return DataSetState.Revision(Published); }
        catch (Microsoft.Data.Sqlite.SqliteException) { return null; }   // damaged: download it again
    }

    /// <summary>
    /// Writes the batch. Its id comes from its content, so the same changes keep the same id in a later run, and an OK given
    /// in the console for a refused batch still counts.
    /// </summary>
    private (Guid Id, int Changes) Compare(string mine, string batch, string job)
    {
        int changes;
        using (var file = File.Create(batch)) changes = DataSetComparer.WriteBatch(Published, mine, file, job, settings.Version);
        using var written = File.OpenRead(batch);
        return (new Guid(SHA256.HashData(written).AsSpan(0, 16)), changes);
    }

    private async Task<BatchResult> SendAsync(Guid id, string batch, Action<string> log, CancellationToken ct)
    {
        var again = false;
        return await RetryAsync(async () =>
        {
            // The answer may have been lost on the way, or taken longer than Cloudflare waits: ask before sending it all again.
            if (again && await api.FindAsync(id, ct) is { } done) return done;
            again = true;
            return await api.SendAsync(id, batch, ct);
        }, log, ct);
    }

    private async Task<T> RetryAsync<T>(Func<Task<T>> call, Action<string> log, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            try { return await call(); }
            catch (Exception ex) when (attempt < settings.Waits.Count && !ct.IsCancellationRequested && MayPass(ex))
            {
                log($"{ex.Message} Trying again in {settings.Waits[attempt].TotalSeconds:N0} seconds.");
                await Task.Delay(settings.Waits[attempt], ct);
            }
        }
    }

    /// <summary>No connection, a timeout, a busy server or a fault there. A refusal, or a key that isn't accepted, won't change by asking again.</summary>
    private static bool MayPass(Exception ex) => ex switch
    {
        HttpRequestException { StatusCode: null } or IOException or TaskCanceledException => true,
        HttpRequestException { StatusCode: { } status } => (int)status is >= 500 or 408 or 429,
        _ => false
    };
}
