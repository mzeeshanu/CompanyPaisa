using CompanyPaisa.Extraction.Statements;

namespace CompanyPaisa.Extraction.Tests;

public sealed class RPageTests
{
    [Fact]
    public void Reads_apples_income_statement_page()
    {
        var page = RPage.Parse(Fixtures.Text("aapl-2026-R3.htm"));

        Assert.Equal("USD", page.Currency);
        Assert.Equal(1_000_000m, page.Scale);
        Assert.Equal([new RColumn(12, new(2026, 9, 26)), new RColumn(12, new(2025, 9, 27)), new RColumn(12, new(2024, 9, 28))], page.Columns);
        var sales = page.Rows[0];
        Assert.Equal(("Net sales", "us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax"), (sales.Label, sales.Concept));
        Assert.Equal([478_834_000_000m, 416_161_000_000m, 391_035_000_000m], sales.Values);
    }

    [Theory]
    [InlineData("cpt-2020-R4.htm", 1_043_837_000, 8_052_000)]   // footnote cells ("fn") beside the values: "[1] 8,052"
    [InlineData("cpt-2023-R5.htm", 1_542_027_000, 0)]           // footnote marker cells ("th") between them: "[1] 0"
    public void Skips_footnote_cells_beside_the_values(string fixture, long revenue, long equityIncome)
    {
        var page = RPage.Parse(Fixtures.Text(fixture));

        Assert.Equal(1_000m, page.Scale);   // "shares in Thousands, $ in Thousands"
        Assert.Equal(revenue, page.Rows.First(r => r.Concept == "us-gaap:OperatingLeaseLeaseIncome").Values[0]);
        var equity = page.Rows.First(r => r.Label == "Equity in income of joint ventures");
        Assert.Equal(3, equity.Values.Count);
        Assert.Equal(equityIncome, equity.Values[0]);
        Assert.Equal(-1_972_000m, RPage.Parse(Fixtures.Text("cpt-2020-R4.htm")).Rows.First(r => r.Label == "Income tax expense").Values[0]);
    }

    [Fact]
    public void Stops_at_the_breakdown_by_segment()
    {
        var page = RPage.Parse(Fixtures.Text("ssys-2025-R5.htm"));

        Assert.Equal(1m, page.Scale);
        var sales = Assert.Single(page.Rows, r => r.Concept == "us-gaap:Revenues");
        Assert.Equal([551_102_000m, 572_458_000m, 627_598_000m], sales.Values);
    }

    [Fact]
    public void Reads_an_ifrs_statement_in_another_currency()
    {
        var page = RPage.Parse(Fixtures.Text("goos-R3.htm"));

        Assert.Equal(("CAD", 1_000_000m), (page.Currency, page.Scale));
        Assert.Equal(new RColumn(12, new(2026, 3, 29)), page.Columns[0]);
        Assert.Equal(1_528_200_000m, page.Rows.First(r => r.Concept == "ifrs-full:Revenue").Values[0]);
    }

    [Theory]
    [InlineData("Consolidated Statements of Earnings - USD ($) shares in Millions, $ in Millions", "USD", 1_000_000)]
    [InlineData("Consolidated Statements Of Income - USD ($) $ in Thousands", "USD", 1_000)]
    [InlineData("Consolidated Statements of Operations - USD ($) shares in Thousands", "USD", 1)]
    [InlineData("Consolidated Statements of Income - CAD ($) $ in Millions", "CAD", 1_000_000)]
    [InlineData("Income Statement", null, 1)]
    public void Reads_the_currency_and_the_money_scale_from_the_title(string title, string? currency, long scale) =>
        Assert.Equal((currency, (decimal)scale), RPage.Units(title));

    [Theory]
    [InlineData("$ 416,161", 1_000, 416_161_000)]
    [InlineData("(321)", 1, -321)]
    [InlineData("$ (1.28)", 1, -1.28)]
    [InlineData("1,528.2", 1_000_000, 1_528_200_000)]
    public void Reads_a_printed_number(string cell, long scale, double expected) =>
        Assert.Equal((decimal)expected, RPage.Number(cell, scale));

    [Theory]
    [InlineData("")]
    [InlineData("[1]")]
    [InlineData("No")]
    public void A_cell_that_is_no_number_is_empty(string cell) => Assert.Null(RPage.Number(cell, 1));

    [Theory]
    [InlineData("12 Months Ended", 12)]
    [InlineData("52 Weeks Ended", 12)]
    [InlineData("53 Weeks Ended", 12)]
    [InlineData("3 Months Ended", 3)]
    public void Reads_the_period_length(string header, int months) => Assert.Equal(months, RPage.MonthsOf(header));
}
