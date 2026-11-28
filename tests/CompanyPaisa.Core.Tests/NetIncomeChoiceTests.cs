using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Importer.Financials;

namespace CompanyPaisa.Core.Tests;

/// <summary>Which net income a year gets, and which year a figure belongs to (review of 2026-11-28).</summary>
public class NetIncomeChoiceTests
{
    private static string Fact(decimal value, string start = "2025-01-01", string end = "2025-12-31", string form = "10-K", string accession = "A-26-1",
        string filed = "2026-02-20", string? frame = "CY2025")
    {
        var framed = frame is null ? "" : $", \"frame\": \"{frame}\"";
        return $$"""{ "start": "{{start}}", "end": "{{end}}", "val": {{value}}, "accn": "{{accession}}", "form": "{{form}}", "filed": "{{filed}}"{{framed}} }""";
    }

    private static string Facts(params (string Taxonomy, string Concept, string Facts)[] concepts) =>
        "{ \"facts\": {" + string.Join(",", concepts.GroupBy(c => c.Taxonomy).Select(t => "\"" + t.Key + "\": {"
            + string.Join(",", t.Select(c => "\"" + c.Concept + "\": { \"units\": { \"USD\": [" + c.Facts + "] } }")) + "}")) + "} }";

    private static IReadOnlyList<FinancialPeriod> Annual(string json) =>
        new XbrlFinancialsExtractor().Extract("X", 1, json, 10).Periods.Where(p => p.PeriodType == PeriodType.Annual).ToList();

    [Fact]
    public void Without_the_shareholders_tag_the_minoritys_share_comes_off_the_groups_profit()
    {
        // Invesco 2025: group −$174.8M, minority holders $106.9M → −$281.7M for Invesco's shareholders.
        var json = Facts(("us-gaap", "Revenues", Fact(6_000_000_000m)), ("us-gaap", "ProfitLoss", Fact(-174_800_000m)),
            ("us-gaap", "NetIncomeLossAttributableToNoncontrollingInterest", Fact(106_900_000m)),
            ("us-gaap", "NetIncomeLossAvailableToCommonStockholdersBasic", Fact(-726_300_000m)));

        Assert.Equal(-281_700_000m, Assert.Single(Annual(json)).NetIncome);
    }

    [Fact]
    public void The_minoritys_share_of_continuing_operations_counts_too_and_without_one_the_group_profit_stands()
    {
        // REX American 2025: group $95.07M less $12.12M → $82.95M. PNC's "available to common" is continuing operations only.
        var rex = Facts(("us-gaap", "Revenues", Fact(640_000_000m)), ("us-gaap", "ProfitLoss", Fact(95_074_000m)),
            ("us-gaap", "IncomeLossFromContinuingOperationsAttributableToNoncontrollingEntity", Fact(12_123_000m)));
        var pnc = Facts(("us-gaap", "Revenues", Fact(16_901_000_000m)), ("us-gaap", "ProfitLoss", Fact(7_558_000_000m)),
            ("us-gaap", "NetIncomeLossAvailableToCommonStockholdersBasic", Fact(2_716_000_000m)));

        Assert.Equal(82_951_000m, Assert.Single(Annual(rex)).NetIncome);
        Assert.Equal(7_558_000_000m, Assert.Single(Annual(pnc)).NetIncome);
    }

    [Fact]
    public void A_filing_that_is_only_a_pay_table_is_no_source_of_net_income()
    {
        // Newmark's 10-K/A of April 2026 (Part III): consolidated $85.5M over the 10-K's $61.2M.
        var json = Facts(("us-gaap", "Revenues", Fact(2_900_000_000m)),
            ("us-gaap", "NetIncomeLoss", Fact(61_234_000m) + "," + Fact(85_490_000m, form: "10-K/A", accession: "B-26-2", filed: "2026-04-30", frame: null)),
            ("ecd", "PeoActuallyPaidCompAmt", Fact(10_000_000m, form: "10-K/A", accession: "B-26-2", filed: "2026-04-30", frame: null)));

        Assert.Equal(61_234_000m, Assert.Single(Annual(json)).NetIncome);
    }

