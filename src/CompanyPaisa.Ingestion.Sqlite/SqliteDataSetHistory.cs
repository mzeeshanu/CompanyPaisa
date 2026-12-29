using System.Globalization;
using System.Security.Cryptography;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Services;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Ingestion;
using Microsoft.Extensions.Logging;

namespace CompanyPaisa.Ingestion.Sqlite;

/// <summary>The revisions kept beside the database (Ingestion:RevisionsKept), newest first, and going back to one.</summary>
public sealed class SqliteDataSetHistory(PublishedDatabase database, Publication publication, IClock clock, IBatchJournal journal,
    ILogger<SqliteDataSetHistory> logger) : IDataSetHistory
{
    /// <summary>Who published it, where a batch has the PC's name. The person is in the console's audit list, not in the data.</summary>
    private const string Console = "console";

    public Task<IReadOnlyList<DataSetRevision>> ListAsync(CancellationToken ct = default) => database.Alone<IReadOnlyList<DataSetRevision>>(() =>
    {
        var kept = database.KeptFiles();
        try { return [Describe(database.FilePath, true), .. kept.Select(f => Describe(f, false))]; }
        finally { foreach (var file in kept) FileCache.Release(file); }
    }, ct);

    public async Task<string?> GoBackAsync(string revision, string current, CancellationToken ct = default)
    {
        await publication.LoadReadersAsync(ct);
        var id = Guid.NewGuid().ToString("D");
        var result = await database.Alone(() => GoBack(id, revision, current), ct);
        if (result is not var (next, hash)) return null;
        journal.Record(new BatchAttempt(id, hash, Console, Job(revision), clock.UtcNow, "wentBack", $"From {current} to the data of {revision}, now revision {next}"));
        logger.LogWarning("Went back from revision {Current} to the data of {Revision}, now revision {Next}", current, revision, next);
        return next;
    }

    private (string Revision, string Hash)? GoBack(string id, string revision, string expected)
    {
        // Looked up, never made into a path: the name comes from outside.
        var kept = database.KeptFiles().FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == revision);
        if (kept is null) return null;
        var current = DataSetState.Revision(database.FilePath)!;
        if (current != expected)
            throw new BatchRefusedException(RefusalCode.StaleRevision, $"The data has moved on from {expected} to {current} meanwhile. Look again before going back.");

        try
        {
            File.Copy(kept, database.Staging, overwrite: true);
            string hash;
            using (var bytes = File.OpenRead(database.Staging)) hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            using (var db = Sql.Open(database.Staging, readOnly: true))
                if (Sql.Number(db, "PRAGMA user_version") is var layout and > SqliteDataStore.SchemaVersion)
                    throw new BatchRefusedException(RefusalCode.UnsupportedSchema, $"Revision {revision} uses database layout {layout}, this version of the site {SqliteDataStore.SchemaVersion}.");
            SqliteDataStore.Upgrade(database.Staging);
            var next = DataSetState.Next(current, hash);
            using (var db = Sql.Open(database.Staging))
            {
                DataSetState.Prepare(db, next);
                using var tx = db.BeginTransaction();
                DataSetState.Record(db, new IncomingBatch(id, hash, Console, kept),
                    new BatchHeader(BatchFormat.Version, SqliteDataStore.SchemaVersion, current, Job(revision), "", new Dictionary<string, IReadOnlyList<string>>()),
                    new BatchResult(id, true, next, clock.UtcNow, new Dictionary<string, TableCounts>()));
                tx.Commit();
            }
            publication.Publish(current, $"revision {revision}");
            return (next, hash);
        }
        finally
        {
            File.Delete(database.Staging);
        }
    }

    private static string Job(string revision) => $"Went back to {revision}";

    private static DataSetRevision Describe(string path, bool current)
    {
        using var db = Sql.Open(path, readOnly: true);
        var revision = DataSetState.Revision(db)!;
        var from = Sql.Rows(db, "SELECT applied_at, job FROM ingest_batches WHERE revision = $0", revision).FirstOrDefault();
        return new DataSetRevision(revision, current, from is null ? null : DateTimeOffset.Parse((string)from[0]!, CultureInfo.InvariantCulture),
            (string?)from?[1], Sql.Number(db, "SELECT count(*) FROM companies"), new FileInfo(path).Length);
    }
}
