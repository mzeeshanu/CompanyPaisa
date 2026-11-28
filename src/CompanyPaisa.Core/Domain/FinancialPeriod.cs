using CompanyPaisa.Contracts;

namespace CompanyPaisa.Core.Domain;

public sealed record FinancialPeriod
{
    public required string CompanyId { get; init; }
    public required PeriodType PeriodType { get; init; }
    public required int FiscalYear { get; init; }
    /// <summary>1-4 for quarterly rows, null for annual rows.</summary>
    public int? FiscalQuarter { get; init; }
    public required decimal Revenue { get; init; }
    public required decimal NetIncome { get; init; }
    public decimal? OperatingIncome { get; init; }
    public decimal? Eps { get; init; }
    public string? SourceFiling { get; init; }

    /// <summary>Sortable key: quarterly 2025Q3 → 20253, annual 2025 → 20250.</summary>
    public int SortKey => FiscalYear * 10 + (FiscalQuarter ?? 0);

    public string Label => PeriodType == PeriodType.Quarterly ? $"Q{FiscalQuarter} {FiscalYear}" : $"FY {FiscalYear}";

    /// <summary>
    /// The fiscal year a year ending on <paramref name="end"/> is labelled with: the calendar year most of it falls in, so
    /// retail-style years ending in January or February belong to the year before — and so do 52/53-week years ending on
    /// the Saturday nearest the end of February, which can fall in the first days of March (Apogee's years to 1 March
    /// 2025 and 28 February 2026 are 2024 and 2025, not both 2025).
    /// </summary>
    public static int FiscalYearOf(DateOnly end) => end.AddDays(-7) is var d && d.Month <= 2 ? d.Year - 1 : d.Year;
}
