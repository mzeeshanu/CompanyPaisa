using CompanyPaisa.Contracts;
using CompanyPaisa.Importer.Financials;

namespace CompanyPaisa.Core.Tests;

public class XbrlFinancialsExtractorTests
{
    private static string Fact(string frame, string start, string end, decimal val) =>
        $$"""{ "start": "{{start}}", "end": "{{end}}", "val": {{val}}, "frame": "{{frame}}", "accn": "0001-24-000001" }""";

    /// <summary>Shaped like a Canadian 40-F filer's company facts: IFRS concepts, amounts in Canadian dollars, no quarters.</summary>
    [Fact]
    public void Reads_ifrs_figures_in_canadian_dollars()
    {
        var json = $$"""
            { "facts": {
                "dei": { "EntityCommonStockSharesOutstanding": { "units": { "shares": [] } } },
                "ifrs-full": {
                  "Revenue": { "units": { "CAD": [ {{Fact("CY2023", "2022-11-01", "2023-10-31", 56_129_000_000m)}}, {{Fact("CY2024", "2023-11-01", "2024-10-31", 57_344_000_000m)}} ] } },
                  "ProfitLoss": { "units": { "CAD": [ {{Fact("CY2023", "2022-11-01", "2023-10-31", 14_866_000_000m)}}, {{Fact("CY2024", "2023-11-01", "2024-10-31", 16_240_000_000m)}} ] } }
                } } }
            """;

        var result = new XbrlFinancialsExtractor().Extract("RY", 1000275, json, years: 10);

        Assert.Equal("CAD", result.Currency);
        Assert.Equal("Revenue", result.RevenueConcept);
        var annual = result.Periods.Where(p => p.PeriodType == PeriodType.Annual).OrderBy(p => p.FiscalYear).ToList();
        Assert.Equal([2023, 2024], annual.Select(p => p.FiscalYear));
        Assert.Equal(57_344_000_000m, annual[^1].Revenue);
        Assert.Equal(16_240_000_000m, annual[^1].NetIncome);
    }

    /// <summary>Canada Goose 2025 (CP-127): the group's profit C$103.6m, the shareholders' share C$94.8m. Net income is the
    /// shareholders' share (decided 2026-11-28); a year that tags only the group's profit keeps it.</summary>
    [Fact]
    public void An_ifrs_filers_net_income_is_the_owners_share()
    {
        var json = $$"""
            { "facts": {
                "ifrs-full": {
                  "Revenue": { "units": { "CAD": [ {{Fact("CY2024", "2024-03-31", "2025-03-30", 1_348_400_000m)}}, {{Fact("CY2023", "2023-04-03", "2024-03-31", 1_333_800_000m)}} ] } },
                  "ProfitLoss": { "units": { "CAD": [ {{Fact("CY2024", "2024-03-31", "2025-03-30", 103_600_000m)}}, {{Fact("CY2023", "2023-04-03", "2024-03-31", 58_400_000m)}} ] } },
                  "ProfitLossAttributableToOwnersOfParent": { "units": { "CAD": [ {{Fact("CY2024", "2024-03-31", "2025-03-30", 94_800_000m)}} ] } }
                } } }
            """;

        var annual = new XbrlFinancialsExtractor().Extract("GOOS", 1690511, json, years: 10).Periods
            .Where(p => p.PeriodType == PeriodType.Annual).OrderBy(p => p.FiscalYear).ToList();

        Assert.Equal([58_400_000m, 94_800_000m], annual.Select(p => p.NetIncome));
    }

    [Fact]
    public void Prefers_us_dollars_when_a_company_reports_in_them()
    {
        var json = $$"""
            { "facts": { "us-gaap": {
                "Revenues": { "units": { "USD": [ {{Fact("CY2024", "2024-01-01", "2024-12-31", 8_880_000_000m)}} ], "CAD": [ {{Fact("CY2024", "2024-01-01", "2024-12-31", 12_000_000_000m)}} ] } },
                "NetIncomeLoss": { "units": { "USD": [ {{Fact("CY2024", "2024-01-01", "2024-12-31", 2_020_000_000m)}} ] } }
            } } }
            """;

        var result = new XbrlFinancialsExtractor().Extract("SHOP", 1594805, json, years: 10);

        Assert.Equal("USD", result.Currency);
        Assert.Equal(8_880_000_000m, Assert.Single(result.Periods).Revenue);
    }

    /// <summary>
    /// Con Edison 2023: the SEC's CY2023 frame points at the proxy statement's pay-versus-performance net income, tagged
    /// $2,519,000 (thousands without the scale); the 10-K states the same year as $2,519,000,000.
    /// </summary>
    [Fact]
    public void Takes_figures_from_reports_not_from_proxy_statements()
    {
        var json = """
            { "facts": { "us-gaap": {
                "Revenues": { "units": { "USD": [ { "start": "2023-01-01", "end": "2023-12-31", "val": 14663000000, "frame": "CY2023", "accn": "0001047862-24-000010", "form": "10-K", "filed": "2024-02-15" } ] } },
                "NetIncomeLoss": { "units": { "USD": [
                  { "start": "2023-01-01", "end": "2023-12-31", "val": 2519000000, "accn": "0001047862-24-000010", "form": "10-K", "filed": "2024-02-15" },
                  { "start": "2023-01-01", "end": "2023-12-31", "val": 2519000, "frame": "CY2023", "accn": "0001047862-26-000078", "form": "DEF 14A", "filed": "2026-04-08" } ] } }
            } } }
            """;

        var result = new XbrlFinancialsExtractor().Extract("ED", 1047862, json, years: 10);

        var year = Assert.Single(result.Periods);
        Assert.Equal(2_519_000_000m, year.NetIncome);
    }

