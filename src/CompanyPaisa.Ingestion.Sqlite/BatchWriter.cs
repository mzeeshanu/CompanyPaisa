using CompanyPaisa.Ingestion;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Ingestion.Sqlite;

/// <summary>Writes a batch's changes into an open transaction, and counts what they really did.</summary>
internal sealed class BatchWriter : IDisposable
{
    private readonly SqliteConnection _db;
    private readonly Dictionary<string, TableWriter> _writers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _filings;

    public BatchWriter(SqliteConnection db, BatchHeader header)
    {
        _db = db;
        foreach (var (name, columns) in header.Columns)
        {
            var table = FactTables.Find(name) ?? throw Bad($"There is no table '{name}'.");
            var known = Sql.Columns(db, table);
            if (columns.FirstOrDefault(c => !known.Contains(c)) is { } unknown) throw Bad($"{name} has no column '{unknown}'.");
            if (columns.Distinct(StringComparer.Ordinal).Count() != columns.Count) throw Bad($"{name} names a column twice.");
            if (table.Key.FirstOrDefault(k => !columns.Contains(k.Name)) is { } missing) throw Bad($"{name} needs its column '{missing.Name}'.");
            _writers[name] = new TableWriter(this, table, columns);
        }
        _filings = Sql.Rows(db, "SELECT url, id FROM filings").ToDictionary(r => (string)r[0]!, r => (long)r[1]!, StringComparer.Ordinal);
    }

    public Dictionary<string, TableCounts> Counts { get; } = new(StringComparer.Ordinal);

    /// <summary>Rows removed, by table and market ("" for tables that belong to none).</summary>
    public Dictionary<(string Table, string Market), int> Removed { get; } = [];

    /// <summary>Rows added to rolling tables, by table and market.</summary>
    public Dictionary<(string Table, string Market), int> Added { get; } = [];

    public void Apply(Change change)
    {
        var writer = _writers.GetValueOrDefault(change.Table) ?? throw Bad($"The header doesn't list '{change.Table}'.");
        var counts = change switch
        {
            PutRow p when !writer.Table.ReplacedAsSet => writer.Put(p.Values),
            DeleteRow d when !writer.Table.ReplacedAsSet => writer.Delete(d.Key),
            ReplaceSet s when writer.Table.ReplacedAsSet => writer.Replace(s.Key, s.Rows),
            _ => throw Bad($"{change.Table} can't be changed that way.")
        };
        Counts[change.Table] = Counts.GetValueOrDefault(change.Table, TableCounts.None) + counts;
    }

    public void Dispose()
    {
        foreach (var writer in _writers.Values) writer.Dispose();
    }

    private static BatchRefusedException Bad(string message) => new(RefusalCode.Malformed, message);

    private object? FilingId(object? url)
    {
        if (url is null) return null;
        if (url is not string address || address.Length == 0) throw Bad("A filing is its address.");
        if (!_filings.TryGetValue(address, out var id))
            _filings[address] = id = Sql.Number(_db, "INSERT INTO filings (url) VALUES ($0) RETURNING id", address);
        return id;
    }

    private void NoteRemoved(string table, string market, int rows)
    {
        if (rows > 0) Removed[(table, market)] = Removed.GetValueOrDefault((table, market)) + rows;
    }

    private sealed class TableWriter : IDisposable
    {
        private readonly BatchWriter _owner;
        private readonly IReadOnlyList<string> _columns;
        private readonly int[] _keyAt;
        private readonly int _filingAt, _marketAt;
        private readonly SqliteCommand _find, _insert, _update, _delete;

        public TableWriter(BatchWriter owner, FactTable table, IReadOnlyList<string> columns)
        {
            (_owner, Table, _columns) = (owner, table, columns);
            _keyAt = [.. table.Key.Select(k => columns.ToList().IndexOf(k.Name))];
            _filingAt = columns.ToList().IndexOf(FactTables.Filing);
            _marketAt = columns.ToList().IndexOf("market");
            var stored = columns.Select(c => c == FactTables.Filing ? "filing_id" : c).ToList();
            var values = new object?[columns.Count];
            var key = new object?[table.Key.Count];
            _find = Sql.Command(owner._db, $"{Sql.Select(table, columns)} WHERE {Sql.Where(table, 0, "t.")}{(table.ReplacedAsSet ? " ORDER BY t.rowid" : "")}", key);
            _insert = Sql.Command(owner._db, $"INSERT INTO {table.Name} ({string.Join(", ", stored)}) VALUES ({string.Join(", ", stored.Select((_, i) => $"${i}"))})", values);
            // In place, not removed and added again: the site reads rows in the order they are stored.
            _update = Sql.Command(owner._db, $"UPDATE {table.Name} SET {string.Join(", ", stored.Select((c, i) => $"{c} = ${i}"))} WHERE {Sql.Where(table, columns.Count)}", [.. values, .. key]);
            var market = Sql.Columns(owner._db, table).Contains("market") ? "market" : "''";
            _delete = Sql.Command(owner._db, $"DELETE FROM {table.Name} WHERE {Sql.Where(table, 0)} RETURNING {market}", key);
        }

