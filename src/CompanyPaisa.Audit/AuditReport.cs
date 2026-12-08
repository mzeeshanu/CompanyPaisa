using System.Globalization;
using System.Text;
using CompanyPaisa.Extraction;

namespace CompanyPaisa.Audit;

/// <summary>A year we published at the last audit and no longer do.</summary>
public sealed record VanishedYear(string CompanyId, Measure Measure, int FiscalYear, decimal Value);

/// <summary>data/audit-report.md: the summary, then every figure that isn't verified, with its filing. Pure.</summary>
public static class AuditReport
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    private static readonly (Verdict Verdict, string Title, string About)[] Sections =
    [
        (Verdict.Ballooned, "Ballooned", "Ours is more than 10% above what two or more readers agree the filing says."),
        (Verdict.Shrunk, "Shrunk", "Ours is more than 10% below it."),
        (Verdict.Missing, "Missing", "Two or more readers agree on a figure for a year we don't publish."),
        (Verdict.Unsupported, "Unsupported", "We publish a year inside the archived years that no reading supports."),
        (Verdict.Disputed, "Disputed", "The readers disagree with each other and none of them backs ours."),
        (Verdict.Differs, "Differs by 0.5–10%", "Ours is close to the filing's figure but not equal to it."),
        (Verdict.OtherLine, "On another line of the filing", "Ours is in the filing, on another line than the readers' headline; usually a rule of ours (the cause says which)."),
        (Verdict.Decided, "Decided", "A reviewer ruled on these (data/curated/audit-decisions.csv)."),
    ];

    /// <param name="fromFilings">Company-years the site shows the filing's own figure for (stage 4's filing_figures).</param>
    public static string Write(IReadOnlyList<Finding> findings, DateOnly runDate,
        string publishedVersion, IReadOnlyList<VanishedYear> vanished, int fromFilings = 0)
    {
        var md = new StringBuilder();
        md.AppendLine("# Audit report").AppendLine();
        md.AppendLine(Invariant, $"Every published SEC annual figure checked against the archived filings by four readers that share no code (ADR 0002; CP-108). Run {runDate:yyyy-MM-dd} on published data {publishedVersion}. Report only: nothing is blocked.").AppendLine();
        md.AppendLine("Readers: **A** company facts as filed, **B** the income statement as printed, **C** EdgarTools, **D** the SEC's Financial Statement Data Sets. A filing's figure counts when B shows it or two readers agree on it (within 0.5%); ours is judged against every filing for the year, so a restated year is still verified.").AppendLine();

        md.AppendLine("| Verdict | Revenue | of which by design | Net income | of which by design |").AppendLine("|---|---:|---:|---:|---:|");
        foreach (var verdict in Enum.GetValues<Verdict>())
        {
            var rev = findings.Where(f => f.Verdict == verdict && f.Measure == Measure.Revenue).ToList();
            var ni = findings.Where(f => f.Verdict == verdict && f.Measure == Measure.NetIncome).ToList();
            if (rev.Count + ni.Count > 0)
                md.AppendLine(Invariant, $"| {verdict} | {rev.Count:N0} | {Design(rev)} | {ni.Count:N0} | {Design(ni)} |");
        }
        foreach (var measure in new[] { Measure.Revenue, Measure.NetIncome })
        {
            var checkedFigures = findings.Count(f => f.Measure == measure && f.Ours is not null && f.Verdict != Verdict.NotCovered);
            var verified = findings.Count(f => f.Measure == measure && f.Verdict == Verdict.Verified);
            if (checkedFigures > 0)
                md.AppendLine().Append(Invariant, $"{Name(measure)}: {verified:N0} of {checkedFigures:N0} published years inside the archive verified ({100.0 * verified / checkedFigures:F1}%).");
        }
        md.AppendLine().AppendLine();
        if (fromFilings > 0)
            md.AppendLine(Invariant, $"Stage 4: for {fromFilings:N0} company-years the site shows the filing's own figure, where the readers agreed on it and the import differed (the `filing_figures` table; the auditor's publish command). They count as verified above.").AppendLine();

        md.AppendLine("## Years gone since the last audit").AppendLine();
        if (vanished.Count == 0) md.AppendLine("None.").AppendLine();
        else
        {
            md.AppendLine("| Company | Measure | Year | Was |").AppendLine("|---|---|---:|---:|");
            foreach (var v in vanished.OrderBy(v => v.CompanyId, StringComparer.Ordinal).ThenBy(v => v.FiscalYear))
                md.AppendLine(Invariant, $"| {v.CompanyId} | {Name(v.Measure)} | {v.FiscalYear} | {Money(v.Value)} |");
            md.AppendLine();
        }

        var own = findings.Where(f => f.Verdict is Verdict.Verified && f.Causes.Any(c => c != VerdictPolicy.NoSalesNote)).ToList();
        md.AppendLine("## Our own figures: rules").AppendLine();
        md.AppendLine("Verified figures that a rule about our own data flags (revenue below net income). Quarters that don't add up to the year are the validator's check, which matches each off-calendar year's quarters properly.").AppendLine();
        if (own.Count == 0) md.AppendLine("None.").AppendLine();
        else
        {
            md.AppendLine("| Company | Measure | Year | Ours | Rule |").AppendLine("|---|---|---:|---:|---|");
            foreach (var f in own.OrderBy(f => f.CompanyId, StringComparer.Ordinal).ThenBy(f => f.FiscalYear))
                md.AppendLine(Invariant, $"| {f.CompanyId} | {Name(f.Measure)} | {f.FiscalYear} | {Money(f.Ours)} | {Cell(string.Join("; ", f.Causes))} |");
            md.AppendLine();
        }

        foreach (var (verdict, title, about) in Sections)
        {
            var rows = findings.Where(f => f.Verdict == verdict).ToList();
            md.AppendLine(Invariant, $"## {title} ({rows.Count:N0})").AppendLine().AppendLine(about).AppendLine();
            if (rows.Count == 0) { md.AppendLine("None.").AppendLine(); continue; }
            var causes = rows.SelectMany(f => f.Causes.Select(Cause)).GroupBy(c => c).OrderByDescending(g => g.Count()).ToList();
            if (causes.Count > 0)
            {
                md.AppendLine("Causes the rules recognised: " + string.Join("; ", causes.Select(g => $"{g.Key} ({g.Count():N0})")) + ".").AppendLine();
            }
            var unexplained = rows.Where(f => !f.ByDesign).ToList();
            var byDesign = rows.Where(f => f.ByDesign).ToList();
            Table(md, unexplained);
            if (byDesign.Count > 0)
            {
                md.AppendLine().AppendLine(Invariant, $"By design ({byDesign.Count:N0}): the gap is one of our own decisions about how the figure is shown. One line per company.").AppendLine();
                md.AppendLine("| Company | Measure | Years | Gap | Line | Cause |").AppendLine("|---|---|---|---|---|---|");
                foreach (var g in byDesign.GroupBy(f => (f.CompanyId, f.Measure)).OrderBy(g => g.Key.CompanyId, StringComparer.Ordinal).ThenBy(g => g.Key.Measure))
                {
                    var years = g.Select(f => f.FiscalYear).Order().ToList();
                    var gaps = g.Select(f => f.Ratio).OfType<decimal>().Select(r => r - 1).ToList();
                    var gap = gaps.Count == 0 ? "" : gaps.Min() == gaps.Max() ? gaps[0].ToString("+0%;-0%", Invariant)
                        : $"{gaps.Min().ToString("+0%;-0%", Invariant)} to {gaps.Max().ToString("+0%;-0%", Invariant)}";
                    var line = g.Select(f => f.Source?.Label ?? f.Source?.Concept).OfType<string>().GroupBy(x => x).OrderByDescending(x => x.Count()).FirstOrDefault()?.Key ?? "";
                    var cause = g.SelectMany(f => f.Causes).Select(Cause).Distinct().FirstOrDefault() ?? "";
                    md.AppendLine(Invariant, $"| {g.Key.CompanyId} | {Name(g.Key.Measure)} | {Years(years)} | {gap} | {Cell(line)} | {Cell(cause)} |");
                }
            }
            md.AppendLine();
        }
        return md.ToString();
    }

    private static string Design(IReadOnlyCollection<Finding> rows) =>
        rows.Count(f => f.ByDesign) is var n && n > 0 ? n.ToString("N0", Invariant) : "";

    private static void Table(StringBuilder md, IReadOnlyList<Finding> rows)
    {
        if (rows.Count == 0) return;
        md.AppendLine("| Company | Measure | Year | Ours | Filing | Gap | Readers | Line | Filing | Cause |");
        md.AppendLine("|---|---|---:|---:|---:|---:|---|---|---|---|");
        foreach (var f in rows.OrderByDescending(f => f.Ratio is { } r && r > 0 ? Math.Abs(Math.Log((double)r)) : double.MaxValue)
                     .ThenBy(f => f.CompanyId, StringComparer.Ordinal).ThenBy(f => f.FiscalYear))
        {
            var s = f.Source;
            var filing = s is null ? "" : $"[{s.Form} {s.Filed:yyyy-MM-dd}]({s.Link})";
            var gap = f.Ratio is { } r ? (r - 1).ToString("+0.0%;-0.0%", Invariant) : "";
            var line = s is null ? "" : Cell(s.Label ?? s.Concept);
            var cause = Cell(string.Join("; ", f.Decision is { } d ? [d, .. f.Causes] : f.Causes));
            md.AppendLine(Invariant, $"| {f.CompanyId} | {Name(f.Measure)} | {f.FiscalYear} | {Money(f.Ours)} | {Money(f.Filed)} | {gap} | {string.Join("", f.Support)} | {line} | {filing} | {cause} |");
        }
    }

    /// <summary>A cause without its figures, for counting (a decided policy's cause → the part before its colon).</summary>
    private static string Cause(string cause) =>
        cause.StartsWith("ours is the filing's line", StringComparison.Ordinal) ? "another line of the filing"
        : cause.Contains(" (decided ", StringComparison.Ordinal) && cause.IndexOf(':', StringComparison.Ordinal) is > 0 and var colon ? cause[..colon]
        : cause;

    /// <summary>2016–2019, 2022, 2024–2025.</summary>
    private static string Years(IReadOnlyList<int> years)
    {
        var parts = new List<string>();
        for (var i = 0; i < years.Count;)
        {
            var j = i;
            while (j + 1 < years.Count && years[j + 1] == years[j] + 1) j++;
            parts.Add(i == j ? $"{years[i]}" : $"{years[i]}–{years[j]}");
            i = j + 1;
        }
        return string.Join(", ", parts);
    }

    private static string Name(Measure m) => m == Measure.Revenue ? "Revenue" : "Net income";

    private static string Cell(string text) => text.Replace("|", "\\|", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);

    /// <summary>Compact amounts: 416.2bn, 54.0M, 31,779.</summary>
    public static string Money(decimal? value)
    {
        if (value is not { } v) return "";
        var a = Math.Abs(v);
        return a >= 1_000_000_000m ? (v / 1_000_000_000m).ToString("0.0", Invariant) + "bn"
            : a >= 1_000_000m ? (v / 1_000_000m).ToString("0.0", Invariant) + "M"
            : v.ToString("N0", Invariant);
    }
}
