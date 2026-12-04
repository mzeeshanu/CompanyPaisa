using CompanyPaisa.Extraction.Statements;

namespace CompanyPaisa.Extraction.Tests;

/// <summary>Reader B on real statement pages: what the company prints as total revenue and as net income.</summary>
public sealed class StatementReaderTests
{
    private static readonly StatementReader Reader = new();

    [Fact]
    public void Reads_apple_with_the_exact_values_from_the_instance()
    {
        var filing = Filings.Of("0000320193", "0000320193-26-000026", "10-K", new(2026, 11, 3),
            new Dictionary<string, string> { ["R3.htm"] = "aapl-2026-R3.htm", ["aapl-20260926_htm.xml"] = "aapl-2026-instance.xml" });

        var readings = Reader.Read(filing);

        Assert.Equal(6, readings.Count);   // three years × revenue and net income
        var revenue = readings.Headline(Measure.Revenue, new(2026, 9, 26));
        Assert.Equal(("B", 478_834_000_000m, "USD", "Net sales"), (revenue.Reader, revenue.Value, revenue.Unit, revenue.Label));
        Assert.Equal(new DateOnly(2025, 9, 28), revenue.Start);   // from the instance, not worked out from the page
        Assert.Null(revenue.Note);
        var profit = readings.Headline(Measure.NetIncome, new(2026, 9, 26));
        Assert.Equal(("us-gaap:NetIncomeLoss", 132_175_000_000m), (profit.Concept, profit.Value));
    }

    [Fact]
    public void Reads_a_banks_net_revenues_not_its_non_interest_subtotal()
    {
        // Goldman Sachs 2016: "Total non-interest revenues" is a partial total; net revenues come after net interest income.
        var filing = Filings.Of("0000886982", "0001193125-17-056804", "10-K", new(2017, 2, 27),
            new Dictionary<string, string> { ["R2.htm"] = "gs-2016-R2.htm" });

        var readings = Reader.Read(filing);

        var revenue = readings.Headline(Measure.Revenue, new(2016, 12, 31));
        Assert.Equal(("us-gaap:RevenuesNetOfInterestExpense", 30_608_000_000m), (revenue.Concept, revenue.Value));
        Assert.Equal(new DateOnly(2016, 1, 1), revenue.Start);   // no instance: a year back from the column's end
        Assert.NotNull(revenue.Note);                            // printed value, rounded to millions
        Assert.Equal(7_398_000_000m, readings.Headline(Measure.NetIncome, new(2016, 12, 31)).Value);
    }

    [Fact]
    public void Reads_a_reits_property_revenues_and_the_shareholders_net_income()
    {
        var filing = Filings.Of("0000906345", "0000906345-21-000010", "10-K", new(2021, 2, 19),
            new Dictionary<string, string> { ["R4.htm"] = "cpt-2020-R4.htm" });

        var readings = Reader.Read(filing);

        Assert.Equal(1_043_837_000m, readings.Headline(Measure.Revenue, new(2020, 12, 31)).Value);
        var profit = readings.Headline(Measure.NetIncome, new(2020, 12, 31));
        Assert.Equal(("us-gaap:NetIncomeLoss", 123_911_000m), (profit.Concept, profit.Value));   // not "Net income" before minorities
    }

    [Fact]
    public void Reads_the_consolidated_lines_not_the_segment_breakdown()
    {
        var filing = Filings.Of("0001049480", "0001178913-26-000001", "10-K", new(2026, 3, 5),
            new Dictionary<string, string> { ["R5.htm"] = "ssys-2025-R5.htm" });

        var readings = Reader.Read(filing);

        Assert.Equal(551_102_000m, readings.Headline(Measure.Revenue, new(2025, 12, 31)).Value);
        Assert.Equal(-104_285_000m, readings.Headline(Measure.NetIncome, new(2025, 12, 31)).Value);
    }

    [Fact]
    public void Reads_an_ifrs_20f_in_its_own_currency()
    {
        var filing = Filings.Of("0001690511", "0001690511-26-000012", "20-F", new(2026, 5, 20),
            new Dictionary<string, string> { ["R3.htm"] = "goos-R3.htm", ["goos-20260329_htm.xml"] = "goos-instance.xml" });

        var readings = Reader.Read(filing);

        var revenue = readings.Headline(Measure.Revenue, new(2026, 3, 29));
        Assert.Equal((1_528_200_000m, "CAD", new DateOnly(2025, 3, 31)), (revenue.Value, revenue.Unit, revenue.Start));
        var profit = readings.Headline(Measure.NetIncome, new(2026, 3, 29));
        Assert.Equal(("ifrs-full:ProfitLossAttributableToOwnersOfParent", 22_500_000m), (profit.Concept, profit.Value));
    }

    [Fact]
    public void A_filing_without_statement_pages_gives_nothing()
    {
        var filing = Filings.Of("0000320193", "x", "10-K", new(2026, 1, 1),
            new Dictionary<string, string> { ["aapl-20260926_htm.xml"] = "aapl-2026-instance.xml" });

        Assert.Empty(Reader.Read(filing));
    }

    private static RRow Row(string label, string concept = "", decimal? value = 1m) => new(label, concept, [value]);

    [Fact]
    public void A_gain_on_securities_is_not_revenue_and_a_bank_without_a_revenue_line_gives_its_interest_income()
    {
        var rows = new[]
        {
            Row("Interest and dividend income", ""),
            Row("Total interest and dividend income", "us-gaap:InterestAndDividendIncomeOperating", 294_347_000m),
            Row("Net interest income", "us-gaap:InterestIncomeExpenseNet"),
            Row("Net gains on sales of securities", "us-gaap:GainLossOnInvestments", 37_000m),
            Row("Net income", "us-gaap:NetIncomeLoss"),
        };

        var line = StatementReader.RevenueLine(rows);

        Assert.NotNull(line);
        Assert.Equal("Total interest and dividend income", line.Label);
    }

    [Fact]
    public void A_sale_of_loans_is_not_revenue_and_a_total_net_of_interest_expense_is()
    {
        var rows = new[]
        {
            Row("Sales of loans", "us-gaap:GainLossOnSalesOfLoansNet"),
            Row("Commissions from insurance sales", "us-gaap:InsuranceCommissionsAndFees"),
            Row("Total non-interest revenues", "us-gaap:NoninterestIncome"),
            Row("Total revenues net of interest expense", "us-gaap:RevenuesNetOfInterestExpense"),
        };

        Assert.Equal("Total revenues net of interest expense", StatementReader.RevenueLine(rows)?.Label);
        Assert.Null(StatementReader.RevenueLine(rows[..2]));
    }

    [Fact]
    public void The_last_unqualified_total_is_the_revenue_line()
    {
        var rows = new[]
        {
            Row("Product revenues", "us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax"),
            Row("Total product revenues"),
            Row("Service revenues"),
            Row("Total revenues", "us-gaap:Revenues"),
            Row("Cost of revenues", "us-gaap:CostOfRevenue"),
        };

        Assert.Equal("Total revenues", StatementReader.RevenueLine(rows)?.Label);
    }

    [Fact]
    public void Net_income_skips_per_share_and_noncontrolling_lines()
    {
        var rows = new[]
        {
            Row("Net income", "us-gaap:ProfitLoss"),
            Row("Net income attributable to noncontrolling interests", "us-gaap:NetIncomeLossAttributableToNoncontrollingInterest"),
            Row("Net income per share", "us-gaap:EarningsPerShareBasic"),
        };

        Assert.Equal("us-gaap:ProfitLoss", StatementReader.NetIncomeLine(rows)?.Concept);
    }
}