    /// <summary>Acadia Healthcare 2018: "Revenues" held a $1.9bn sub-line while contract revenue had the $3.0bn total.</summary>
    [Fact]
    public void Takes_the_largest_revenue_line_for_each_period()
    {
        var json = $$"""
            { "facts": { "us-gaap": {
                "Revenues": { "units": { "USD": [ {{Fact("CY2018", "2018-01-01", "2018-12-31", 1_900_000_000m)}} ] } },
                "RevenueFromContractWithCustomerExcludingAssessedTax": { "units": { "USD": [ {{Fact("CY2018", "2018-01-01", "2018-12-31", 3_010_000_000m)}} ] } },
                "NetIncomeLoss": { "units": { "USD": [ {{Fact("CY2018", "2018-01-01", "2018-12-31", 150_000_000m)}} ] } }
            } } }
            """;

        var result = new XbrlFinancialsExtractor().Extract("ACHC", 1520697, json, years: 10);

        Assert.Equal(3_010_000_000m, Assert.Single(result.Periods).Revenue);
    }

    /// <summary>Goldman Sachs 2025: its headline "total net revenues" ($58.3bn), not gross interest income + non-interest revenues ($125bn).</summary>
    [Fact]
    public void A_bank_that_tags_net_revenues_is_not_given_gross_interest_income()
    {
        var json = $$"""
            { "facts": { "us-gaap": {
                "RevenuesNetOfInterestExpense": { "units": { "USD": [ {{Fact("CY2025", "2025-01-01", "2025-12-31", 58_283_000_000m)}} ] } },
                "InterestAndDividendIncomeOperating": { "units": { "USD": [
                  {{Fact("CY2025", "2025-01-01", "2025-12-31", 80_373_000_000m)}}, {{Fact("CY2015", "2015-01-01", "2015-12-31", 8_452_000_000m)}} ] } },
                "NoninterestIncome": { "units": { "USD": [
                  {{Fact("CY2025", "2025-01-01", "2025-12-31", 44_724_000_000m)}}, {{Fact("CY2015", "2015-01-01", "2015-12-31", 30_756_000_000m)}} ] } },
                "NetIncomeLoss": { "units": { "USD": [
                  {{Fact("CY2025", "2025-01-01", "2025-12-31", 17_176_000_000m)}}, {{Fact("CY2015", "2015-01-01", "2015-12-31", 6_083_000_000m)}} ] } }
            } } }
            """;

        var result = new XbrlFinancialsExtractor().Extract("GS", 886982, json, years: 20);

        Assert.Equal(58_283_000_000m, result.Periods.Single(p => p.FiscalYear == 2025).Revenue);
        Assert.Equal(39_208_000_000m, result.Periods.Single(p => p.FiscalYear == 2015).Revenue);   // no net figure tagged: the formula stays
    }

    /// <summary>A company that moved from US GAAP to IFRS keeps its old US GAAP facts; the newer standard must win.</summary>
    [Fact]
    public void Uses_the_accounting_standard_with_the_newest_figures()
    {
        var json = $$"""
            { "facts": {
                "us-gaap": {
                  "Revenues": { "units": { "USD": [ {{Fact("CY2013", "2013-01-01", "2013-12-31", 1_640_000_000m)}} ] } },
                  "NetIncomeLoss": { "units": { "USD": [ {{Fact("CY2013", "2013-01-01", "2013-12-31", -600_000_000m)}} ] } } },
                "ifrs-full": {
                  "Revenue": { "units": { "USD": [ {{Fact("CY2025", "2025-01-01", "2025-12-31", 11_200_000_000m)}} ] } },
                  "ProfitLoss": { "units": { "USD": [ {{Fact("CY2025", "2025-01-01", "2025-12-31", 3_100_000_000m)}} ] } } }
            } }
            """;

        var result = new XbrlFinancialsExtractor().Extract("AEM", 2809, json, years: 20);

        Assert.Equal(2025, Assert.Single(result.Periods).FiscalYear);
    }

    [Fact]
    public void Never_derives_a_negative_fourth_quarter()
    {
        // Three quarters measured on a bigger basis than the year: year minus quarters would be negative.
        var json = $$"""
            { "facts": { "us-gaap": {
                "Revenues": { "units": { "USD": [
                  {{Fact("CY2023", "2023-01-01", "2023-12-31", 100m)}}, {{Fact("CY2023Q1", "2023-01-01", "2023-03-31", 50m)}},
                  {{Fact("CY2023Q2", "2023-04-01", "2023-06-30", 50m)}}, {{Fact("CY2023Q3", "2023-07-01", "2023-09-30", 50m)}} ] } },
                "NetIncomeLoss": { "units": { "USD": [
                  {{Fact("CY2023", "2023-01-01", "2023-12-31", 10m)}}, {{Fact("CY2023Q1", "2023-01-01", "2023-03-31", 1m)}},
                  {{Fact("CY2023Q2", "2023-04-01", "2023-06-30", 1m)}}, {{Fact("CY2023Q3", "2023-07-01", "2023-09-30", 1m)}} ] } }
            } } }
            """;

        var result = new XbrlFinancialsExtractor().Extract("X", 1, json, years: 10);

        Assert.DoesNotContain(result.Periods, p => p.Revenue < 0);
        Assert.Equal(3, result.Periods.Count(p => p.PeriodType == PeriodType.Quarterly));
    }
}
