using System.Globalization;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Ingestion;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Ingestion.Sqlite;

/// <summary>The journal in its own small file beside the database: refused batches leave the database as it was, but are remembered.</summary>
public sealed class SqliteBatchJournal(IOptions<IngestionOptions> options, IFilePathResolver paths) : IBatchJournal
{
    private const int Kept = 2000;
    private readonly string _path = paths.Resolve(options.Value.DatabasePath) + ".journal";
    private readonly Lock _lock = new();

    public void Record(BatchAttempt a) => With(db =>
    {
        Sql.Execute(db, "INSERT INTO attempts (batch_id, content_hash, worker, job, at, outcome, message) VALUES ($0, $1, $2, $3, $4, $5, $6)",
            a.BatchId, a.ContentHash, a.Worker, a.Job, a.At.ToString("O", CultureInfo.InvariantCulture), a.Outcome, a.Message);
        return Sql.Execute(db, "DELETE FROM attempts WHERE id <= (SELECT max(id) FROM attempts) - $0", Kept);
    });

    public IReadOnlyList<BatchAttempt> Recent(int count) => With(db =>
        Sql.Rows(db, "SELECT batch_id, content_hash, worker, job, at, outcome, message FROM attempts ORDER BY id DESC LIMIT $0", count)
            .Select(r => new BatchAttempt((string)r[0]!, (string)r[1]!, (string)r[2]!, (string?)r[3],
                DateTimeOffset.Parse((string)r[4]!, CultureInfo.InvariantCulture), (string)r[5]!, (string?)r[6])).ToList());

    public bool AllowRemovals(string batchId, string actor, DateTimeOffset at) => With(db =>
        Sql.Execute(db, """
            INSERT OR REPLACE INTO allowed (batch_id, content_hash, actor, at)
            SELECT batch_id, content_hash, $1, $2 FROM attempts WHERE batch_id = $0 AND outcome = $3 ORDER BY id DESC LIMIT 1
            """, batchId, actor, at.ToString("O", CultureInfo.InvariantCulture), nameof(RefusalCode.TooManyRemovals)) > 0);

    public bool RemovalsAllowed(string batchId, string contentHash) => With(db =>
        Sql.Number(db, "SELECT count(*) FROM allowed WHERE batch_id = $0 AND content_hash = $1", batchId, contentHash) > 0);

    private T With<T>(Func<Microsoft.Data.Sqlite.SqliteConnection, T> work)
    {
        lock (_lock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            using var db = Sql.Open(_path);
            Sql.Execute(db, """
                CREATE TABLE IF NOT EXISTS attempts (id INTEGER PRIMARY KEY, batch_id TEXT NOT NULL, content_hash TEXT NOT NULL, worker TEXT NOT NULL,
                    job TEXT, at TEXT NOT NULL, outcome TEXT NOT NULL, message TEXT);
                CREATE TABLE IF NOT EXISTS allowed (batch_id TEXT NOT NULL PRIMARY KEY, content_hash TEXT NOT NULL, actor TEXT NOT NULL, at TEXT NOT NULL);
                """);
            return work(db);
        }
    }
}
