namespace CompanyPaisa.Core.Domain;

/// <summary>One person's reported pay at one company for one fiscal year (DEF 14A summary compensation table).</summary>
public sealed record ExecutiveCompensation
{
    public required string CompanyId { get; init; }
    /// <summary>The person, shared across companies (not per company).</summary>
    public required string PersonId { get; init; }
    public required string ExecutiveName { get; init; }
    public required string Title { get; init; }
    public required int Year { get; init; }
    public decimal Salary { get; init; }
    public decimal Bonus { get; init; }
    public decimal StockAwards { get; init; }
    public decimal Other { get; init; }
    public decimal Total { get; init; }

    // The parts of the two columns above that hold more than one kind of pay. Null = not known: the filing's table wasn't
    // read in parts, or its parts don't add up to its total. Zero = the table says nothing was paid.
    /// <summary>Cash paid under an incentive plan ("non-equity incentive plan compensation"), part of <see cref="Other"/>. Most large companies' yearly bonus.</summary>
    public decimal? CashIncentive { get; init; }
    /// <summary>Growth of the pension and above-market interest on deferred pay, part of <see cref="Other"/>. Not money received.</summary>
    public decimal? PensionGrowth { get; init; }
    /// <summary>Share options, part of <see cref="StockAwards"/>.</summary>
    public decimal? OptionAwards { get; init; }

    // What equity brought in this year, whenever it was promised (CP-199). Never part of the total above, and never added to it:
    // the same shares were counted there in the year they were promised. Null = not known, zero = nothing.
    /// <summary>The gain on the share options used in the year, before tax.</summary>
    public decimal? OptionsExercised { get; init; }
    /// <summary>The value of the shares that became theirs in the year, on that day, before tax.</summary>
    public decimal? StockVested { get; init; }
    public string? SourceFiling { get; init; }
}
