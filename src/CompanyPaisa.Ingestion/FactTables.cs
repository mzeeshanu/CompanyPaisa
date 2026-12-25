namespace CompanyPaisa.Ingestion;

/// <summary>How a key column is compared.</summary>
public enum KeyMatch
{
    Exact,
    /// <summary>Company and person ids: "aapl" and "AAPL" are the same.</summary>
    IgnoreCase,
    /// <summary>A number that may be missing (an annual figure's quarter): missing counts as 0, so two missing ones are equal.</summary>
    MissingIsZero
}

/// <summary>One column of a fact's identity.</summary>
public sealed record KeyColumn(string Name, KeyMatch Match = KeyMatch.Exact);

/// <summary>A table of facts and what identifies each one.</summary>
/// <param name="Name">The table.</param>
/// <param name="Key">The columns that identify a row or, for <paramref name="ReplacedAsSet"/>, a group of rows.</param>
/// <param name="ReplacedAsSet">Rows have no identity of their own: every row with the same key is replaced together.</param>
/// <param name="Rolling">Covers a moving stretch of time: rows leave it in every update, so only shrinking counts as losing data.</param>
public sealed record FactTable(string Name, IReadOnlyList<KeyColumn> Key, bool ReplacedAsSet = false, bool Rolling = false);

/// <summary>
/// Every table a batch may change (ADR 0003, decision 2). Anything not listed can't be written through the API. Filings
/// aren't listed: rows carry the filing's address in the <see cref="Filing"/> column, and each file numbers its own.
/// </summary>
public static class FactTables
{
    /// <summary>Stands in for the filing_id column: the filing's address as stored.</summary>
    public const string Filing = "filing";

    private static KeyColumn Id(string name) => new(name, KeyMatch.IgnoreCase);
    private static KeyColumn Is(string name) => new(name);

    public static IReadOnlyList<FactTable> All { get; } =
    [
        new("companies", [Id("company_id")]),
        new("locations", [Id("location_id")]),
        new("financials", [Is("market"), Id("company_id"), Is("period_type"), Is("fiscal_year"), new("fiscal_quarter", KeyMatch.MissingIsZero)]),
        new("executive_compensation", [Is("market"), Id("company_id"), Id("person_id"), Is("year")]),
        new("people", [Id("person_id"), Is("market")]),
        // The last 18 months: about one row in 18 leaves every month.
        new("new_executives", [Is("market"), Id("company_id"), Is("name"), Is("title"), Is("announced_on")], Rolling: true),
        new("worker_pay", [Is("market"), Id("company_id"), Is("year")]),
        new("joining_dates", [Id("company_id"), Id("person_id")]),
        new("financial_corrections", [Id("company_id"), Is("fiscal_year")]),
        new("filing_figures", [Id("company_id"), Is("fiscal_year")]),
        new("extras", [Is("key")]),
        new("meta", [Is("market"), Is("key")]),
        // The same title can repeat in one city, so a company's rows from one source are the unit.
        new("job_salaries", [Is("source"), Id("company_id")], ReplacedAsSet: true)
    ];

    private static readonly Dictionary<string, FactTable> ByName = All.ToDictionary(t => t.Name, StringComparer.Ordinal);

    public static FactTable? Find(string name) => ByName.GetValueOrDefault(name);
}
