using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;

namespace CompanyPaisa.Core.Services;

/// <summary>
/// A year's figure as the company's filing gives it, where the importer's own figure differed and the audit's readers agree
/// on the filing's (ADR 0002, stage 4 "publish"; Zee 2026-12-07: "go with stage 4, publish the readers' figure"). Written
/// by the auditor's publish command into the filing_figures table; applied as the data loads, after the hand corrections,
/// which win.
/// </summary>
/// <param name="Revenue">The filing's revenue, or null to keep ours.</param>
/// <param name="NetIncome">The filing's net income, or null to keep ours.</param>
/// <param name="Source">The filing the figure was read from (its sec.gov folder), shown as the year's source.</param>
/// <param name="Note">Which readers agreed, on which line, and what the importer had.</param>
public sealed record FilingFigure(string CompanyId, int FiscalYear, decimal? Revenue, decimal? NetIncome, string Source, string Note);

public static class FilingFigures
{
    /// <summary>How far a year's four quarters may be from the year and still be taken to add up to it.</summary>
    private const decimal QuarterTolerance = 0.02m;

    /// <summary>The figures applied; the years they set (for the cleanup to leave alone); quarters dropped; figures that
    /// matched no stored year.</summary>
    public sealed record Result(List<FinancialPeriod> Financials, HashSet<(string CompanyId, int FiscalYear)> Covered,
        int QuartersDropped, List<FilingFigure> Unmatched);

    /// <param name="handCorrected">Years set by hand: a person's review is the last word, so the filing's figure is skipped.</param>
    public static Result Apply(IReadOnlyList<FinancialPeriod> financials, IReadOnlyList<FilingFigure> figures,
        IReadOnlySet<(string CompanyId, int FiscalYear)> handCorrected)
    {
        var byYear = figures.Where(f => !handCorrected.Contains((f.CompanyId, f.FiscalYear)))
            .GroupBy(f => (Id: f.CompanyId.ToUpperInvariant(), f.FiscalYear)).ToDictionary(g => g.Key, g => g.Last());
        var covered = new HashSet<(string CompanyId, int FiscalYear)>(new FinancialCorrections.KeyComparer());
        var output = new List<FinancialPeriod>(financials.Count);
        var dropped = 0;
        foreach (var company in financials.GroupBy(f => f.CompanyId, StringComparer.OrdinalIgnoreCase))
        {
            var rows = company.ToList();
            var dropYears = new HashSet<int>();
            for (var i = 0; i < rows.Count; i++)
            {
                var a = rows[i];
                if (a.PeriodType != PeriodType.Annual || !byYear.TryGetValue((a.CompanyId.ToUpperInvariant(), a.FiscalYear), out var f)) continue;
                covered.Add((a.CompanyId, a.FiscalYear));
                var updated = a with { Revenue = f.Revenue ?? a.Revenue, NetIncome = f.NetIncome ?? a.NetIncome, SourceFiling = f.Source };
                rows[i] = updated;
                // Quarters that added up to our old year and not to the filing's are on the old basis: leave them out, as the
                // importer does for a year restated after its quarters (a chart never mixes the two).
                var quarters = rows.Where(q => q.PeriodType == PeriodType.Quarterly && q.FiscalYear == a.FiscalYear).ToList();
                if (quarters.Count == 4 && AddsUp(quarters.Sum(q => q.Revenue), a.Revenue) && !AddsUp(quarters.Sum(q => q.Revenue), updated.Revenue))
                    dropYears.Add(a.FiscalYear);
            }
            foreach (var r in rows)
            {
                if (r.PeriodType == PeriodType.Quarterly && dropYears.Contains(r.FiscalYear)) { dropped++; continue; }
                output.Add(r);
            }
        }
        var unmatched = byYear.Where(kv => !covered.Contains((kv.Value.CompanyId, kv.Value.FiscalYear))).Select(kv => kv.Value).ToList();
        return new Result(output, covered, dropped, unmatched);
    }

    private static bool AddsUp(decimal quarters, decimal year) => Math.Abs(quarters - year) <= QuarterTolerance * Math.Abs(year);
}