    [Fact]
    public void After_a_change_of_year_end_the_year_ending_where_its_years_now_end_wins()
    {
        // Magnera: Glatfelter's calendar 2023 (framed CY2023 by the SEC) and Magnera's year to September 2023 in its 2025 10-K.
        var magnera = Facts(
            ("us-gaap", "Revenues", Fact(1_386_000_000m, "2023-01-01", "2023-12-31", accession: "A-24-1", filed: "2024-02-28", frame: "CY2023")
                                    + "," + Fact(2_100_000_000m, "2022-10-03", "2023-09-30", accession: "A-25-9", filed: "2025-11-25", frame: null)
                                    + "," + Fact(2_200_000_000m, "2023-10-01", "2024-09-28", accession: "A-25-9", filed: "2025-11-25", frame: "CY2024")),
            ("us-gaap", "NetIncomeLoss", Fact(-79_053_000m, "2023-01-01", "2023-12-31", accession: "A-24-1", filed: "2024-02-28", frame: "CY2023")
                                         + "," + Fact(38_000_000m, "2022-10-03", "2023-09-30", accession: "A-25-9", filed: "2025-11-25", frame: null)
                                         + "," + Fact(-154_000_000m, "2023-10-01", "2024-09-28", accession: "A-25-9", filed: "2025-11-25", frame: "CY2024")));
        // Myriad moved from June to December years: calendar 2020 continues its history, though a later 10-K repeats June 2020.
        var myriad = Facts(
            ("us-gaap", "Revenues", Fact(638_600_000m, "2019-07-01", "2020-06-30", accession: "A-23-1", filed: "2023-03-01", frame: null)
                                    + "," + Fact(557_100_000m, "2020-01-01", "2020-12-31", accession: "A-22-1", filed: "2022-02-25", frame: "CY2020")
                                    + "," + Fact(690_600_000m, "2021-01-01", "2021-12-31", accession: "A-23-1", filed: "2023-03-01", frame: "CY2021")),
            ("us-gaap", "NetIncomeLoss", Fact(-1m, "2019-07-01", "2020-06-30", accession: "A-23-1", filed: "2023-03-01", frame: null)
                                         + "," + Fact(-2m, "2020-01-01", "2020-12-31", accession: "A-22-1", filed: "2022-02-25", frame: "CY2020")
                                         + "," + Fact(-3m, "2021-01-01", "2021-12-31", accession: "A-23-1", filed: "2023-03-01", frame: "CY2021")));

        var y2023 = Annual(magnera).Single(p => p.FiscalYear == 2023);
        Assert.Equal((38_000_000m, 2_100_000_000m), (y2023.NetIncome, y2023.Revenue));
        Assert.Equal(557_100_000m, Annual(myriad).Single(p => p.FiscalYear == 2020).Revenue);
    }

    [Fact]
    public void A_quarterly_reports_trailing_twelve_months_is_no_year_end()
    {
        // Amazon's 10-Qs tag the twelve months to September; its years end in December. Calendar 2022's loss stands.
        var json = Facts(
            ("us-gaap", "Revenues", Fact(513_983_000_000m, "2022-01-01", "2022-12-31", frame: "CY2022")
                                    + "," + Fact(502_191_000_000m, "2021-10-01", "2022-09-30", form: "10-Q", accession: "A-26-7", filed: "2026-10-30", frame: null)),
            ("us-gaap", "NetIncomeLoss", Fact(-2_722_000_000m, "2022-01-01", "2022-12-31", frame: "CY2022")
                                         + "," + Fact(11_323_000_000m, "2021-10-01", "2022-09-30", form: "10-Q", accession: "A-26-7", filed: "2026-10-30", frame: null)));

        Assert.Equal(-2_722_000_000m, Assert.Single(Annual(json)).NetIncome);
    }

    [Fact]
    public void A_minority_share_as_big_as_the_whole_is_not_taken_off()
    {
        // Fluence 2021, before its listing: the whole $162M loss was the minority's.
        var json = Facts(("us-gaap", "Revenues", Fact(681_000_000m)), ("us-gaap", "ProfitLoss", Fact(-162_000_000m)),
            ("us-gaap", "NetIncomeLossAttributableToNoncontrollingInterest", Fact(-162_000_000m)));

        Assert.Equal(-162_000_000m, Assert.Single(Annual(json)).NetIncome);
    }

    [Theory]
    [InlineData("2025-03-01", 2024)]   // Apogee: the Saturday nearest the end of February
    [InlineData("2026-02-28", 2025)]
    [InlineData("2026-01-31", 2025)]   // retail
    [InlineData("2025-03-31", 2025)]
    [InlineData("2025-12-31", 2025)]
    public void A_year_ending_in_the_first_days_of_March_belongs_with_February(string end, int year) =>
        Assert.Equal(year, FinancialPeriod.FiscalYearOf(DateOnly.Parse(end, System.Globalization.CultureInfo.InvariantCulture)));
}
