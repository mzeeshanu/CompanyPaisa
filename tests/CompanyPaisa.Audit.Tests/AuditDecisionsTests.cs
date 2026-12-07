using CompanyPaisa.Extraction;

namespace CompanyPaisa.Audit.Tests;

public class AuditDecisionsTests
{
    [Fact]
    public void Reads_the_audits_rows_and_leaves_the_validators_alone()
    {
        var decisions = AuditDecisions.Parse([
            "check,company_id,match,decision,note,reviewed_on",
            "Audit: revenue,MA,2020,accept,\"gross revenue, before rebates\",2026-12-07",
            "Audit: net income,GOOS,2025,fix,\"the \"\"group\"\" profit\",2026-12-07",
            "Revenue jump,AAPL,2020,accept,ok,2026-11-01",
            "Audit: revenue,MA,not-a-year,accept,,2026-12-07",
        ]);
        Assert.Equal([
            new AuditDecision("MA", Measure.Revenue, 2020, "accept", "gross revenue, before rebates", "2026-12-07"),
            new AuditDecision("GOOS", Measure.NetIncome, 2025, "fix", "the \"group\" profit", "2026-12-07"),
        ], decisions);
    }
}
