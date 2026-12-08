using CompanyPaisa.Core.Services;
using CompanyPaisa.Extraction;

namespace CompanyPaisa.Audit;

/// <summary>
/// Stage 4 (ADR 0002; Zee 2026-12-07: "go with stage 4, publish the readers' figure"): which findings the site shows the
/// filing's figure for, in place of the importer's. Pure.
/// </summary>
public static class FilingFigureSelection
{
    /// <summary>
    /// A gap from a figure the readers agree on: the printed statement (B) and one more reader, or three readers. Not when
    /// the gap is one of our own decisions about how a figure is shown (by design), a reviewer ruled on it, or only two
    /// readers without B agree (Instil Bio 2025: A and D took sublease income as revenue; the statement has none). Never a
    /// lender's revenue: that is ours by decision, and a gap there (Redwood Trust's negative 2020) is for a person to review.
    /// </summary>
    /// <remarks>Also not when a later annual report restates the year (Sphere 2021: $180.4m as filed, $814.2m after the
    /// MSG Networks merger, $647.5m after the 2023 spin-off): which version a series shows is a decision, not a reading.
    /// Nor when the readers' line is the common shareholders' share after preferred dividends (UMH, Summit Hotels): net
    /// income is the company's share before them (decided 2026-11-28).</remarks>
    public static bool Publishable(Finding f) =>
        f.Verdict is Verdict.Ballooned or Verdict.Shrunk or Verdict.Differs
        && !f.ByDesign && !f.Lender && !f.Recast && f.Decision is null && f.Source is not null && f.Filed is not null
        && (f.Support.Count >= 3 || (f.Support.Count >= 2 && f.Support.Contains("B") && Standard(f.Source.Concept)))
        && !Restated(f) && !(f.Measure == Measure.NetIncome && AfterPreferredDividends(f.Source.Concept));

    /// <summary>A later annual report gives the year another figure.</summary>
    public static bool Restated(Finding f) =>
        f.Source is { } s && f.Filed is { } x
        && f.Evidence.Any(e => e.Headline && e.Filed > s.Filed && !VerdictPolicy.Agree(e.Value, x));

    /// <summary>A line of the standard taxonomies. A company's own line taken by two readers is often a part of the total
    /// (Vroom 2024: "CarStory revenue", $11.6m of $168.8m).</summary>
    private static bool Standard(string concept) =>
        concept.StartsWith("us-gaap:", StringComparison.Ordinal) || concept.StartsWith("ifrs-full:", StringComparison.Ordinal);

    private static bool AfterPreferredDividends(string concept) =>
        concept.Contains("AvailableToCommonStockholders", StringComparison.Ordinal);

    /// <summary>One row per company and year, with the filing's revenue and/or net income.</summary>
    public static IReadOnlyList<FilingFigure> Figures(IEnumerable<Finding> findings) =>
        findings.Where(Publishable)
            .GroupBy(f => (f.CompanyId, f.FiscalYear))
            .OrderBy(g => g.Key.CompanyId, StringComparer.Ordinal).ThenBy(g => g.Key.FiscalYear)
            .Select(g =>
            {
                var revenue = g.FirstOrDefault(f => f.Measure == Measure.Revenue);
                var profit = g.FirstOrDefault(f => f.Measure == Measure.NetIncome);
                var source = (revenue ?? profit)!.Source!;
                return new FilingFigure(g.Key.CompanyId, g.Key.FiscalYear, revenue?.Filed, profit?.Filed, source.Link,
                    string.Join(" ", g.OrderBy(f => f.Measure).Select(Note)));
            })
            .ToList();

    private static string Note(Finding f)
    {
        var s = f.Source!;
        var line = s.Label is { } label ? $"\"{label}\" ({s.Concept})" : s.Concept;
        return $"{(f.Measure == Measure.Revenue ? "Revenue" : "Net income")}: {s.Form} filed {s.Filed:yyyy-MM-dd}, {line}, " +
               $"readers {string.Join("", f.Support)}; the import had {AuditReport.Money(f.Ours)} ({f.Verdict}).";
    }
}
