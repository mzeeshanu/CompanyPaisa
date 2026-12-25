using System.Security.Cryptography;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Data;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Ingestion;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Ingestion.Sqlite;

/// <summary>
/// The published data set as one SQLite file. A batch is applied to a copy, the copy is checked with the site's own rules,
/// and only then does it take the file's place in one move. The file itself is never written to, so whatever goes wrong, and
/// whenever, the last good data is still there.
/// </summary>
public sealed class SqliteDataSetIngestor(IOptions<IngestionOptions> options, IFilePathResolver paths, IClock clock, IBatchJournal journal,
    ILogger<SqliteDataSetIngestor> logger) : IDataSetIngestor, IDisposable
{
    private readonly IngestionOptions _o = options.Value;
    private readonly string _live = paths.Resolve(options.Value.DatabasePath);
    private readonly SemaphoreSlim _gate = new(1, 1);   // one batch, or one copy of the file, at a time
    private bool _ready;
    private bool _loaded;   // the whole data set was read, to check it

    private string Staging => _live + ".incoming";

    public Task<string> CurrentRevisionAsync(CancellationToken ct = default) => Alone(() =>
    {
        using var db = Sql.Open(_live, readOnly: true);
        return DataSetState.Revision(db)!;
    }, ct);

    public Task<BatchResult?> FindAsync(string batchId, CancellationToken ct = default) => Alone(() =>
    {
        using var db = Sql.Open(_live, readOnly: true);
        return DataSetState.Find(db, batchId)?.Result;
    }, ct);

    public Task<(string Revision, Stream Database)> SnapshotAsync(CancellationToken ct = default) => Alone(() =>
    {
        // A copy, so a slow download never holds up a batch or sees one arrive half way.
        var copy = $"{_live}.{Guid.NewGuid():N}.snapshot";
        File.Copy(_live, copy);
        Stream stream = new FileStream(copy, FileMode.Open, FileAccess.Read, FileShare.Delete, 1 << 16, FileOptions.DeleteOnClose | FileOptions.Asynchronous);
        try { return (DataSetState.Revision(_live)!, stream); }
        catch { stream.Dispose(); throw; }
    }, ct);

    public async Task<BatchResult> ApplyAsync(IncomingBatch batch, CancellationToken ct = default)
    {
        string? job = null;
        try
        {
            var result = await Alone(() => Apply(batch, h => job = h.Job), ct);
            journal.Record(new BatchAttempt(batch.BatchId, batch.ContentHash, batch.Worker, job, clock.UtcNow,
                result.Repeated ? "repeated" : result.Changed ? "applied" : "unchanged", result.Revision));
            logger.LogInformation("Batch {Batch} from {Worker}: {Outcome}, revision {Revision}", batch.BatchId, batch.Worker,
                result.Repeated ? "already applied" : result.Changed ? "applied" : "nothing new", result.Revision);
            return result;
        }
        catch (BatchRefusedException ex)
        {
            journal.Record(new BatchAttempt(batch.BatchId, batch.ContentHash, batch.Worker, job, clock.UtcNow, ex.Code.ToString(), ex.Message));
            logger.LogWarning("Batch {Batch} from {Worker} refused ({Code}): {Reason}", batch.BatchId, batch.Worker, ex.Code, ex.Message);
            throw;
        }
    }

    private BatchResult Apply(IncomingBatch batch, Action<BatchHeader> read)
    {
        string current;
        using (var db = Sql.Open(_live, readOnly: true))
        {
            // Before anything else: a repeat is answered even though the data has moved on because of it.
            if (DataSetState.Find(db, batch.BatchId) is { } earlier)
                return earlier.ContentHash == batch.ContentHash
                    ? earlier.Result
                    : throw new BatchRefusedException(RefusalCode.BatchIdReused, $"Batch {batch.BatchId} was already applied with other content.");
            current = DataSetState.Revision(db)!;
        }

        using var file = File.OpenRead(batch.Path);
        var (header, changes) = BatchFormat.Read(file, _o.MaxUnpackedMegabytes * 1024L * 1024L);
        read(header);
        if (header.SchemaVersion is not (SqliteDataStore.SchemaVersion or SqliteDataStore.SchemaVersion - 1))
            throw new BatchRefusedException(RefusalCode.UnsupportedSchema, $"The batch uses database layout {header.SchemaVersion}, the site {SqliteDataStore.SchemaVersion}.");
        if (header.BaseRevision != current)
            throw new BatchRefusedException(RefusalCode.StaleRevision, $"The batch builds on revision {header.BaseRevision}, the data is at {current}.");

        try
        {
            File.Copy(_live, Staging, overwrite: true);
            var result = WriteStaging(batch, header, changes, current);
            if (!result.Changed) return result;
            Check();
            KeepRevision(current);
            File.Move(Staging, _live, overwrite: true);
            return result;
        }
        finally
        {
            File.Delete(Staging);
        }
    }

    private BatchResult WriteStaging(IncomingBatch batch, BatchHeader header, IEnumerable<Change> changes, string current)
    {
        try
        {
            using var db = Sql.Open(Staging);
            // Links to filings are checked once, below: checked row by row, each filing removed means reading four tables.
            Sql.Execute(db, "PRAGMA foreign_keys = OFF");
            using var tx = db.BeginTransaction();
            using var writer = new BatchWriter(db, header);
            foreach (var change in changes) writer.Apply(change);

            var total = writer.Counts.Values.Aggregate(TableCounts.None, (a, b) => a + b);
            var changed = total.Added + total.Changed + total.Removed > 0;
            var result = new BatchResult(batch.BatchId, changed, changed ? DataSetState.Next(current, batch.ContentHash) : current, clock.UtcNow, writer.Counts);
            if (!changed) return result;

            GuardRemovals(db, batch, writer);
            Sql.Execute(db, """
                DELETE FROM filings WHERE id NOT IN (
                    SELECT filing_id FROM financials WHERE filing_id IS NOT NULL
                    UNION SELECT filing_id FROM executive_compensation WHERE filing_id IS NOT NULL
                    UNION SELECT filing_id FROM new_executives WHERE filing_id IS NOT NULL
                    UNION SELECT filing_id FROM worker_pay WHERE filing_id IS NOT NULL)
                """);
            if (Sql.Rows(db, "PRAGMA foreign_key_check").Count > 0)
                throw new InvalidOperationException("A row points to a filing that isn't there.");   // a fault here, not in the batch
            DataSetState.Record(db, batch, header, result);
            tx.Commit();
            return result;
        }
        // A broken constraint (a value missing, a fact twice) is the batch's; a full disk or a damaged file is ours.
        catch (SqliteException ex) when (ex.SqliteErrorCode is 19 or 20)
        {
            throw new BatchRefusedException(RefusalCode.ChecksFailed, $"The database refused a row: {ex.Message}", ex);
        }
    }

    /// <summary>A half-read source looks like companies and years that went. Real updates remove few rows.</summary>
    private void GuardRemovals(SqliteConnection db, IncomingBatch batch, BatchWriter writer)
    {
        var removed = writer.Removed;
        var tooMany = new List<string>();
        foreach (var ((table, market), rows) in removed)
        {
            var left = market.Length > 0 ? Sql.Number(db, $"SELECT count(*) FROM {table} WHERE market = $0", market) : Sql.Number(db, $"SELECT count(*) FROM {table}");
            var allowed = Math.Max(_o.AlwaysRemovable, (left + rows) * _o.MaxRemovedPercent / 100);
            var lost = FactTables.Find(table)!.Rolling ? rows - writer.Added.GetValueOrDefault((table, market)) : rows;
            if (lost > allowed) tooMany.Add($"{rows:N0} of {left + rows:N0} rows of {table}{(market.Length > 0 ? $" ({market})" : "")}");
        }
        var companies = removed.Where(r => r.Key.Table == "companies").Sum(r => r.Value);
        if (companies > _o.MaxRemovedCompanies) tooMany.Add($"{companies:N0} companies");
        if (tooMany.Count > 0 && !journal.RemovalsAllowed(batch.BatchId, batch.ContentHash))
            throw new BatchRefusedException(RefusalCode.TooManyRemovals, $"The batch removes {string.Join(", ", tooMany)}. Allow it in the console if that is right.");
    }

    /// <summary>The site must be able to load the result: the rules it applies when it starts.</summary>
    private void Check()
    {
        try { CheckRules("the batch"); }
        catch (Exception ex) when (ex is DataLoadException or FormatException or InvalidCastException or ArgumentException or OverflowException or System.Text.Json.JsonException)
        {
            throw new BatchRefusedException(RefusalCode.ChecksFailed, ex.Message, ex);
        }
    }

    private void KeepRevision(string revision)
    {
        if (_o.RevisionsKept == 0) return;
        var folder = _live + ".revisions";
        Directory.CreateDirectory(folder);
        File.Copy(_live, Path.Combine(folder, $"{revision}.db"), overwrite: true);
        foreach (var old in Directory.GetFiles(folder, "*.db").OrderByDescending(Number).Skip(_o.RevisionsKept)) File.Delete(old);

        static int Number(string path) => int.TryParse(Path.GetFileName(path).Split('-')[0], out var n) ? n : -1;
    }

    /// <summary>Runs the work off the request's thread, with nothing else touching the file.</summary>
    private async Task<T> Alone<T>(Func<T> work, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        // Once started it finishes: a dropped connection must not decide how far a batch got.
        try { return await Task.Run(() => { EnsureReady(); return work(); }, CancellationToken.None); }
        finally
        {
            GiveMemoryBack();
            _gate.Release();
        }
    }

    private void CheckRules(string source)
    {
        _loaded = true;
        DataRules.Check(SqliteDataStore.Read(Staging, clock.UtcNow), source);
    }

    /// <summary>
    /// Checking loads a second copy of the whole data set. .NET would keep that space until the next restart, and the host
    /// bills for it (CP-176). Everything pauses for a moment, at most once per update.
    /// </summary>
    private void GiveMemoryBack()
    {
        if (!_loaded) return;
        _loaded = false;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
    }

    private void EnsureReady()
    {
        if (_ready) return;
        Directory.CreateDirectory(Path.GetDirectoryName(_live)!);
        foreach (var left in Directory.GetFiles(Path.GetDirectoryName(_live)!, Path.GetFileName(_live) + ".*.snapshot")) File.Delete(left);
        if (File.Exists(_live) && IsPrepared()) { _ready = true; return; }
        // New, or from an older version of the site: prepared on a copy, like everything else.
        var source = File.Exists(_live) ? _live : paths.Resolve(_o.SeedPath);
        try
        {
            File.Copy(source, Staging, overwrite: true);
            string hash;
            using (var bytes = File.OpenRead(Staging)) hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            SqliteDataStore.Upgrade(Staging);
            using (var db = Sql.Open(Staging)) DataSetState.Prepare(db, $"0-{hash[..8]}");
            CheckRules(source);
            File.Move(Staging, _live, overwrite: true);
        }
        finally
        {
            File.Delete(Staging);
        }
        if (source != _live) logger.LogInformation("Ingestion database created at {Path} from {Seed}", _live, source);
        _ready = true;
    }

    private bool IsPrepared()
    {
        using var db = Sql.Open(_live, readOnly: true);
        return Sql.Number(db, "PRAGMA user_version") == SqliteDataStore.SchemaVersion && DataSetState.Revision(db) is not null;
    }

    public void Dispose() => _gate.Dispose();
}
