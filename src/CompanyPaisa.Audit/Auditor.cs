using CompanyPaisa.Extraction;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Audit;

/// <summary>Audits one company: a finding per published figure and per agreed filing figure we don't publish. Pure.</summary>
public interface IAuditor
{
    IReadOnlyList<Finding> Audit(AuditCompany company, IReadOnlyCollection<AuditDecision> decisions);
}

public sealed class Auditor(IVerdictPolicy policy, IEnumerable<IAuditRule> rules, IOptions<AuditOptions> options) : IAuditor
{
    private readonly IReadOnlyList<IAuditRule> _rules = [.. rules];
    private readonly int _firstYear = options.Value.FirstYear;
    private readonly int _historyYears = options.Value.HistoryYears;

    public IReadOnlyList<Finding> Audit(AuditCompany company, IReadOnlyCollection<AuditDecision> decisions)
    {
        var evidence = YearEvidence.Build(company.Readings, company.Currency);
        var published = company.Figures.ToDictionary(f => (f.Measure, f.FiscalYear), f => f.Value);
        var sources = company.Figures.ToDictionary(f => (f.Measure, f.FiscalYear), f => Accession(f.SourceFiling));
        var annualReports = company.Readings.Select(r => r.Accession).ToHashSet(StringComparer.Ordinal);
        var context = new RuleContext(company);
        // The company's window: its latest published year and the years before it the site shows.
        var firstYear = company.Figures.Count == 0 ? _firstYear : Math.Max(_firstYear, company.Figures.Max(f => f.FiscalYear) - _historyYears + 1);
        var findings = new List<Finding>();
        foreach (var (measure, year) in published.Keys.Concat(evidence.Years).Distinct().OrderBy(k => k.Measure).ThenBy(k => k.FiscalYear))
        {
            var other = measure == Measure.Revenue ? Measure.NetIncome : Measure.Revenue;
            var c = new AuditCase(company.CompanyId, measure, year, published.TryGetValue((measure, year), out var ours) ? ours : null,
                evidence.For(measure, year), year >= firstYear && evidence.IsCovered(year), evidence.For(other, year).Count > 0);
            if (policy.Judge(c) is not { } finding) continue;
            var verified = finding.Verdict is Verdict.Verified or Verdict.NotCovered;
            var explained = _rules.Where(r => r.OwnFigures || !verified)
                .Select(r => (Rule: r, Cause: r.Explain(finding, context))).Where(x => x.Cause is not null).ToList();
            finding = finding with
            {
                Causes = [.. finding.Causes, .. explained.Select(x => x.Cause!)],
                ByDesign = explained.Any(x => x.Rule is IDecidedPolicyRule),
                Lender = measure == Measure.Revenue && context.IsLender,
                Recast = sources.GetValueOrDefault((measure, year)) is { } source && !annualReports.Contains(source),
            };
            if (finding.Recast && !verified)
                finding = IDecidedPolicyRule.IsGap(finding.Verdict) && RecastLatest(sources[(measure, year)]!, finding)
                    ? finding with
                    {
                        Causes = [.. finding.Causes, $"a recast: ours comes from {sources[(measure, year)]}, filed after the annual reports, and the site shows a year's latest version (decided 2026-12-08)"],
                        ByDesign = true,
                    }
                    : finding with { Causes = [.. finding.Causes, $"ours comes from {sources[(measure, year)]}, a filing that is no annual report, and a later annual report gives the year again: for review"] };
            if (!verified && decisions.FirstOrDefault(d => d.Measure == measure && d.FiscalYear == year
                    && string.Equals(d.CompanyId, company.CompanyId, StringComparison.OrdinalIgnoreCase)) is { } decided)
                finding = finding with { Verdict = Verdict.Decided, Decision = $"{decided.Decision}: {decided.Note} ({decided.ReviewedOn})" };
            findings.Add(finding);
        }
        return findings;
    }

    /// <summary>A recast filing (8-K, 10-Q) no annual report has superseded: filed in the year of the latest annual report
    /// that gives the year, or later. An accession's middle part is the year it was filed (0001104659-25-111484: 2025).</summary>
    internal static bool RecastLatest(string accession, Finding f) =>
        int.TryParse(accession.AsSpan(11, 2), out var yy)
        && (f.Evidence.Count == 0 || 2000 + yy >= f.Evidence.Max(e => e.Filed.Year));

    /// <summary>The accession in a filing link ("~sec/320193/000032019326000026/" → 0000320193-26-000026).</summary>
    internal static string? Accession(string? link)
    {
        if (link is null) return null;
        var digits = link.TrimEnd('/').Split('/')[^1];
        return digits.Length == 18 && digits.All(char.IsAsciiDigit) ? $"{digits[..10]}-{digits[10..12]}-{digits[12..]}" : null;
    }
}
