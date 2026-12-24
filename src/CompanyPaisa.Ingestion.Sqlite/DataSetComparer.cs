using System.Globalization;
using CompanyPaisa.Ingestion;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Ingestion.Sqlite;

/// <summary>
/// The worker's side: a job ran on a copy of the data set, and what differs from the copy it started with is the batch.
/// Row order and filing numbers don't count as differences.
/// </summary>
public static class DataSetComparer
{
    /// <summary>Writes the batch that turns <paramref name="before"/> into <paramref name="after"/>; returns how many changes it holds.</summary>
    /// <param name="before">The copy as it came from the ingestion API.</param>
    public static int WriteBatch(string before, string after, Stream output, string job, string workerVersion)
    {
        var revision = DataSetState.Revision(before)
            ?? throw new InvalidOperationException($"'{before}' didn't come from the ingestion API, so there is no revision to build on.");
        using var db = Sql.Open(after, readOnly: true);
        Sql.Execute(db, "ATTACH DATABASE $0 AS old", Path.GetFullPath(before));   // read-only too: it follows the connection
        var schema = Layout(db, "main");
        if (Layout(db, "old") is var was && was != schema)
            throw new InvalidOperationException($"The copies have different database layouts ({was} and {schema}): upgrade the first one before the job runs.");
        var columns = FactTables.All.ToDictionary(t => t.Name, t => Sql.Columns(db, t));
        return BatchFormat.Write(output, new BatchHeader(BatchFormat.Version, schema, revision, job, workerVersion, columns), Changes(db, columns));
    }

    private static int Layout(SqliteConnection db, string schema) =>
        Convert.ToInt32(Sql.Number(db, $"PRAGMA {schema}.user_version"), CultureInfo.InvariantCulture);

    private static IEnumerable<Change> Changes(SqliteConnection db, IReadOnlyDictionary<string, IReadOnlyList<string>> columns)
    {
        foreach (var table in FactTables.All)
            foreach (var change in table.ReplacedAsSet ? Sets(db, table, columns[table.Name]) : RowChanges(db, table, columns[table.Name]))
                yield return change;
    }

    private static IEnumerable<Change> RowChanges(SqliteConnection db, FactTable table, IReadOnlyList<string> columns)
    {
        // Removals first: a company that changed its id frees anything the new one takes over. The left side's collation
        // decides what EXCEPT calls equal: the key's own for removals, exact for rows (a changed capital is a change).
        var keys = string.Join(", ", table.Key.Select(k => Sql.Expression(k)));
        using (var gone = Sql.Command(db, $"SELECT {keys} FROM old.{table.Name} EXCEPT SELECT {keys} FROM main.{table.Name}"))
            foreach (var key in Sql.Rows(gone)) yield return new DeleteRow(table.Name, key);
        using var put = Sql.Command(db, $"{Sql.Select(table, columns, "main", " COLLATE BINARY")} EXCEPT {Sql.Select(table, columns, "old")}");
        foreach (var row in Sql.Rows(put)) yield return new PutRow(table.Name, row);
    }

    private static IEnumerable<Change> Sets(SqliteConnection db, FactTable table, IReadOnlyList<string> columns)
    {
        // Counted, because EXCEPT alone wouldn't see that one of two identical rows went.
        string Counted(string schema)
        {
            var list = string.Join(", ", columns.Select((_, i) => $"c{i}"));
            var named = $"SELECT {string.Join(", ", columns.Select((c, i) => $"t.{c} COLLATE BINARY AS c{i}"))} FROM {schema}.{table.Name} t";
            return $"SELECT {list}, count(*) FROM ({named}) GROUP BY {list}";
        }
        var at = table.Key.Select(k => columns.ToList().IndexOf(k.Name)).ToList();
        var keys = string.Join(", ", table.Key.Select((k, i) => $"c{at[i]}{(k.Match == KeyMatch.IgnoreCase ? " COLLATE NOCASE" : "")}"));
        var changed = Sql.Rows(db, $"""
            SELECT DISTINCT {keys} FROM (
                SELECT * FROM ({Counted("main")} EXCEPT {Counted("old")})
                UNION ALL SELECT * FROM ({Counted("old")} EXCEPT {Counted("main")}))
            """);
        if (changed.Count == 0) yield break;
        // One pass over the table instead of a scan per company: the worker's copy may have no index.
        var wanted = changed.ToDictionary(Name, k => (Key: k, Rows: new List<IReadOnlyList<object?>>()), StringComparer.OrdinalIgnoreCase);
        using (var all = Sql.Command(db, $"{Sql.Select(table, columns)} ORDER BY t.rowid"))
            foreach (var row in Sql.Rows(all))
                if (wanted.TryGetValue(Name([.. at.Select(i => row[i])]), out var set)) set.Rows.Add(row);
        foreach (var (key, rows) in wanted.Values) yield return new ReplaceSet(table.Name, key, rows);
    }

    private static string Name(object?[] key) => string.Join('\u001f', key.Select(v => Convert.ToString(v, CultureInfo.InvariantCulture)));
}
