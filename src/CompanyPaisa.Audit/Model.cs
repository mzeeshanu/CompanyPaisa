using CompanyPaisa.Extraction;

namespace CompanyPaisa.Audit;

/// <summary>What the audit concludes about one published figure (ADR 0002, decision 3).</summary>
public enum Verdict
{
    /// <summary>Ours equals reader B's line, or the line two or more readers chose, in a filing for that year (within 0.5%).</summary>
    Verified,
    /// <summary>Ours is in the filing, but on another line than the one the readers take as the headline (a lender's
    /// net revenue, the shareholders' share of profit…). Not an error by itself; the cause says which line.</summary>
    OtherLine,
    /// <summary>Ours is between 0.5% and 10% from what two or more readers agree the filing says.</summary>
    Differs,
    /// <summary>Ours is more than 10% above what two or more readers agree the filing says.</summary>
    Ballooned,
    /// <summary>Ours is more than 10% below it.</summary>
    Shrunk,
    /// <summary>The readers disagree with each other and none of them backs ours.</summary>
    Disputed,
    /// <summary>Two or more readers agree on a figure for a year we don't publish.</summary>
    Missing,
    /// <summary>We publish a year inside the archive's years that no reading supports.</summary>
    Unsupported,
    /// <summary>A person ruled on it (data/curated/audit-decisions.csv).</summary>
    Decided,
    /// <summary>A year before the company's first archived annual report: nothing to check it against.</summary>
    NotCovered,
}

/// <summary>A figure as the site shows it (after hand corrections and the load-time cleanup).</summary>
/// <param name="SourceFiling">The filing link the importer recorded ("~sec/320193/000032019326000026/").</param>
public sealed record PublishedFigure(Measure Measure, int FiscalYear, decimal Value, string? SourceFiling = null);

/// <summary>Everything the audit needs for one published company.</summary>
/// <param name="Currency">The currency the site shows its figures in; readings in other currencies are left out.</param>
/// <param name="Ciks">Every SEC filer the company's figures come from (10 digits; two after a reorganisation).</param>
/// <param name="Sic">The company's SEC industry code (SIC), when the site has it.</param>
public sealed record AuditCompany(string CompanyId, string Currency, IReadOnlyList<string> Ciks, IReadOnlyList<PublishedFigure> Figures,
    IReadOnlyList<Reading> Readings, string? Sic = null);

/// <summary>One reader's figure for the year, from one filing.</summary>
/// <param name="OwnYear">True when this is the filing's own fiscal year; false for a comparative (an earlier year it repeats).</param>
public sealed record Evidence(string Reader, string Cik, string Accession, string Form, DateOnly Filed, DateOnly End, decimal Value,
    string Unit, string Concept, string? Label, bool Headline, bool OwnYear)
{
    /// <summary>The filing's folder on sec.gov.</summary>
    public string Link => $"https://www.sec.gov/Archives/edgar/data/{long.Parse(Cik)}/{Accession.Replace("-", "")}/";
}

/// <summary>The verdict on one figure, with the filing figure it was judged against and every reading for that year.</summary>
/// <param name="Ours">The published figure (null for Missing).</param>
/// <param name="Filed">What the filing says: the line ours matched, or the readers' consensus.</param>
/// <param name="Support">The readers behind <paramref name="Filed"/>.</param>
/// <param name="Source">The reading <paramref name="Filed"/> is cited from (the filing's own year, B preferred).</param>
/// <param name="Causes">What the rules recognised (a 1,000× scale slip, a lender's net revenue…).</param>
/// <param name="Decision">The reviewer's note when <see cref="Verdict.Decided"/>.</param>
/// <param name="ByDesign">A rule recognised the gap as one of our own decisions about how a figure is shown (a lender's net
/// revenue, the shareholders' share of profit): not an error, listed apart in the report.</param>
/// <param name="Lender">Revenue of a lender: its revenue is ours by decision (net interest plus non-interest income), so
/// stage 4 never replaces it with a filing's line.</param>
/// <param name="Recast">Ours comes from a filing that is no annual report (an 8-K or 10-Q recasting the year after a sale
/// or spin-off: DuPont 2018, Coherus 2023), which the readers don't read: stage 4 keeps ours. When no later annual report
/// gives the year again, it is the year's latest version, which the site shows (decided 2026-12-08): by design.</param>
public sealed record Finding(string CompanyId, Measure Measure, int FiscalYear, decimal? Ours, Verdict Verdict, decimal? Filed,
    IReadOnlyList<string> Support, Evidence? Source, IReadOnlyList<string> Causes, IReadOnlyList<Evidence> Evidence, string? Decision = null,
    bool ByDesign = false, bool Lender = false, bool Recast = false)
{
    /// <summary>Ours over the filing's figure, when both are there and the filing's isn't zero.</summary>
    public decimal? Ratio => Ours is { } o && Filed is { } f && f != 0 ? o / f : null;
}
