using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Importer.Financials;

namespace CompanyPaisa.Core.Tests;

/// <summary>Years with a net result and no revenue line (review of 2026-11-28, "annual figures missing, quarters only").</summary>
public class PreRevenueYearTests
{
    private static string Fact(decimal value, string start, string end, string form, string? frame) =>
        $$"""{ "start": "{{start}}", "end": "{{end}}", "val": {{value}}, "accn": "A-{{form}}", "form": "{{form}}", "filed": "2026-03-01"{{(frame is null ? "" : $", \"frame\": \"{frame}\"")}} }""";

    private static string Year(decimal value) => Fact(value, "2025-01-01", "2025-12-31", "10-K", "CY2025");
    private static string Quarter(decimal value) => Fact(value, "2025-07-01", "2025-09-30", "10-Q", "CY2025Q3");

    private static string Facts(params (string Concept, string Facts)[] concepts) =>
        "{ \"facts\": { \"us-gaap\": {" + string.Join(",", concepts.Select(c => "\"" + c.Concept + "\": { \"units\": { \"USD\": [" + c.Facts + "] } }")) + "} } }";

    private static IReadOnlyList<FinancialPeriod> Annual(string json) =>
        new XbrlFinancialsExtractor().Extract("X", 1, json, 10).Periods.Where(p => p.PeriodType == PeriodType.Annual).ToList();

    [Fact]
    public void A_year_with_a_net_loss_and_no_revenue_line_is_shown_with_no_revenue()
    {
        // Oklo 2025: its 10-K's income statement starts at operating expenses; its 10-Qs tag revenues of zero.
        var json = Facts(("Revenues", Quarter(0)), ("NetIncomeLoss", Year(-110_000_000m) + "," + Quarter(-29_700_000m)),
            ("InvestmentIncomeInterest", Year(25_000_000m)), ("OperatingExpenses", Year(139_294_000m)), ("OperatingIncomeLoss", Year(-139_294_000m)));
        // Nautilus tags no operating loss: a net loss of most of its expenses shows the same.
        var nautilus = Facts(("Revenues", Quarter(0)), ("NetIncomeLoss", Year(-59_000_000m)), ("OperatingExpenses", Year(66_837_000m)));

        var year = Assert.Single(Annual(json));
        Assert.Equal((2025, 0m, -110_000_000m), (year.FiscalYear, year.Revenue, year.NetIncome));
        Assert.Equal(0m, Assert.Single(Annual(nautilus)).Revenue);
    }

    [Fact]
    public void A_year_whose_income_statement_is_missing_from_the_sec_figures_is_no_year_without_sales()
    {
        // American Homes 4 Rent: its recent 10-Ks' revenue isn't in the SEC's figures; a $513M profit on $1.58bn of costs.
        var json = Facts(("Revenues", Quarter(0)), ("NetIncomeLoss", Year(513_392_000m)), ("CostsAndExpenses", Year(1_583_566_000m)));
        var noLines = Facts(("Revenues", Quarter(0)), ("NetIncomeLoss", Year(-60_000_000m)));

        Assert.Empty(Annual(json));
        Assert.Empty(Annual(noLines));
    }

    [Fact]
    public void Revenue_tagged_under_a_concept_we_dont_read_leaves_the_year_out()
    {
        // Milestone's collaboration revenue: the year has revenue, just not on a line we take, so it stays a gap, never a zero.
        var json = Facts(("Revenues", Quarter(0)), ("NetIncomeLoss", Year(-60_000_000m)), ("OperatingExpenses", Year(61_000_000m)),
            ("OperatingIncomeLoss", Year(-61_000_000m)),
            ("RevenueFromCollaborativeArrangementExcludingRevenueFromContractWithCustomer", Year(1_000_000m)));

        Assert.Empty(Annual(json));
    }

    [Fact]
    public void A_few_stale_dollar_facts_dont_make_a_canadian_reporter_a_dollar_one()
    {
        // Draganfly: Canadian dollars throughout, but a 6-K of 2024 tagged a quarter in US dollars.
        static string Cad(string concept, params string[] facts) => "\"" + concept + "\": { \"units\": { \"CAD\": [" + string.Join(",", facts) + "], \"USD\": ["
            + Fact(concept == "Revenue" ? 1_733_000m : -7_092_000m, "2024-04-01", "2024-06-30", "6-K", "CY2024Q2") + "] } }";
        string Years(decimal a, decimal b, decimal c) => string.Join(",", Fact(a, "2023-01-01", "2023-12-31", "40-F", "CY2023"),
            Fact(b, "2024-01-01", "2024-12-31", "40-F", "CY2024"), Fact(c, "2025-01-01", "2025-12-31", "40-F", "CY2025"),
            Fact(c / 5, "2025-07-01", "2025-09-30", "6-K", "CY2025Q3"), Fact(c / 5, "2025-04-01", "2025-06-30", "6-K", "CY2025Q2"));
        var json = "{ \"facts\": { \"ifrs-full\": {" + Cad("Revenue", Years(6_500_000m, 6_600_000m, 7_731_163m)) + ","
                   + Cad("ProfitLoss", Years(-25_000_000m, -22_000_000m, -22_981_079m)) + "} } }";

        var result = new XbrlFinancialsExtractor().Extract("X", 1, json, 10);
        Assert.Equal("CAD", result.Currency);
        Assert.Equal(7_731_163m, result.Periods.Single(p => p.PeriodType == PeriodType.Annual && p.FiscalYear == 2025).Revenue);
    }

    [Fact]
    public void A_quarter_with_sales_in_the_year_leaves_the_year_out()
    {
        var json = Facts(("Revenues", Quarter(5_000_000m)), ("NetIncomeLoss", Year(-60_000_000m) + "," + Quarter(-10_000_000m)),
            ("OperatingExpenses", Year(61_000_000m)));

        Assert.Empty(Annual(json));
    }
}
