using CompanyPaisa.Extraction.Statements;

namespace CompanyPaisa.Extraction.Tests;

public sealed class XbrlInstanceTests
{
    private static XbrlInstance Load(string fixture)
    {
        using var stream = new MemoryStream(Fixtures.Bytes(fixture));
        return XbrlInstance.Parse(stream);
    }

    [Fact]
    public void Keeps_only_the_consolidated_figures()
    {
        var apple = Load("aapl-2026-instance.xml");

        // The instance also tags net sales by product and by region (60 facts); only the three years' totals are kept.
        var sales = apple.Facts("us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax");
        Assert.NotEmpty(sales);
        Assert.All(sales, f => Assert.Contains(f.Value, new[] { 478_834_000_000m, 416_161_000_000m, 391_035_000_000m }));
        Assert.All(sales, f => Assert.Equal("USD", f.Unit));
    }

    [Fact]
    public void Finds_a_year_by_its_end_within_three_days()
    {
        var apple = Load("aapl-2026-instance.xml");

        var year = apple.Find("us-gaap:NetIncomeLoss", null, new(2026, 9, 28));
        Assert.NotNull(year);
        Assert.Equal((new DateOnly(2025, 9, 28), new DateOnly(2026, 9, 26), 132_175_000_000m), (year.Start, year.End, year.Value));
        Assert.Null(apple.Find("us-gaap:NetIncomeLoss", null, new(2026, 6, 27)));
    }

    [Fact]
    public void Names_ifrs_concepts_with_the_standard_prefix()
    {
        var goose = Load("goos-instance.xml");

        var profit = goose.Find("ifrs-full:ProfitLossAttributableToOwnersOfParent", null, new(2026, 3, 29));
        Assert.NotNull(profit);
        Assert.Equal((22_500_000m, "CAD"), (profit.Value, profit.Unit));
    }
}
