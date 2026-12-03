using System.ComponentModel.DataAnnotations;

namespace CompanyPaisa.Archive;

/// <summary>The "Archive" settings section.</summary>
public sealed class ArchiveOptions
{
    public const string SectionName = "Archive";

    /// <summary>The archive's root folder. Decided 2026-12-02: E:\CompanyPaisa\archive, on the PC only, never committed.</summary>
    [Required] public string Root { get; set; } = "";

    public SecArchiveOptions Sec { get; set; } = new();
}

public sealed class SecArchiveOptions
{
    /// <summary>Name and contact email the SEC requires on every request. Sent to sec.gov only.</summary>
    public string UserAgent { get; set; } = "";

    /// <summary>The SEC allows 10 a second per IP across all processes; the importer uses 8, and never runs alongside.</summary>
    [Range(0.5, 9)] public double MaxRequestsPerSecond { get; set; } = 8;

    /// <summary>Companies archived at the same time (they share the one rate limit).</summary>
    [Range(1, 8)] public int Parallelism { get; set; } = 4;

    /// <summary>How far back to archive filings.</summary>
    [Range(1, 30)] public int YearsBack { get; set; } = 10;

    /// <summary>Forms archived; empty means <see cref="AnnualReports"/>. (Not defaulted on the property: configuration
    /// binding appends to an array that already has items, which would list every form twice.)</summary>
    public string[] Forms { get; set; } = [];

    /// <summary>Decided 2026-12-02: annual reports first; 10-Q, DEF 14A and 8-K come later.</summary>
    public static readonly string[] AnnualReports = ["10-K", "10-K/A", "10-KT", "10-KT/A", "20-F", "20-F/A", "40-F", "40-F/A"];

    public IReadOnlyList<string> EffectiveForms => Forms.Length > 0 ? Forms : AnnualReports;

    /// <summary>At most this many statement pages (R*.htm) per filing: the income statement and its close relatives.</summary>
    [Range(0, 20)] public int MaxStatementPages { get; set; } = 3;
}
