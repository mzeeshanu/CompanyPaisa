using System.Globalization;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Ingestion;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Ingestion.Sqlite;

/// <summary>Turns in a small file beside the database, so a restart of the server in the middle of a job changes nothing. Not worth a backup.</summary>
public sealed class SqliteLeases(IOptions<IngestionOptions> options, IFilePathResolver paths, IClock clock) : ILeases
{
    private readonly string _path = paths.Resolve(options.Value.DatabasePath) + ".leases";
    private readonly Lock _lock = new();

    public Lease Take(string group, string worker, LeaseRequest request) => With(db =>
    {
        var now = clock.UtcNow;
        var held = Sql.Rows(db, "SELECT token, worker, job, until FROM leases WHERE name = $0", group) is [var row] ? row : null;
        var mine = held is not null && (string)held[0]! == request.Token;
        if (!mine && request.Due is { } due && Sql.Rows(db, "SELECT worker, at FROM done WHERE job = $0 AND due >= $1", request.Job, Text(due)) is [var done])
            return new Lease(false, true, (string)done[0]!, request.Job, Time(done[1]));
        if (held is not null && !mine && Time(held[3]) > now) return new Lease(false, false, (string)held[1]!, (string)held[2]!, Time(held[3]));

        var until = now.AddMinutes(options.Value.LeaseMinutes);
        Sql.Execute(db, "INSERT OR REPLACE INTO leases (name, token, worker, job, until) VALUES ($0, $1, $2, $3, $4)", group, request.Token, worker, request.Job, Text(until));
        return new Lease(true, false, worker, request.Job, until);
    });

    public void Release(string group, string worker, LeaseRelease release) => With(db =>
    {
        // The result first: if the server stops in between, the turn runs out by itself, but a lost result is a job done twice.
        if (release is { Succeeded: true, Due: { } due })
            Sql.Execute(db, """
                INSERT INTO done (job, due, worker, at) VALUES ($0, $1, $2, $3)
                ON CONFLICT (job) DO UPDATE SET due = $1, worker = $2, at = $3 WHERE due < $1
                """, release.Job, Text(due), worker, Text(clock.UtcNow));
        return Sql.Execute(db, "DELETE FROM leases WHERE name = $0 AND token = $1", group, release.Token);
    });

    // All in UTC and the same length, so comparing the text compares the time.
    private static string Text(DateTimeOffset time) => time.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);
    private static DateTimeOffset Time(object? text) => DateTimeOffset.Parse((string)text!, CultureInfo.InvariantCulture);

    private T With<T>(Func<SqliteConnection, T> work)
    {
        lock (_lock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            using var db = Sql.Open(_path);
            Sql.Execute(db, """
                CREATE TABLE IF NOT EXISTS leases (name TEXT NOT NULL PRIMARY KEY, token TEXT NOT NULL, worker TEXT NOT NULL, job TEXT NOT NULL, until TEXT NOT NULL);
                CREATE TABLE IF NOT EXISTS done (job TEXT NOT NULL PRIMARY KEY, due TEXT NOT NULL, worker TEXT NOT NULL, at TEXT NOT NULL);
                """);
            return work(db);
        }
    }
}
