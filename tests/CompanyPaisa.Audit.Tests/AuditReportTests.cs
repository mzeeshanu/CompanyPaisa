using CompanyPaisa.Extraction;
using static CompanyPaisa.Audit.Tests.Make;

namespace CompanyPaisa.Audit.Tests;

public class AuditReportTests
{
    [Theory]
    [InlineData(416_161_000_000, "416.2bn")]
    [InlineData(-18_183_000, "-18.2M")]
    [InlineData(0, "0")]
    public void Money_is_short(decimal value, string expected) => Assert.Equal(expected, AuditReport.Money(value));

    [Fact]
    public void Summarises_and_lists_what_is_not_verified()
    {
        var source = E("B", 15_301_000_000, label: "Net revenue");
        var findings = new List<Finding>
        {
            Finding(Measure.Revenue, Verdict.Verified, 100, 100) with { CompanyId = "AAPL" },
            Finding(Measure.Revenue, Verdict.Ballooned, 23_616_000_000, 15_301_000_000, source) with { CompanyId = "MA", FiscalYear = 2020 },
            Finding(Measure.Revenue, Verdict.Shrunk, 387, 484) with { CompanyId = "SRCE", ByDesign = true, Causes = ["a lender"] },
        };
        var md = AuditReport.Write(findings, new DateOnly(2026, 12, 7), "2026-12-02", [new VanishedYear("OLD", Measure.NetIncome, 2019, 5)]);
        Assert.Contains("Run 2026-12-07 on published data 2026-12-02", md);
        Assert.Contains("| Verified | 1 |", md);
        Assert.Contains("| Ballooned | 1 |", md);
        Assert.Contains("MA", md);
        Assert.Contains("15.3bn", md);
        Assert.Contains(source.Link, md);
        Assert.Contains("| OLD | Net income | 2019 |", md);
        Assert.Contains("Revenue: 1 of 3 published years inside the archive verified (33.3%).", md);
    }
}
