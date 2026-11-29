using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Importer.Financials;

namespace CompanyPaisa.Core.Tests;

/// <summary>Years whose revenue the SEC's company facts lack (review of 2026-11-29, "out of date").</summary>
public class UntaggedRevenueYearTests
{
    private static string Fact(decimal value, int year, string form = "10-K") =>
        $$"""{ "start": "{{year}}-01-01", "end": "{{year}}-12-31", "val": {{value}}, "accn": "A-{{year}}", "form": "{{form}}", "filed": "{{year + 1}}-03-01", "frame": "CY{{year}}" }""";

    private static string Facts(params (string Concept, string Facts)[] concepts) =>
        "{ \"facts\": { \"us-gaap\": {" + string.Join(",", concepts.Select(c => "\"" + c.Concept + "\": { \"units\": { \"USD\": [" + c.Facts + "] } }")) + "} } }";

    private static Dictionary<int, decimal> Revenue(string json, StatementReading? statement = null) =>
        new XbrlFinancialsExtractor().Extract("X", 1, json, 10, statement).Periods.Where(p => p.PeriodType == PeriodType.Annual)
            .ToDictionary(p => p.FiscalYear, p => p.Revenue);

    private static StatementYear Column(int year, decimal? revenue, decimal netIncome, string? label = "Revenues") =>
        new(new DateOnly(year, 12, 31), revenue, netIncome, label, label is null ? null : "Revenues", null);

    // Geron: revenue tagged for 2023, then only in the annual report; net income in the company facts every year.
    private static readonly string Geron = Facts(("Revenues", Fact(237_000m, 2023)),
        ("NetIncomeLoss", string.Join(",", Fact(-184_127_000m, 2023), Fact(-174_572_000m, 2024), Fact(-83_500_000m, 2025))));

    [Fact]
    public void Years_the_company_facts_have_no_revenue_for_are_read_from_the_annual_report()
    {
        var statement = new StatementReading("0000886744-26-000008", "2026-03-02",
            [Column(2025, 183_881_000m, -83_500_000m, null), Column(2024, 76_994_000m, -174_572_000m, null), Column(2023, 237_000m, -184_127_000m)]);

        var revenue = Revenue(Geron, statement);

        Assert.Equal(76_994_000m, revenue[2024]);
        Assert.Equal(183_881_000m, revenue[2025]);
    }

    [Fact]
    public void A_column_whose_net_income_disagrees_or_is_unanchored_is_not_used()
    {
        // A different net income: not the same period, currency or units.
        var other = new StatementReading("A", "2026-03-02", [Column(2025, 183_881_000m, -80_000_000m), Column(2023, 237_000m, -184_127_000m)]);
        // Unlabelled lines with no labelled column matching a year we have.
        var unanchored = new StatementReading("A", "2026-03-02", [Column(2025, 183_881_000m, -83_500_000m, null), Column(2024, 76_994_000m, -174_572_000m, null)]);

        Assert.False(Revenue(Geron, other).ContainsKey(2025));
        Assert.False(Revenue(Geron, unanchored).ContainsKey(2024));
    }

    [Fact]
    public void A_year_whose_four_quarters_are_tagged_with_no_revenue_is_a_year_without_sales()
    {
        // Zion Oil & Gas: "Revenues" of 0 every quarter of 2025, a net loss, and no operating-expenses total.
        static string Q(int q, decimal v) =>
            $$"""{ "start": "2025-{{(q - 1) * 3 + 1:00}}-01", "end": "2025-{{q * 3:00}}-{{(q is 1 or 4 ? 31 : 30)}}", "val": {{v}}, "accn": "Q{{q}}", "form": "10-Q", "filed": "2026-01-01", "frame": "CY2025Q{{q}}" }""";
        var json = Facts(("Revenues", string.Join(",", Enumerable.Range(1, 4).Select(q => Q(q, 0)))),
            ("NetIncomeLoss", Fact(-7_627_000m, 2025)), ("OperatingIncomeLoss", Fact(-7_731_000m, 2025)));
        var oneTagged = Facts(("Revenues", Q(1, 0)), ("NetIncomeLoss", Fact(-7_627_000m, 2025)));

        Assert.Equal(0m, Revenue(json)[2025]);
        Assert.Empty(Revenue(oneTagged));
    }

    [Fact]
    public void A_lender_that_tags_only_its_loans_line_keeps_its_interest_income()
    {
        // Blackstone Mortgage Trust: interest and dividend income equals its loans line until 2023, then only the loans line.
        var json = Facts(("InterestAndDividendIncomeOperating", Fact(2_037_621_000m, 2023)),
            ("InterestAndFeeIncomeLoansAndLeases", Fact(2_037_621_000m, 2023) + "," + Fact(1_769_043_000m, 2024)),
            ("NoninterestIncome", Fact(675_281_000m, 2023) + "," + Fact(498_527_000m, 2024)),
            ("NetIncomeLoss", Fact(246_555_000m, 2023) + "," + Fact(-204_088_000m, 2024)));

        Assert.True(Revenue(json).ContainsKey(2024));
    }

    [Fact]
    public void A_bank_that_stops_tagging_non_interest_income_has_it_worked_out_from_its_income_statement()
    {
        // United Bancorp: "NoninterestIncome" last tagged for 2019; pre-tax income − net interest income after provisions +
        // non-interest expenses gives the same $3.9M that year, and $4.5M for 2024.
        var json = Facts(
            ("InterestAndDividendIncomeOperating", Fact(25_000_000m, 2019) + "," + Fact(39_521_000m, 2024)),
            ("InterestIncomeExpenseNet", Fact(20_500_000m, 2019) + "," + Fact(24_800_000m, 2024)),
            ("NoninterestIncome", Fact(3_888_000m, 2019)),
            ("IncomeLossFromContinuingOperationsBeforeIncomeTaxesExtraordinaryItemsNoncontrollingInterest", Fact(7_409_000m, 2019) + "," + Fact(7_295_000m, 2024)),
            ("InterestIncomeExpenseAfterProvisionForLoanLoss", Fact(20_003_000m, 2019) + "," + Fact(24_501_000m, 2024)),
            ("NoninterestExpense", Fact(16_482_000m, 2019) + "," + Fact(21_666_000m, 2024)),
            ("NetIncomeLoss", Fact(6_400_000m, 2019) + "," + Fact(7_402_000m, 2024)));

        var revenue = Revenue(json);

        Assert.Equal(20_500_000m + 3_888_000m, revenue[2019]);
        Assert.Equal(24_800_000m + 4_460_000m, revenue[2024]);
    }
}
