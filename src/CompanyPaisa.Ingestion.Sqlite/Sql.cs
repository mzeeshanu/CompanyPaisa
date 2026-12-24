using System.Globalization;
using CompanyPaisa.Ingestion;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Ingestion.Sqlite;

/// <summary>Small helpers. Table and column names only ever come from <see cref="FactTables"/> or the file's own layout, never from a batch.</summary>
internal static class Sql
{
    // Pooling off: no connection keeps a file open, so it can be replaced.
    public static SqliteConnection Open(string path, bool readOnly = false)
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path, Mode = readOnly ? SqliteOpenMode.ReadOnly : SqliteOpenMode.ReadWriteCreate, Pooling = false
        }.ToString());
        db.Open();
        return db;
    }

    public static SqliteCommand Command(SqliteConnection db, string sql, params object?[] values)
    {
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        for (var i = 0; i < values.Length; i++) cmd.Parameters.Add(new SqliteParameter($"${i}", values[i] ?? DBNull.Value));
        return cmd;
    }

    public static int Execute(SqliteConnection db, string sql, params object?[] values)
    {
        using var cmd = Command(db, sql, values);
        return cmd.ExecuteNonQuery();
    }

    public static object? Scalar(SqliteConnection db, string sql, params object?[] values)
    {
        using var cmd = Command(db, sql, values);
        return cmd.ExecuteScalar() is var v and not DBNull ? v : null;
    }

    public static long Number(SqliteConnection db, string sql, params object?[] values) =>
        Convert.ToInt64(Scalar(db, sql, values) ?? 0L, CultureInfo.InvariantCulture);

    public static List<object?[]> Rows(SqliteConnection db, string sql, params object?[] values)
    {
        using var cmd = Command(db, sql, values);
        return Rows(cmd).ToList();
    }

    public static IEnumerable<object?[]> Rows(SqliteCommand cmd)
    {
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var row = new object?[r.FieldCount];
            for (var i = 0; i < row.Length; i++) row[i] = r.IsDBNull(i) ? null : r.GetValue(i);
            yield return row;
        }
    }

    /// <summary>A table's columns as a batch names them: filing_id becomes the filing's address, last.</summary>
    public static IReadOnlyList<string> Columns(SqliteConnection db, FactTable table)
    {
        var names = Rows(db, $"SELECT name FROM pragma_table_info('{table.Name}') ORDER BY cid").Select(r => (string)r[0]!).ToList();
        if (names.Remove("filing_id")) names.Add(FactTables.Filing);
        return names;
    }

    /// <summary>The key column as it is compared and indexed.</summary>
    public static string Expression(KeyColumn key, string prefix = "") => key.Match switch
    {
        KeyMatch.IgnoreCase => $"{prefix}{key.Name} COLLATE NOCASE",
        KeyMatch.MissingIsZero => $"ifnull({prefix}{key.Name}, 0)",
        _ => prefix + key.Name
    };

    /// <summary>"every key column equals $first, $first+1…".</summary>
    public static string Where(FactTable table, int first, string prefix = "") =>
        string.Join(" AND ", table.Key.Select((k, i) => k.Match == KeyMatch.IgnoreCase
            ? $"{prefix}{k.Name} = ${first + i} COLLATE NOCASE"
            : $"{Expression(k, prefix)} = ${first + i}"));

    /// <summary>SELECT … FROM the table with the filing's address in place of its number.</summary>
    /// <param name="suffix">Added to every column, for example a collation.</param>
    public static string Select(FactTable table, IReadOnlyList<string> columns, string schema = "main", string suffix = "") =>
        $"SELECT {string.Join(", ", columns.Select(c => (c == FactTables.Filing ? "f.url" : "t." + c) + suffix))} FROM {schema}.{table.Name} t" +
        (columns.Contains(FactTables.Filing) ? $" LEFT JOIN {schema}.filings f ON f.id = t.filing_id" : "");

    /// <summary>Equal as SQLite would store them: 5 and 5.0 are the same amount.</summary>
    public static bool Same(object? a, object? b) => (a, b) switch
    {
        (null, null) => true,
        (null, _) or (_, null) => false,
        (string x, string y) => string.Equals(x, y, StringComparison.Ordinal),
        (long x, long y) => x == y,
        (long or double, long or double) => Convert.ToDouble(a, CultureInfo.InvariantCulture).Equals(Convert.ToDouble(b, CultureInfo.InvariantCulture)),
        _ => false
    };
}
