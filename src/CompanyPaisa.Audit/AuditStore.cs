using System.Globalization;
using CompanyPaisa.Extraction;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Audit;

/// <summary>audit.db: every run's findings, so the next run can tell which published years have gone.</summary>
public interface IAuditStore
{
    /// <summary>The figures published at the last run (company, measure, year → value); empty before the first.</summary>
    IReadOnlyDictionary<(string CompanyId, Measure Measure, int FiscalYear), decimal> LastPublished();

    /// <summary>Saves one run; returns its id.</summary>
    long Save(DateTimeOffset runUtc, string publishedVersion, IReadOnlyList<Finding> findings);
}

public sealed class SqliteAuditStore : IAuditStore, IDisposable
{
    private readonly SqliteConnection _db;

    public SqliteAuditStore(string file)
    {
        if (Path.GetDirectoryName(Path.GetFullPath(file)) is { } dir) Directory.CreateDirectory(dir);
        _db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, Pooling = false }.ToString());
        _db.Open();
        using var cmd = _db.CreateCommand();
        cmd.CommandText = """
            PRAGMA journal_mode = WAL;
            CREATE TABLE IF NOT EXISTS runs (run_id INTEGER PRIMARY KEY, run_utc TEXT NOT NULL, published_version TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS findings (
                run_id INTEGER NOT NULL REFERENCES runs(run_id), company_id TEXT NOT NULL, measure TEXT NOT NULL, fiscal_year INTEGER NOT NULL,
                ours TEXT, verdict TEXT NOT NULL, filed TEXT, support TEXT NOT NULL, cik TEXT, accession TEXT, form TEXT, filed_on TEXT,
                concept TEXT, label TEXT, causes TEXT NOT NULL, decision TEXT,
                PRIMARY KEY (run_id, company_id, measure, fiscal_year));
            """;
        cmd.ExecuteNonQuery();
    }

    public IReadOnlyDictionary<(string CompanyId, Measure Measure, int FiscalYear), decimal> LastPublished()
    {
        using var cmd = _db.CreateCommand();
        cmd.CommandText = "SELECT company_id, measure, fiscal_year, ours FROM findings WHERE run_id = (SELECT max(run_id) FROM runs) AND ours IS NOT NULL";
        using var r = cmd.ExecuteReader();
        var result = new Dictionary<(string, Measure, int), decimal>();
        while (r.Read())
            result[(r.GetString(0), Enum.Parse<Measure>(r.GetString(1)), r.GetInt32(2))] = decimal.Parse(r.GetString(3), CultureInfo.InvariantCulture);
        return result;
    }

    public long Save(DateTimeOffset runUtc, string publishedVersion, IReadOnlyList<Finding> findings)
    {
        using var tx = _db.BeginTransaction();
        using var run = _db.CreateCommand();
        run.Transaction = tx;
        run.CommandText = "INSERT INTO runs (run_utc, published_version) VALUES ($u, $v); SELECT last_insert_rowid();";
        run.Parameters.AddWithValue("$u", runUtc.ToString("O", CultureInfo.InvariantCulture));
        run.Parameters.AddWithValue("$v", publishedVersion);
        var id = (long)run.ExecuteScalar()!;
        using var insert = _db.CreateCommand();
        insert.Transaction = tx;
        insert.CommandText = """
            INSERT INTO findings (run_id, company_id, measure, fiscal_year, ours, verdict, filed, support, cik, accession, form, filed_on,
                concept, label, causes, decision)
            VALUES ($run, $c, $m, $y, $o, $v, $f, $s, $cik, $a, $form, $on, $concept, $l, $causes, $d)
            """;
        string[] names = ["$run", "$c", "$m", "$y", "$o", "$v", "$f", "$s", "$cik", "$a", "$form", "$on", "$concept", "$l", "$causes", "$d"];
        var p = names.Select(n => insert.Parameters.Add(n, SqliteType.Text)).ToArray();
        foreach (var x in findings)
        {
            object?[] values =
            [
                id, x.CompanyId, x.Measure.ToString(), x.FiscalYear, x.Ours?.ToString(CultureInfo.InvariantCulture), x.Verdict.ToString(),
                x.Filed?.ToString(CultureInfo.InvariantCulture), string.Join("", x.Support), x.Source?.Cik, x.Source?.Accession, x.Source?.Form,
                x.Source?.Filed.ToString("O"), x.Source?.Concept, x.Source?.Label, string.Join("\n", x.Causes), x.Decision,
            ];
            for (var i = 0; i < p.Length; i++) p[i].Value = values[i] ?? DBNull.Value;
            insert.ExecuteNonQuery();
        }
        tx.Commit();
        return id;
    }

    public void Dispose() => _db.Dispose();
}
