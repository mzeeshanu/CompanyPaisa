using System.Text.Json;
using CompanyPaisa.Importer.Sec;
using CompanyPaisa.Importer.Uk;

namespace CompanyPaisa.Core.Tests;

/// <summary>CP-49: Reading ESEF revenue tagged under a company's own extension concept (Fluxys Belgium).</summary>
public class EsefExtensionRevenueTests
{
    private static string ReportJson(params (string Concept, int Year, decimal Value)[] lines)
    {
        var facts = lines.Select((line, i) => (Key: $"f{i}", Fact: new
        {
            value = line.Value,
            dimensions = new
            {
                concept = line.Concept,
                period = $"{line.Year}-01-01T00:00:00/{line.Year + 1}-01-01T00:00:00",
                unit = "iso4217:EUR"
            }
        })).ToDictionary(x => x.Key, x => x.Fact);
        return JsonSerializer.Serialize(new { facts });
    }

    private sealed class StubSecClient(Dictionary<string, string> files) : ISecClient
    {
        public int NetworkRequests => 0;
        public Task<string?> GetStringAsync(string url, CachePolicy policy, CancellationToken ct) =>
            Task.FromResult(files.TryGetValue(url, out var body) ? body : null);
        public Task<byte[]?> GetBytesAsync(string url, CachePolicy policy, CancellationToken ct) =>
            Task.FromResult<byte[]?>(null);
    }

    [Fact]
    public async Task Fluxys_extension_revenue_chains_from_2023_through_2024_and_2025()
    {
        // 2023 uses standard ifrs-full:RevenueAndOperatingIncome; 2024 switches to flux1:OperatingRevenue
        // with comparative 2023 = 592,788,000; 2025 renames the prefix to flux:OperatingRevenue.
        var files = new Dictionary<string, string>
        {
            ["https://filings.xbrl.org/fluxys-2023.json"] = ReportJson(
                ("ifrs-full:RevenueAndOperatingIncome", 2023, 592_788_000m),
                ("ifrs-full:ProfitLoss", 2023, 81_000_000m),
                ("ifrs-full:RevenueAndOperatingIncome", 2022, 571_000_000m),
                ("ifrs-full:ProfitLoss", 2022, 74_000_000m)),
            ["https://filings.xbrl.org/fluxys-2024.json"] = ReportJson(
                ("flux1:OperatingRevenue", 2024, 628_400_000m),
                ("ifrs-full:ProfitLoss", 2024, 88_500_000m),
                ("flux1:OperatingRevenue", 2023, 592_788_000m),
                ("ifrs-full:ProfitLoss", 2023, 81_000_000m)),
            ["https://filings.xbrl.org/fluxys-2025.json"] = ReportJson(
                ("flux:OperatingRevenue", 2025, 654_100_000m),
                ("ifrs-full:ProfitLoss", 2025, 92_000_000m),
                ("flux:OperatingRevenue", 2024, 628_400_000m),
                ("ifrs-full:ProfitLoss", 2024, 88_500_000m)),
        };

        var entity = new UkEntity(
            "549300FLUXYS00000001",
            "Fluxys Belgium",
            [
                new UkFiling(new DateOnly(2025, 12, 31), "https://filings.xbrl.org/fluxys-2025.json", "", 0),
                new UkFiling(new DateOnly(2024, 12, 31), "https://filings.xbrl.org/fluxys-2024.json", "", 0),
                new UkFiling(new DateOnly(2023, 12, 31), "https://filings.xbrl.org/fluxys-2023.json", "", 0),
            ]);

        var warnings = new List<string>();
        var years = await EsefFinancials.CollectYearsAsync(new StubSecClient(files), entity, "FLUX", warnings, CancellationToken.None);

        Assert.Equal([2022, 2023, 2024, 2025], years.Keys.Order().ToArray());
        Assert.Equal(571_000_000m, years[2022].Year.Revenue);
        Assert.Equal(592_788_000m, years[2023].Year.Revenue);
        Assert.Equal(628_400_000m, years[2024].Year.Revenue);
        Assert.Equal(654_100_000m, years[2025].Year.Revenue);
        Assert.All(years.Values, v => Assert.Equal("ifrs-full:RevenueAndOperatingIncome", v.Year.RevenueConcept));
    }

    [Fact]
    public void Extension_revenue_whose_comparative_does_not_match_is_ignored()
    {
        var json = ReportJson(
            ("flux1:OperatingRevenue", 2024, 628_400_000m),
            ("ifrs-full:ProfitLoss", 2024, 88_500_000m),
            ("flux1:OperatingRevenue", 2023, 410_000_000m),
            ("ifrs-full:ProfitLoss", 2023, 81_000_000m));

        var known = new Dictionary<(int, string), (decimal, string)>
        {
            [(2023, "EUR")] = (592_788_000m, "ifrs-full:RevenueAndOperatingIncome")
        };

        var extracted = EsefFinancials.ExtractWithExtensionRevenue(json, new DateOnly(2024, 12, 31), known);
        Assert.Empty(extracted);
    }

    [Fact]
    public void Non_revenue_extension_concepts_like_deferred_revenue_or_costs_are_rejected()
    {
        Assert.True(EsefFinancials.IsExtensionRevenueConcept("flux1:OperatingRevenue"));
        Assert.True(EsefFinancials.IsExtensionRevenueConcept("flux:OperatingRevenue"));
        Assert.True(EsefFinancials.IsExtensionRevenueConcept("co:TotalTurnover"));
        Assert.False(EsefFinancials.IsExtensionRevenueConcept("ifrs-full:Revenue"));
        Assert.False(EsefFinancials.IsExtensionRevenueConcept("co:DeferredRevenue"));
        Assert.False(EsefFinancials.IsExtensionRevenueConcept("co:CostOfSales"));
    }
}
