namespace CompanyPaisa.Core.Domain;

/// <summary>
/// When someone joined a company, read from its proxy statement ("Ms. Lee joined the Company in March 2023"). The first year
/// a company reported paying someone isn't that: officers often work there for years before they are among the top paid.
/// </summary>
public sealed record JoiningDate
{
    public required string CompanyId { get; init; }
    public required string PersonId { get; init; }
    public required int Year { get; init; }
    /// <summary>The first day, or the first of the month when only the month is given; null when only the year is.</summary>
    public DateOnly? On { get; init; }
    /// <summary>The words it was read from.</summary>
    public required string Evidence { get; init; }
    public required string SourceFiling { get; init; }
}
