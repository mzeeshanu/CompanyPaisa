using System.Globalization;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Ingestion;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Ingestion.Sqlite;

/// <summary>The workers' files in one SQLite file beside the database, so the nightly backup takes and proves them like the rest.</summary>
public sealed class SqliteFileStore(IOptions<IngestionOptions> options, IFilePathResolver paths, IClock clock) : IFileStore
{
    /// <summary>Below this a file may shrink as it likes.</summary>
    private const long SmallFile = 50_000;
    private const string Columns = "name, version, size, worker, at";
    private readonly string _path = PathFor(paths.Resolve(options.Value.DatabasePath));
    private readonly Lock _lock = new();

    public static string PathFor(string databasePath) => databasePath + ".files";

    public IReadOnlyList<StoredFile> List() => !File.Exists(_path) ? [] : With(db => Sql.Rows(db, $"SELECT {Columns} FROM files ORDER BY name").Select(Read).ToList());

    public (StoredFile File, Stream Content)? Open(string name) => !File.Exists(_path) ? null : With<(StoredFile, Stream)?>(db =>
    {
        if (Sql.Rows(db, $"SELECT {Columns}, rowid FROM files WHERE name = $0", name) is not [var row]) return null;
        // A copy, so a slow download doesn't keep the next version waiting.
        var copy = new FileStream(Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.file"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Delete,
            1 << 16, FileOptions.DeleteOnClose | FileOptions.Asynchronous);
        try
        {
            using (var blob = new SqliteBlob(db, "files", "content", (long)row[5]!, readOnly: true)) blob.CopyTo(copy);
            copy.Position = 0;
            return (Read(row), copy);
        }
        catch { copy.Dispose(); throw; }
    });

    public StoredFile Put(IncomingFile file) => With(db =>
    {
        var stored = Sql.Rows(db, $"SELECT {Columns} FROM files WHERE name = $0", file.Name) is [var row] ? Read(row) : null;
        if (stored?.Version == file.ContentHash) return stored;   // sent before, and the answer got lost
        if (stored?.Version != file.Replaces)
            throw new BatchRefusedException(RefusalCode.StaleRevision, $"{file.Name} has changed since: {(stored is null ? "it isn't stored any more" : $"{stored.Worker} stored it on {stored.At:yyyy-MM-dd HH:mm} UTC")}.");
        var now = new StoredFile(file.Name, file.ContentHash, new FileInfo(file.Path).Length, file.Worker, clock.UtcNow);
        // These only ever build up. Half of one gone means something went wrong on that PC.
        if (stored is { Size: > SmallFile } && now.Size * 100 < stored.Size * options.Value.MinFilePercent)
            throw new BatchRefusedException(RefusalCode.MuchSmaller, $"{file.Name} would go from {stored.Size:N0} to {now.Size:N0} bytes. The stored one stays.");

        using var tx = db.BeginTransaction();
        using var cmd = Sql.Command(db, """
            INSERT INTO files (name, version, size, worker, at, content) VALUES ($0, $1, $2, $3, $4, zeroblob($2))
            ON CONFLICT (name) DO UPDATE SET version = $1, size = $2, worker = $3, at = $4, content = zeroblob($2) RETURNING rowid
            """, now.Name, now.Version, now.Size, now.Worker, now.At.ToString("O", CultureInfo.InvariantCulture));
        cmd.Transaction = tx;
        var id = (long)cmd.ExecuteScalar()!;
        using (var bytes = File.OpenRead(file.Path))
        using (var blob = new SqliteBlob(db, "files", "content", id)) bytes.CopyTo(blob);
        tx.Commit();
        return now;
    });

    private static StoredFile Read(object?[] r) => new((string)r[0]!, (string)r[1]!, (long)r[2]!, (string)r[3]!, DateTimeOffset.Parse((string)r[4]!, CultureInfo.InvariantCulture));

    private T With<T>(Func<SqliteConnection, T> work)
    {
        lock (_lock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            using var db = Sql.Open(_path);
            Sql.Execute(db, """
                CREATE TABLE IF NOT EXISTS files (name TEXT NOT NULL PRIMARY KEY, version TEXT NOT NULL, size INTEGER NOT NULL,
                    worker TEXT NOT NULL, at TEXT NOT NULL, content BLOB NOT NULL)
                """);
            return work(db);
        }
    }
}
