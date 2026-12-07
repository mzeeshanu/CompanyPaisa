using CompanyPaisa.Extraction;
using static CompanyPaisa.Audit.Tests.Make;

namespace CompanyPaisa.Audit.Tests;

public class RulesTests
{
    private static RuleContext Context(bool lender = false, params PublishedFigure[] figures) =>
        new(new AuditCompany("X", "USD", ["0000000001"], figures,
            lender ? [R("A", Measure.Revenue, 2024, 500, "us-gaap:InterestAndDividendIncomeOperating")] : []));

    [Theory]
    [InlineData(100_000, 100, "1,000×")]
    [InlineData(100, 100_000, "1/1,000")]
    [InlineData(100_000_000, 100, "1,000,000×")]
    public void Scale_recognises_a_units_slip(decimal ours, decimal filed, string expected) =>
        Assert.StartsWith(expected, new ScaleRule().Explain(Finding(Measure.Revenue, Verdict.Ballooned, ours, filed), Context()));

    [Fact]
    public void Scale_ignores_an_ordinary_gap() =>
        Assert.Null(new ScaleRule().Explain(Finding(Measure.Revenue, Verdict.Ballooned, 150, 100), Context()));

    [Fact]
    public void Sign_recognises_a_turned_sign()
    {
        Assert.NotNull(new SignRule().Explain(Finding(Measure.NetIncome, Verdict.Shrunk, -100, 100), Context()));
        Assert.Null(new SignRule().Explain(Finding(Measure.NetIncome, Verdict.Shrunk, -50, 100), Context()));
    }

    [Fact]
    public void A_lenders_revenue_gap_is_by_design()
    {
        var rule = new LenderRevenueRule();
        Assert.NotNull(rule.Explain(Finding(Measure.Revenue, Verdict.Shrunk, 387, 484), Context(lender: true)));
        Assert.Null(rule.Explain(Finding(Measure.Revenue, Verdict.Shrunk, 387, 484), Context(lender: false)));
        Assert.Null(rule.Explain(Finding(Measure.Revenue, Verdict.Missing, null, 484), Context(lender: true)));
    }

    [Fact]
    public void A_lenders_negative_revenue_is_not_by_design() =>
        // Capitol Federal 2023: ours -$18.2m.
        Assert.Null(new LenderRevenueRule().Explain(Finding(Measure.Revenue, Verdict.Ballooned, -18_183, 17_600), Context(lender: true)));

    [Theory]
    [InlineData(3056, 3078, true)]     // OXY 2024: the minority's share of a profit
    [InlineData(-404.7, -410.5, true)] // SHO 2020: the minority's share of a loss
    [InlineData(6484, 6411, false)]    // MA 2020: above the group's profit is no minority's doing
    [InlineData(-420, -410.5, false)]
    public void The_shareholders_share_explains_a_gap_from_the_groups_profit(decimal ours, decimal filed, bool explained)
    {
        var group = E("B", filed, concept: "us-gaap:ProfitLoss", label: "Net income");
        var verdict = VerdictPolicy.Agree(ours, filed, VerdictPolicy.Gap) ? Verdict.Differs : Verdict.Shrunk;
        Assert.Equal(explained, new ShareholdersShareRule().Explain(Finding(Measure.NetIncome, verdict, ours, filed, group), Context()) is not null);
    }

    [Fact]
    public void The_shareholders_share_needs_the_readers_on_the_groups_line()
    {
        var attributable = E("B", 3078, concept: "us-gaap:NetIncomeLoss");
        Assert.Null(new ShareholdersShareRule().Explain(Finding(Measure.NetIncome, Verdict.Differs, 3056, 3078, attributable), Context()));
    }

    [Fact]
    public void Revenue_below_net_income_is_flagged_except_for_lenders()
    {
        var profit = new PublishedFigure(Measure.NetIncome, 2024, 200);
        var finding = Finding(Measure.Revenue, Verdict.Verified, 100, 100);
        Assert.Equal("revenue below net income", new RevenueBelowNetIncomeRule().Explain(finding, Context(false, profit)));
        Assert.Null(new RevenueBelowNetIncomeRule().Explain(finding, Context(true, profit)));
        Assert.True(new RevenueBelowNetIncomeRule().OwnFigures);
    }
}
