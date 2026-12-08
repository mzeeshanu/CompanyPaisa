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

    public IReadOnlyList<Finding> Audit(AuditCompany company, IReadOnlyCollection<AuditDecision> decisions)
    {
        var evidence = YearEvidence.Build(company.Readings, company.Currency);
        var published = company.Figures.ToDictionary(f => (f.Measure, f.FiscalYear), f => f.Value);
        var context = new RuleContext(company);
        var findings = new List<Finding>();
        foreach (var (measure, year) in published.Keys.Concat(evidence.Years).Distinct().OrderBy(k => k.Measure).ThenBy(k => k.FiscalYear))
        {
            var other = measure == Measure.Revenue ? Measure.NetIncome : Measure.Revenue;
            var c = new AuditCase(company.CompanyId, measure, year, published.TryGetValue((measure, year), out var ours) ? ours : null,
                evidence.For(measure, year), year >= _firstYear && evidence.IsCovered(year), evidence.For(other, year).Count > 0);
            if (policy.Judge(c) is not { } finding) continue;
            var verified = finding.Verdict is Verdict.Verified or Verdict.NotCovered;
            var explained = _rules.Where(r => r.OwnFigures || !verified)
                .Select(r => (Rule: r, Cause: r.Explain(finding, context))).Where(x => x.Cause is not null).ToList();
            finding = finding with
            {
                Causes = [.. finding.Causes, .. explained.Select(x => x.Cause!)],
                ByDesign = explained.Any(x => x.Rule is IDecidedPolicyRule),
            };
            if (!verified && decisions.FirstOrDefault(d => d.Measure == measure && d.FiscalYear == year
                    && string.Equals(d.CompanyId, company.CompanyId, StringComparison.OrdinalIgnoreCase)) is { } decided)
                finding = finding with { Verdict = Verdict.Decided, Decision = $"{decided.Decision}: {decided.Note} ({decided.ReviewedOn})" };
            findings.Add(finding);
        }
        return findings;
    }
}
