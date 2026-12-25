using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Core.Services;
using CompanyPaisa.Data;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Importer.Sec;

namespace CompanyPaisa.Core.Tests;

/// <summary>CP-147: what the nightly SEC update decides on its own before it publishes.</summary>
public class DailyUpdateTests
{
    private static readonly DateOnly Today = new(2026, 12, 24);

    [Theory]
    [InlineData("2026-12-23", 3)]    // published last night: the usual window
    [InlineData("2026-12-18", 8)]    // the PC was off since Friday
    [InlineData("2026-11-01", 14)]   // too long ago: the monthly refresh covers the rest
    [InlineData(null, 3)]
    [InlineData("not a date", 3)]
    public void Lookback_reaches_the_last_publish(string? publishedOn, int expected) =>
        Assert.Equal(expected, DailyUpdate.Lookback(3, publishedOn, Today));

    [Fact]
    public void A_pay_year_that_vanishes_is_a_loss_unless_it_left_the_range()
    {
        Assert.Equal("executive pay for 2024", DailyUpdate.WhatWouldBeLost([2023, 2024, 2025], [2023, 2025, 2025], 2020, false, [], [], Today));
        Assert.Null(DailyUpdate.WhatWouldBeLost([2015, 2024, 2025], [2024, 2025], 2016, false, [], [], Today));
        Assert.Null(DailyUpdate.WhatWouldBeLost([], [2025], 2016, false, [], [], Today));
    }

    [Fact]
    public void The_oldest_year_goes_when_a_new_proxy_arrives_but_not_when_a_download_failed()
    {
        Assert.Null(DailyUpdate.WhatWouldBeLost([2019, 2020, 2021], [2020, 2021, 2022], 2016, false, [], [], Today));
        Assert.Equal("executive pay for 2019", DailyUpdate.WhatWouldBeLost([2019, 2020, 2021], [2020, 2021, 2022], 2016, true, [], [], Today));
        Assert.Equal("executive pay for 2020, 2021", DailyUpdate.WhatWouldBeLost([2020, 2021], [], 2016, false, [], [], Today));
    }

    [Fact]
    public void Losing_most_pay_rows_is_a_loss() =>
        Assert.Equal("3 of 5 executive pay rows", DailyUpdate.WhatWouldBeLost([2025, 2025, 2025, 2024, 2024], [2025, 2024], 2016, false, [], [], Today));

    [Fact]
    public void Losing_a_recent_appointment_is_a_loss_but_an_old_one_ages_out()
    {
        DateOnly recent = new(2026, 9, 1), old = new(2025, 7, 1);
        Assert.Equal("1 of 1 recent appointments", DailyUpdate.WhatWouldBeLost([], [], 2016, false, [recent, old], [old], Today));
        Assert.Null(DailyUpdate.WhatWouldBeLost([], [], 2016, false, [recent, old], [recent], Today));
    }

    private static CompanyData Data(params (string Company, int Year, decimal Revenue)[] rows) => new(
        rows.Select(r => r.Company).Distinct().Select(id => new Company { CompanyId = id, Ticker = id, Name = id, Exchange = "NYSE", Sector = "Technology", Currency = "USD" }).ToList(),
        [], rows.Select(r => new FinancialPeriod { CompanyId = r.Company, PeriodType = PeriodType.Annual, FiscalYear = r.Year, Revenue = r.Revenue, NetIncome = 1 }).ToList(),
        [], [], new DataSetMetadata("sec-2026.12.24", Today, false, DateTimeOffset.UnixEpoch));

    [Fact]
    public void Only_companies_with_different_figures_count_as_changed()
    {
        var before = Data(("A", 2024, 10), ("A", 2025, 20), ("B", 2025, 30));
        Assert.Empty(DailyUpdate.ChangedCompanies(before, Data(("A", 2025, 20), ("A", 2024, 10), ("B", 2025, 30))));
        Assert.Equal(["B"], DailyUpdate.ChangedCompanies(before, Data(("A", 2024, 10), ("A", 2025, 20), ("B", 2025, 31))));
    }

    [Fact]
    public void Corrections_already_in_the_database_leave_the_file_alone()
    {
        var path = Path.Combine(Path.GetTempPath(), $"cp-corrections-{Guid.NewGuid():N}.db");
        try
        {
            var a = new FinancialCorrection("A", 2025, 21, null, "10-K", "typo in the tag");
            var b = new FinancialCorrection("B", 2025, 31, 2, "10-K", "typo in the tag");
            var company = Data(("A", 2025, 20)).Companies[0];
            var location = new CompanyLocation { LocationId = "A-HQ", CompanyId = "A", Type = LocationType.Headquarters, Label = "HQ", Street = "1 Main St", City = "Provo", State = "UT", PostalCode = "84601", Point = new GeoPoint(40.2, -111.6) };
            SqliteDataStore.ReplaceMarket(path, "sec", Data(("A", 2025, 20)) with { Companies = [company], Locations = [location] },
                new Dictionary<string, string> { ["data_version"] = "sec-2026.12.24", ["as_of_date"] = "2026-12-24", ["is_sample"] = "false" });
            SqliteDataStore.ReplaceCorrections(path, [a, b]);
            var written = File.ReadAllBytes(path);

            SqliteDataStore.ReplaceCorrections(path, [b, a]);
            Assert.Equal(written, File.ReadAllBytes(path));

            SqliteDataStore.ReplaceCorrections(path, [a with { Revenue = 22 }]);
            Assert.Equal(22, Assert.Single(SqliteDataStore.ReadCorrections(path)).Revenue);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void A_shared_cache_moves_only_the_download_cache()
    {
        var shared = Path.Combine(Path.GetTempPath(), "shared-cache");
        var paths = new RepoPaths(shared);
        Assert.Equal(Path.Combine(shared, "sec"), paths.Resolve("data/cache/sec"));
        Assert.Equal(Path.Combine(paths.Root, "data", "companypaisa.db"), paths.Resolve("data/companypaisa.db"));
        Assert.Equal(Path.Combine(paths.Root, "data", "cache", "sec"), new RepoPaths(null).Resolve("data/cache/sec"));
    }

    [Fact]
    public void The_checks_know_the_websites_exchange_rates_without_the_source_code() =>
        Assert.True(CompanyPaisa.Importer.Validation.ValidationRun.ReadRates()["GBP"] > 0);

    [Fact]
    public void Without_the_repository_everything_is_in_the_data_folder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "worker-data");
        Assert.Equal(Path.Combine(folder, "data", "companypaisa.db"), new RepoPaths(null, folder).Resolve("data/companypaisa.db"));
        Assert.Equal(Path.Combine(folder, "data", "cache", "sec"), new RepoPaths(null, folder).Resolve("data/cache/sec"));
    }
}
