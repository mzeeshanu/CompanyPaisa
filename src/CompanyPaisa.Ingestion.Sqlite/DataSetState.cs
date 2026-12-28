using CompanyPaisa.Data.Sqlite;
using System.Globalization;
using System.Text.Json;
using CompanyPaisa.Ingestion;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Ingestion.Sqlite;

/// <summary>
/// What the data set file knows about itself: its revision and the batches applied to it. Kept inside the file, so data and
/// record change in one transaction, and a copy or a restored backup still knows which batches it has.
/// </summary>
public static class DataSetState
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>The revision of a copy of the data set, or null when it never came from the ingestion API.</summary>
    public static string? Revision(string path)
    {
        using var db = Sql.Open(path, readOnly: true);
        return Revision(db);
    }

    /// <summary>Whether the file has the database layout this version writes.</summary>
    public static bool HasCurrentLayout(string path)
    {
        using var db = Sql.Open(path, readOnly: true);
        return Sql.Number(db, "PRAGMA user_version") == SqliteDataStore.SchemaVersion;
    }

    internal static string? Revision(SqliteConnection db) =>
        Sql.Number(db, "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = 'ingest_state'") == 0
            ? null
            : Sql.Scalar(db, "SELECT value FROM ingest_state WHERE key = 'revision'") as string;

    /// <summary>
    /// Adds the record tables and a unique index per fact table, so the database itself refuses a duplicate fact.
    /// </summary>
    internal static void Prepare(SqliteConnection db, string revision)
    {
        using var tx = db.BeginTransaction();
        Sql.Execute(db, """
            CREATE TABLE IF NOT EXISTS ingest_state (key TEXT NOT NULL PRIMARY KEY, value TEXT NOT NULL) WITHOUT ROWID;
            CREATE TABLE IF NOT EXISTS ingest_batches (
                batch_id TEXT NOT NULL PRIMARY KEY, content_hash TEXT NOT NULL, base_revision TEXT NOT NULL, revision TEXT NOT NULL,
                applied_at TEXT NOT NULL, worker TEXT NOT NULL, job TEXT NOT NULL, tables TEXT NOT NULL) WITHOUT ROWID;
            CREATE UNIQUE INDEX IF NOT EXISTS ingest_filings ON filings (url);
            """);
        foreach (var table in FactTables.All)
            Sql.Execute(db, $"CREATE {(table.ReplacedAsSet ? "" : "UNIQUE ")}INDEX IF NOT EXISTS ingest_{table.Name} ON {table.Name} " +
                            $"({string.Join(", ", table.Key.Select(k => Sql.Expression(k)))})");
        Sql.Execute(db, "INSERT OR IGNORE INTO ingest_state (key, value) VALUES ('revision', $0)", revision);
        tx.Commit();
    }

    /// <summary>The next revision: one higher, with part of the batch's hash, so two histories never share a name.</summary>
    internal static string Next(string revision, string contentHash) =>
        $"{int.Parse(revision.Split('-')[0], CultureInfo.InvariantCulture) + 1}-{contentHash[..8]}";

    internal static void Record(SqliteConnection db, IncomingBatch batch, BatchHeader header, BatchResult result)
    {
        Sql.Execute(db, "UPDATE ingest_state SET value = $0 WHERE key = 'revision'", result.Revision);
        Sql.Execute(db, """
            INSERT INTO ingest_batches (batch_id, content_hash, base_revision, revision, applied_at, worker, job, tables)
            VALUES ($0, $1, $2, $3, $4, $5, $6, $7)
            """, batch.BatchId, batch.ContentHash, header.BaseRevision, result.Revision, result.AppliedAt.ToString("O", CultureInfo.InvariantCulture),
            batch.Worker, header.Job, JsonSerializer.Serialize(result.Tables, Json));
    }

    internal static (string ContentHash, BatchResult Result)? Find(SqliteConnection db, string batchId)
    {
        var row = Sql.Rows(db, "SELECT content_hash, revision, applied_at, tables FROM ingest_batches WHERE batch_id = $0", batchId).FirstOrDefault();
        return row is null ? null : ((string)row[0]!, new BatchResult(batchId, true, (string)row[1]!,
            DateTimeOffset.Parse((string)row[2]!, CultureInfo.InvariantCulture),
            JsonSerializer.Deserialize<Dictionary<string, TableCounts>>((string)row[3]!, Json)!, Repeated: true));
    }
}
