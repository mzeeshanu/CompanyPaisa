using System.Globalization;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Archive;

/// <summary>The catalog as one SQLite file (catalog.db at the archive root). One connection, used under a lock, so the
/// archiver's parallel workers can share it.</summary>
public sealed class SqliteArchiveCatalog : IArchiveCatalog, IDisposable
{
    private readonly SqliteConnection _db;
    private readonly Lock _lock = new();

    public SqliteArchiveCatalog(string file)
    {
        if (Path.GetDirectoryName(Path.GetFullPath(file)) is { } dir) Directory.CreateDirectory(dir);
        _db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, Pooling = false }.ToString());
        _db.Open();
        Execute("""
            PRAGMA journal_mode = WAL;
            PRAGMA synchronous = NORMAL;
            CREATE TABLE IF NOT EXISTS files (
                path TEXT NOT NULL PRIMARY KEY, stored_path TEXT NOT NULL, sha256 TEXT NOT NULL, size INTEGER NOT NULL,
                stored_size INTEGER NOT NULL, source_url TEXT NOT NULL, fetched_utc TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS filings (
                source TEXT NOT NULL, accession TEXT NOT NULL, cik TEXT NOT NULL, form TEXT NOT NULL, filed TEXT NOT NULL,
                report_date TEXT, primary_document TEXT NOT NULL, complete INTEGER NOT NULL, missing TEXT, updated_utc TEXT NOT NULL,
                PRIMARY KEY (source, accession));
            CREATE INDEX IF NOT EXISTS filings_by_company ON filings (source, cik);
            CREATE TABLE IF NOT EXISTS scans (source TEXT NOT NULL, cik TEXT NOT NULL, scanned_on TEXT NOT NULL, PRIMARY KEY (source, cik));
            CREATE TABLE IF NOT EXISTS filing_companies (
                source TEXT NOT NULL, accession TEXT NOT NULL, cik TEXT NOT NULL, PRIMARY KEY (source, cik, accession));
            INSERT OR IGNORE INTO filing_companies (source, accession, cik) SELECT source, accession, cik FROM filings;
            """);
    }

    public void Record(ArchivedFile f)
    {
        lock (_lock)
            Execute("""
                INSERT INTO files (path, stored_path, sha256, size, stored_size, source_url, fetched_utc)
                VALUES ($p, $sp, $sha, $size, $ss, $url, $at)
                ON CONFLICT (path) DO NOTHING
                """, ("$p", f.Key.Path), ("$sp", f.StoredPath), ("$sha", f.Sha256), ("$size", f.Size), ("$ss", f.StoredSize),
                ("$url", f.SourceUrl), ("$at", f.FetchedUtc.ToString("O")));
    }

    public ArchivedFile? Find(ArchiveKey key)
    {
        lock (_lock) return Query("SELECT * FROM files WHERE path = $p", ReadFile, ("$p", key.Path)).FirstOrDefault();
    }

    public IReadOnlyList<ArchivedFile> Files(string prefix = "")
    {
        lock (_lock)
            return Query("SELECT * FROM files WHERE substr(path, 1, length($p)) = $p ORDER BY path", ReadFile, ("$p", prefix));
    }

    public void RecordFiling(ArchivedFiling f)
    {
        lock (_lock)
            Execute("""
                INSERT INTO filings (source, accession, cik, form, filed, report_date, primary_document, complete, missing, updated_utc)
                VALUES ($s, $a, $c, $f, $filed, $r, $pd, $done, $m, $u)
                ON CONFLICT (source, accession) DO UPDATE SET complete = excluded.complete, missing = excluded.missing,
                    updated_utc = excluded.updated_utc, primary_document = excluded.primary_document;
                INSERT OR IGNORE INTO filing_companies (source, accession, cik) VALUES ($s, $a, $c);
                """, ("$s", f.Source), ("$a", f.Accession), ("$c", f.Cik), ("$f", f.Form), ("$filed", f.Filed.ToString("O")),
                ("$r", f.ReportDate?.ToString("O")), ("$pd", f.PrimaryDocument), ("$done", f.Complete ? 1 : 0), ("$m", f.Missing),
                ("$u", f.UpdatedUtc.ToString("O")));
    }

    public void LinkFiling(string source, string accession, string cik)
    {
        lock (_lock)
            Execute("INSERT OR IGNORE INTO filing_companies (source, accession, cik) VALUES ($s, $a, $c)",
                ("$s", source), ("$a", accession), ("$c", cik));
    }

    public ArchivedFiling? FindFiling(string source, string accession)
    {
        lock (_lock)
            return Query("SELECT * FROM filings WHERE source = $s AND accession = $a", ReadFiling, ("$s", source), ("$a", accession))
                .FirstOrDefault();
    }

    public IReadOnlyList<ArchivedFiling> Filings(string source, string? cik = null)
    {
        lock (_lock)
            return Query("""
                SELECT * FROM filings f WHERE f.source = $s AND ($c IS NULL OR EXISTS (
                    SELECT 1 FROM filing_companies l WHERE l.source = f.source AND l.cik = $c AND l.accession = f.accession))
                ORDER BY f.cik, f.filed
                """, ReadFiling, ("$s", source), ("$c", cik));
    }

    public DateOnly? LastScan(string source, string cik)
    {
        lock (_lock)
            return Query("SELECT scanned_on FROM scans WHERE source = $s AND cik = $c",
                r => DateOnly.Parse(r.GetString(0), CultureInfo.InvariantCulture), ("$s", source), ("$c", cik)) is [var day] ? day : null;
    }

    public void RecordScan(string source, string cik, DateOnly day)
    {
        lock (_lock)
            Execute("INSERT INTO scans (source, cik, scanned_on) VALUES ($s, $c, $d) ON CONFLICT (source, cik) DO UPDATE SET scanned_on = excluded.scanned_on",
                ("$s", source), ("$c", cik), ("$d", day.ToString("O")));
    }

    public CatalogStats Stats()
    {
        lock (_lock)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = """
                SELECT (SELECT count(*) FROM files), (SELECT coalesce(sum(size), 0) FROM files), (SELECT coalesce(sum(stored_size), 0) FROM files),
                       (SELECT count(*) FROM filings), (SELECT count(*) FROM filings WHERE complete = 1), (SELECT count(DISTINCT cik) FROM filings)
                """;
            using var r = cmd.ExecuteReader();
            r.Read();
            return new CatalogStats(r.GetInt32(0), r.GetInt64(1), r.GetInt64(2), r.GetInt32(3), r.GetInt32(4), r.GetInt32(5));
        }
    }

    public void Dispose() => _db.Dispose();

    private static ArchivedFile ReadFile(SqliteDataReader r) => new(
        new ArchiveKey(r.GetString(0)), r.GetString(1), r.GetString(2), r.GetInt64(3), r.GetInt64(4), r.GetString(5),
        DateTimeOffset.Parse(r.GetString(6), CultureInfo.InvariantCulture));

    private static ArchivedFiling ReadFiling(SqliteDataReader r) => new(
        Source: r.GetString(0), Accession: r.GetString(1), Cik: r.GetString(2), Form: r.GetString(3),
        Filed: DateOnly.Parse(r.GetString(4), CultureInfo.InvariantCulture),
        ReportDate: r.IsDBNull(5) ? null : DateOnly.Parse(r.GetString(5), CultureInfo.InvariantCulture),
        PrimaryDocument: r.GetString(6), Complete: r.GetInt32(7) == 1, Missing: r.IsDBNull(8) ? null : r.GetString(8),
        UpdatedUtc: DateTimeOffset.Parse(r.GetString(9), CultureInfo.InvariantCulture));

    private void Execute(string sql, params (string Name, object? Value)[] parameters)
    {
        using var cmd = _db.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    private List<T> Query<T>(string sql, Func<SqliteDataReader, T> map, params (string Name, object? Value)[] parameters)
    {
        using var cmd = _db.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        using var r = cmd.ExecuteReader();
        var list = new List<T>();
        while (r.Read()) list.Add(map(r));
        return list;
    }
}
