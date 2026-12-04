using System.Globalization;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Extraction;

/// <summary>Where readings are kept: facts.db, one row per figure per reader. Readers' output only; never published.</summary>
public interface IFactsStore
{
    /// <summary>Replaces everything one reader said about one company with these readings, in one transaction.</summary>
    void Replace(string reader, string cik, IReadOnlyCollection<Reading> readings, DateTimeOffset readUtc);

    IReadOnlyList<Reading> Readings(string cik, string? reader = null);

    FactsStats Stats();
}

public sealed record FactsStats(int Readings, int Companies, int Filings, IReadOnlyDictionary<string, int> ByReader);

/// <summary>facts.db as one SQLite file. Reader C (Python, tools/edgar) writes the same table.</summary>
public sealed class SqliteFactsStore : IFactsStore, IDisposable
{
    private readonly SqliteConnection _db;
    private readonly Lock _lock = new();

    public SqliteFactsStore(string file)
    {
        if (Path.GetDirectoryName(Path.GetFullPath(file)) is { } dir) Directory.CreateDirectory(dir);
        _db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, Pooling = false }.ToString());
        _db.Open();
        Execute("""
            PRAGMA journal_mode = WAL;
            PRAGMA synchronous = NORMAL;
            PRAGMA busy_timeout = 30000;
            CREATE TABLE IF NOT EXISTS readings (
                reader TEXT NOT NULL, cik TEXT NOT NULL, accession TEXT NOT NULL, form TEXT NOT NULL, filed TEXT NOT NULL,
                measure TEXT NOT NULL, period_start TEXT, period_end TEXT NOT NULL, value TEXT NOT NULL, unit TEXT NOT NULL,
                concept TEXT NOT NULL, label TEXT, headline INTEGER NOT NULL, note TEXT, read_utc TEXT NOT NULL,
                PRIMARY KEY (reader, cik, accession, measure, period_end, concept, unit));
            CREATE INDEX IF NOT EXISTS readings_by_figure ON readings (cik, measure, period_end);
            """);
    }

    public void Replace(string reader, string cik, IReadOnlyCollection<Reading> readings, DateTimeOffset readUtc)
    {
        lock (_lock)
        {
            using var tx = _db.BeginTransaction();
            Execute("DELETE FROM readings WHERE reader = $r AND cik = $c", tx, ("$r", reader), ("$c", cik));
            using var insert = _db.CreateCommand();
            insert.Transaction = tx;
            insert.CommandText = """
                INSERT OR REPLACE INTO readings (reader, cik, accession, form, filed, measure, period_start, period_end, value, unit,
                    concept, label, headline, note, read_utc)
                VALUES ($r, $c, $a, $f, $filed, $m, $s, $e, $v, $u, $concept, $l, $h, $n, $at)
                """;
            string[] names = ["$r", "$c", "$a", "$f", "$filed", "$m", "$s", "$e", "$v", "$u", "$concept", "$l", "$h", "$n", "$at"];
            var p = names.Select(n => insert.Parameters.Add(n, SqliteType.Text)).ToArray();
            foreach (var x in readings)
            {
                object?[] values = [x.Reader, x.Cik, x.Accession, x.Form, x.Filed.ToString("O"), x.Measure.ToString(),
                    x.Start?.ToString("O"), x.End.ToString("O"), x.Value.ToString(CultureInfo.InvariantCulture), x.Unit, x.Concept,
                    x.Label, x.Headline ? 1 : 0, x.Note, readUtc.ToString("O")];
                for (var i = 0; i < p.Length; i++) p[i].Value = values[i] ?? DBNull.Value;
                insert.ExecuteNonQuery();
            }
            tx.Commit();
        }
    }

    public IReadOnlyList<Reading> Readings(string cik, string? reader = null)
    {
        lock (_lock)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = """
                SELECT reader, cik, accession, form, filed, measure, period_start, period_end, value, unit, concept, label, headline, note
                FROM readings WHERE cik = $c AND ($r IS NULL OR reader = $r) ORDER BY measure, period_end, reader, headline DESC, concept
                """;
            cmd.Parameters.AddWithValue("$c", cik);
            cmd.Parameters.AddWithValue("$r", (object?)reader ?? DBNull.Value);
            using var r = cmd.ExecuteReader();
            var list = new List<Reading>();
            while (r.Read())
                list.Add(new Reading(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), DateOnly.Parse(r.GetString(4), CultureInfo.InvariantCulture),
                    Enum.Parse<Measure>(r.GetString(5)), r.IsDBNull(6) ? null : DateOnly.Parse(r.GetString(6), CultureInfo.InvariantCulture),
                    DateOnly.Parse(r.GetString(7), CultureInfo.InvariantCulture), decimal.Parse(r.GetString(8), NumberStyles.Float, CultureInfo.InvariantCulture),
                    r.GetString(9), r.GetString(10), r.IsDBNull(11) ? null : r.GetString(11), r.GetInt32(12) == 1, r.IsDBNull(13) ? null : r.GetString(13)));
            return list;
        }
    }

    public FactsStats Stats()
    {
        lock (_lock)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT count(*), count(DISTINCT cik), count(DISTINCT accession) FROM readings";
            using var r = cmd.ExecuteReader();
            r.Read();
            var (n, companies, filings) = (r.GetInt32(0), r.GetInt32(1), r.GetInt32(2));
            r.Close();
            cmd.CommandText = "SELECT reader, count(*) FROM readings GROUP BY reader ORDER BY reader";
            using var g = cmd.ExecuteReader();
            var byReader = new Dictionary<string, int>();
            while (g.Read()) byReader[g.GetString(0)] = g.GetInt32(1);
            return new FactsStats(n, companies, filings, byReader);
        }
    }

    public void Dispose() => _db.Dispose();

    private void Execute(string sql, params (string Name, object? Value)[] parameters) => Execute(sql, null, parameters);

    private void Execute(string sql, SqliteTransaction? tx, params (string Name, object? Value)[] parameters)
    {
        using var cmd = _db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }
}