        public FactTable Table { get; }

        public TableCounts Put(IReadOnlyList<object?> values)
        {
            Check(values, _columns.Count);
            var key = KeyOf(values);
            var existing = Sql.Rows(Set(_find, key)).FirstOrDefault();
            if (existing is null)
            {
                Set(_insert, Stored(values)).ExecuteNonQuery();
                if (Table.Rolling && _marketAt >= 0 && values[_marketAt] is string market)
                    _owner.Added[(Table.Name, market)] = _owner.Added.GetValueOrDefault((Table.Name, market)) + 1;
                return TableCounts.None with { Added = 1 };
            }
            if (existing.Zip(values).All(p => Sql.Same(p.First, p.Second))) return TableCounts.None with { Unchanged = 1 };
            Set(_update, [.. Stored(values), .. key]).ExecuteNonQuery();
            return TableCounts.None with { Changed = 1 };
        }

        /// <summary>A row that isn't there is no problem: the result is the one asked for.</summary>
        public TableCounts Delete(IReadOnlyList<object?> key)
        {
            Check(key, Table.Key.Count);
            var gone = Sql.Rows(Set(_delete, Normal(key))).ToList();
            foreach (var market in gone.GroupBy(r => (string)r[0]!)) _owner.NoteRemoved(Table.Name, market.Key, market.Count());
            return TableCounts.None with { Removed = gone.Count };
        }

        public TableCounts Replace(IReadOnlyList<object?> key, IReadOnlyList<IReadOnlyList<object?>> rows)
        {
            Check(key, Table.Key.Count);
            foreach (var row in rows)
            {
                Check(row, _columns.Count);
                if (!KeyOf(row).Zip(key, Table.Key).All(x => x.Third.Match == KeyMatch.IgnoreCase
                        ? string.Equals(x.First as string, x.Second as string, StringComparison.OrdinalIgnoreCase) : Sql.Same(x.First, x.Second)))
                    throw Bad($"{Table.Name}: a row doesn't belong to the group it was sent with.");
            }
            var existing = Sql.Rows(Set(_find, key)).ToList();
            if (existing.Count == rows.Count && existing.Zip(rows).All(p => p.First.Zip(p.Second).All(v => Sql.Same(v.First, v.Second))))
                return TableCounts.None with { Unchanged = rows.Count };
            Sql.Rows(Set(_delete, key)).Count();
            foreach (var row in rows) Set(_insert, Stored(row)).ExecuteNonQuery();
            var removed = Math.Max(0, existing.Count - rows.Count);
            _owner.NoteRemoved(Table.Name, "", removed);
            return new TableCounts(Math.Max(0, rows.Count - existing.Count), Math.Min(rows.Count, existing.Count), 0, removed);
        }

        private object?[] KeyOf(IReadOnlyList<object?> values) => Normal([.. _keyAt.Select(i => values[i])]);

        private object?[] Normal(IReadOnlyList<object?> key) =>
            [.. key.Select((v, i) => v ?? (Table.Key[i].Match == KeyMatch.MissingIsZero ? 0L : throw Bad($"{Table.Name}: '{Table.Key[i].Name}' is missing.")))];

        private object?[] Stored(IReadOnlyList<object?> values) =>
            [.. values.Select((v, i) => i == _filingAt ? _owner.FilingId(v) : v)];

        private void Check(IReadOnlyList<object?> values, int expected)
        {
            if (values.Count != expected) throw Bad($"{Table.Name}: a line has {values.Count} values, expected {expected}.");
        }

        private static SqliteCommand Set(SqliteCommand cmd, IReadOnlyList<object?> values)
        {
            for (var i = 0; i < values.Count; i++) cmd.Parameters[i].Value = values[i] ?? DBNull.Value;
            return cmd;
        }

        public void Dispose()
        {
            _find.Dispose();
            _insert.Dispose();
            _update.Dispose();
            _delete.Dispose();
        }
    }
}
