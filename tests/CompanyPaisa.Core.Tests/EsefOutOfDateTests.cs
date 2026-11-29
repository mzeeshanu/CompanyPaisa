using System.Text.Json;
using CompanyPaisa.Importer.Uk;

namespace CompanyPaisa.Core.Tests;

/// <summary>Reports whose figures the import used to miss (review of 2026-11-29, "out of date").</summary>
public class EsefOutOfDateTests
{
    private static List<EsefYear> Extract(DateOnly reportEnd, params (string Concept, string Period, decimal Value)[] lines)
    {
        var facts = lines.Select((line, i) => (Key: $"f{i}", Fact: new
        {
            value = line.Value,
            dimensions = new { concept = $"ifrs-full:{line.Concept}", period = line.Period, unit = "iso4217:EUR" }
        })).ToDictionary(x => x.Key, x => x.Fact);
        return EsefFinancials.Extract(JsonSerializer.Serialize(new { facts }), reportEnd);
    }

    [Fact]
    public void A_report_that_dates_every_figure_on_its_last_day_still_gives_its_years()
    {
        // Recordati's 2024 report: revenue and profit "from 31 December 2024 to 1 January 2025", nothing year-long.
        var years = Extract(new DateOnly(2024, 12, 31),
            ("Revenue", "2024-12-31T00:00:00/2025-01-01T00:00:00", 2_341_559_000m), ("ProfitLoss", "2024-12-31T00:00:00/2025-01-01T00:00:00", 416_508_000m),
            ("Revenue", "2023-12-31T00:00:00/2024-01-01T00:00:00", 2_082_331_000m), ("ProfitLoss", "2023-12-31T00:00:00/2024-01-01T00:00:00", 389_214_000m));

        Assert.Equal([(2024, 2_341_559_000m), (2023, 2_082_331_000m)], years.Select(y => (y.FiscalYear, y.Revenue)).OrderByDescending(y => y.FiscalYear));
    }

    [Fact]
    public void Profit_from_continuing_operations_counts_when_no_profit_is_tagged()
    {
        // Truecaller since 2024.
        var year = Assert.Single(Extract(new DateOnly(2025, 12, 31),
            ("RevenueFromContractsWithCustomers", "2025-01-01T00:00:00/2026-01-01T00:00:00", 1_912_195_000m),
            ("ProfitLossFromContinuingOperations", "2025-01-01T00:00:00/2026-01-01T00:00:00", 600_000_000m)));
        Assert.Equal(600_000_000m, year.NetIncome);
    }
}
