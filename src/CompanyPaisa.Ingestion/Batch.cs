namespace CompanyPaisa.Ingestion;

/// <summary>What a batch says about itself, on its first line.</summary>
/// <param name="Format">The batch format (<see cref="BatchFormat.Version"/>).</param>
/// <param name="SchemaVersion">The database layout the rows were read from.</param>
/// <param name="BaseRevision">The revision the worker started from; the batch only fits that one.</param>
/// <param name="Job">The job that made the changes, such as daily-sec-feed.</param>
/// <param name="WorkerVersion">The worker's version.</param>
/// <param name="Columns">For each table in the batch, the columns its values are in, in order.</param>
public sealed record BatchHeader(int Format, int SchemaVersion, string BaseRevision, string Job, string WorkerVersion,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Columns);

/// <summary>One change. Values are null, <see cref="long"/>, <see cref="double"/> or <see cref="string"/>.</summary>
public abstract record Change(string Table);

/// <summary>Add this row, or make the row with the same identity look like it.</summary>
public sealed record PutRow(string Table, IReadOnlyList<object?> Values) : Change(Table);

/// <summary>Remove the row with this identity. Removals are always said, never guessed from a row that isn't there.</summary>
public sealed record DeleteRow(string Table, IReadOnlyList<object?> Key) : Change(Table);

/// <summary>Make the group with this identity exactly these rows (none removes it).</summary>
public sealed record ReplaceSet(string Table, IReadOnlyList<object?> Key, IReadOnlyList<IReadOnlyList<object?>> Rows) : Change(Table);

/// <summary>What a batch did to one table.</summary>
public sealed record TableCounts(int Added, int Changed, int Unchanged, int Removed)
{
    public static readonly TableCounts None = new(0, 0, 0, 0);
    public static TableCounts operator +(TableCounts a, TableCounts b) =>
        new(a.Added + b.Added, a.Changed + b.Changed, a.Unchanged + b.Unchanged, a.Removed + b.Removed);
}

/// <summary>What became of an accepted batch. The same batch sent again gets the same answer.</summary>
/// <param name="Changed">False when every fact was already there, so the revision stayed as it was.</param>
/// <param name="Revision">The published revision after the batch.</param>
/// <param name="Repeated">True when this batch had already been applied, and nothing was done now.</param>
public sealed record BatchResult(string BatchId, bool Changed, string Revision, DateTimeOffset AppliedAt,
    IReadOnlyDictionary<string, TableCounts> Tables, bool Repeated = false);

/// <summary>Why a batch was refused; fixed codes, so a worker can decide what to do next.</summary>
public enum RefusalCode
{
    /// <summary>Not a batch this version can read, or cut short.</summary>
    Malformed,
    TooLarge,
    /// <summary>Made by a worker with another database layout: update it.</summary>
    UnsupportedSchema,
    /// <summary>The id was used for other content.</summary>
    BatchIdReused,
    /// <summary>The data has moved on since the worker started: sync and run again.</summary>
    StaleRevision,
    /// <summary>The result would break the site's data rules.</summary>
    ChecksFailed,
    /// <summary>Removes more than an update should; needs an OK in the console.</summary>
    TooManyRemovals,
    /// <summary>A file that lost most of its content.</summary>
    MuchSmaller
}

/// <summary>A batch that wasn't applied. The published data is exactly as it was.</summary>
public sealed class BatchRefusedException(RefusalCode code, string message, Exception? inner = null) : Exception(message, inner)
{
    public RefusalCode Code { get; } = code;
}
