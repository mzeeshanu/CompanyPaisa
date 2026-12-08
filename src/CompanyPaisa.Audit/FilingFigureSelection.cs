using CompanyPaisa.Core.Services;
using CompanyPaisa.Extraction;

namespace CompanyPaisa.Audit;

/// <summary>
/// Stage 4 (ADR 0002; Zee 2026-12-07: "go with stage 4, publish the readers' figure"): which findings the site shows the
/// filing's figure for, in place of the importer's. Pure.
/// </summary>
public static class FilingFigureSelection
{
    /// <summary>The figure stage 4 shows, the reading it is cited from, and the readers behind it.</summary>
    public sealed record Choice(decimal Value, Evidence Source, IReadOnlyList<string> Support);

    /// <summary>
    /// A gap from a figure the readers agree on: the printed statement (B) and one more reader, or three readers. Not when
    /// the gap is one of our own decisions about how a figure is shown (by design), a reviewer ruled on it, or only two
    /// readers without B agree (Instil Bio 2025: A and D took sublease income as revenue; the statement has none). Never a
    /// lender's revenue: that is ours by decision, and a gap there (Redwood Trust's negative 2020) is for a person to review.
    /// </summary>
    /// <remarks>When a later annual report restates the year, the site shows the latest version (decided 2026-12-08):
    /// the figure the readers agree on in the newest annual report that gives the year (Sphere 2021: $180.4m as filed,
    /// $814.2m after the MSG Networks merger, $647.5m after the 2023 spin-off; the site shows $647.5m). Never net income
    /// on the common shareholders' line after preferred dividends (UMH, Summit Hotels): net income is the company's share
    /// before them (decided 2026-11-28).</remarks>
    public static bool Publishable(Finding f) => Choose(f) is not null;

    public static Choice? Choose(Finding f)
    {
        if (f.Verdict is not (Verdict.Ballooned or Verdict.Shrunk or Verdict.Differs)
            || f.ByDesign || f.Lender || f.Recast || f.Decision is not null || f.Source is null || f.Filed is null) return null;
        var choice = Restated(f) ? Latest(f) : new Choice(f.Filed.Value, f.Source, f.Support);
        if (choice is null || !Agreed(choice)) return null;
        if (f.Measure == Measure.NetIncome && AfterPreferredDividends(choice.Source.Concept)) return null;
        return f.Ours is { } o && (VerdictPolicy.Agree(o, choice.Value) || UnitsApart(o, choice.Value)) ? null : choice;
    }

    /// <summary>The printed statement (B) and one more reader on a standard line, or any three readers.</summary>
    private static bool Agreed(Choice c) =>
        c.Support.Count >= 3 || (c.Support.Count >= 2 && c.Support.Contains("B") && Standard(c.Source.Concept));

    /// <summary>A later annual report gives the year another figure.</summary>
    public static bool Restated(Finding f) =>
        f.Source is { } s && f.Filed is { } x
        && f.Evidence.Any(e => e.Headline && e.Filed > s.Filed && !VerdictPolicy.Agree(e.Value, x));

    /// <summary>What the readers agree on in the newest annual report that gives the year, B's reading first.</summary>
    private static Choice? Latest(Finding f)
    {
        var newest = f.Evidence.Where(e => e.Headline).Max(e => e.Filed);
        var inNewest = f.Evidence.Where(e => e.Headline && e.Filed == newest).OrderBy(e => e.Reader != "B").ThenBy(e => e.Reader).ToList();
        return inNewest
            .Select(e => new Choice(e.Value, e, inNewest.Where(o => VerdictPolicy.Agree(o.Value, e.Value)).Select(o => o.Reader).Distinct().Order().ToList()))
            .FirstOrDefault(Agreed);
    }

    /// <summary>A line of the standard taxonomies. A company's own line taken by two readers is often a part of the total
    /// (Vroom 2024: "CarStory revenue", $11.6m of $168.8m).</summary>
    private static bool Standard(string concept) =>
        concept.StartsWith("us-gaap:", StringComparison.Ordinal) || concept.StartsWith("ifrs-full:", StringComparison.Ordinal);

    private static bool AfterPreferredDividends(string concept) =>
        concept.Contains("AvailableToCommonStockholders", StringComparison.Ordinal)
        || concept.Contains("UndistributedEarnings", StringComparison.Ordinal);

    /// <summary>Ours is the figure times 1,000 or 1,000,000: the filing's line has lost its scale (SUNation 2021: the
    /// 2023 10-K's comparative tagged $38,162 for $38.2m), so the figure is no correction.</summary>
    private static bool UnitsApart(decimal ours, decimal value) =>
        value != 0 && (VerdictPolicy.Agree(ours, value * 1_000m, 0.01m) || VerdictPolicy.Agree(ours, value * 1_000_000m, 0.01m));

    /// <summary>One row per company and year, with the filing's revenue and/or net income.</summary>
    public static IReadOnlyList<FilingFigure> Figures(IEnumerable<Finding> findings) =>
        findings.Select(f => (Finding: f, Choice: Choose(f))).Where(x => x.Choice is not null)
            .GroupBy(x => (x.Finding.CompanyId, x.Finding.FiscalYear))
            .OrderBy(g => g.Key.CompanyId, StringComparer.Ordinal).ThenBy(g => g.Key.FiscalYear)
            .Select(g =>
            {
                var revenue = g.FirstOrDefault(x => x.Finding.Measure == Measure.Revenue).Choice;
                var profit = g.FirstOrDefault(x => x.Finding.Measure == Measure.NetIncome).Choice;
                return new FilingFigure(g.Key.CompanyId, g.Key.FiscalYear, revenue?.Value, profit?.Value, (revenue ?? profit)!.Source.Link,
                    string.Join(" ", g.OrderBy(x => x.Finding.Measure).Select(x => Note(x.Finding, x.Choice!))));
            })
            .ToList();

    private static string Note(Finding f, Choice c)
    {
        var s = c.Source;
        var line = s.Label is { } label ? $"\"{label}\" ({s.Concept})" : s.Concept;
        return $"{(f.Measure == Measure.Revenue ? "Revenue" : "Net income")}: {s.Form} filed {s.Filed:yyyy-MM-dd}, {line}, " +
               $"readers {string.Join("", c.Support)}{(c.Source != f.Source ? ", the latest version (restated)" : "")}; the import had {AuditReport.Money(f.Ours)} ({f.Verdict}).";
    }
}
