using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Data;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Importer.Sec;

namespace CompanyPaisa.Core.Tests;

/// <summary>CP-80 &amp; CP-81: EDGAR daily master index parsing and atomic company-scoped SQLite updates.</summary>
public class DailySecFeedTests
{
    [Fact]
    public void DailyIndexUrl_builds_expected_quarter_and_date_path()
    {
        Assert.Equal(
            "https://www.sec.gov/Archives/edgar/daily-index/2026/QTR1/master.20260315.idx",
            DailyIndexParser.DailyIndexUrl(new DateOnly(2026, 3, 15)));
        Assert.Equal(
            "https://www.sec.gov/Archives/edgar/daily-index/2026/QTR4/master.20261220.idx",
            DailyIndexParser.DailyIndexUrl(new DateOnly(2026, 12, 20)));
    }

    [Fact]
    public void ListedDays_reads_the_days_that_have_a_master_index()
    {
        Assert.Equal("https://www.sec.gov/Archives/edgar/daily-index/2026/QTR4/index.json", DailyIndexParser.ListingUrl(new DateOnly(2026, 12, 24)));
        var days = DailyIndexParser.ListedDays("""
            {"directory":{"name":"daily-index/2026/QTR4/","item":[{"name":"company.20261222.idx","type":"file"},
            {"name":"master.20261222.idx","type":"file"},{"name":"master.20261223.idx","type":"file"},{"name":"sitemap.20261223.xml"}],"parent-dir":"../"}}
            """);
        Assert.Equal([new DateOnly(2026, 12, 22), new DateOnly(2026, 12, 23)], days.Order());
    }

    [Fact]
    public void Parse_reads_pipe_delimited_master_idx_and_filters_to_watched_forms()
    {
        const string sample = """
            Description:           Master Index of EDGAR Dissemination Feed
            Last Data Received:    December 18, 2026
            Comments:              webmaster@sec.gov

            CIK|Company Name|Form Type|Date Filed|File Name
            --------------------------------------------------------------------------------
            320193|Apple Inc.|10-Q|20261218|edgar/data/320193/0000320193-26-000100.txt
            789019|MICROSOFT CORP|DEF 14A|20261218|edgar/data/789019/0000789019-26-000050.txt
            1018724|AMAZON COM INC|4|20261218|edgar/data/1018724/0001018724-26-000200.txt
            1318605|Tesla, Inc.|8-K|2026-12-18|edgar/data/1318605/0001318605-26-000300.txt
            1652044|Alphabet Inc.|10-K/A|20261218|edgar/data/1652044/0001652044-26-000010.txt
            """;

        var watched = DailyIndexParser.Parse(sample);
        Assert.Equal(3, watched.Count);
        Assert.Equal(320193, watched[0].Cik);
        Assert.Equal("10-Q", watched[0].Form);
        Assert.Equal(new DateOnly(2026, 12, 18), watched[0].DateFiled);
        Assert.Equal(789019, watched[1].Cik);
        Assert.Equal("DEF 14A", watched[1].Form);
        Assert.Equal(1652044, watched[2].Cik);
        Assert.Equal("10-K/A", watched[2].Form);

        var all = DailyIndexParser.Parse(sample, watchedOnly: false);
        Assert.Equal(5, all.Count);
    }

    [Fact]
    public void UpdateMarketCompanies_updates_only_target_company_and_preserves_others_and_enrichment()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"cp-daily-{Guid.NewGuid():N}.db");
        try
        {
            var aapl = new Company
            {
                CompanyId = "AAPL", Ticker = "AAPL", Name = "Apple Inc.", Exchange = "NASDAQ",
                Sector = "Technology", Currency = "USD", Website = "https://apple.com",
                CareersUrl = "https://jobs.apple.com", AsOfDate = new DateOnly(2025, 9, 27)
            };
            var msft = new Company
            {
                CompanyId = "MSFT", Ticker = "MSFT", Name = "Microsoft Corp", Exchange = "NASDAQ",
                Sector = "Technology", Currency = "USD", Website = "https://microsoft.com",
                AsOfDate = new DateOnly(2025, 6, 30)
            };
            var locations = new[]
            {
                new CompanyLocation { LocationId = "AAPL-HQ", CompanyId = "AAPL", Type = LocationType.Headquarters, Label = "HQ", Street = "1 Apple Park", City = "Cupertino", State = "CA", PostalCode = "95014", Point = new GeoPoint(37.33, -122.01) },
                new CompanyLocation { LocationId = "MSFT-HQ", CompanyId = "MSFT", Type = LocationType.Headquarters, Label = "HQ", Street = "1 Microsoft Way", City = "Redmond", State = "WA", PostalCode = "98052", Point = new GeoPoint(47.64, -122.13) },
            };
            var financials = new[]
            {
                new FinancialPeriod { CompanyId = "AAPL", PeriodType = PeriodType.Annual, FiscalYear = 2025, Revenue = 391_000_000_000m, NetIncome = 93_000_000_000m, SourceFiling = "https://www.sec.gov/Archives/edgar/data/320193/000032019325000079/" },
                new FinancialPeriod { CompanyId = "MSFT", PeriodType = PeriodType.Annual, FiscalYear = 2025, Revenue = 245_000_000_000m, NetIncome = 88_000_000_000m, SourceFiling = "https://www.sec.gov/Archives/edgar/data/789019/000078901925000040/" },
            };
            var initial = new CompanyData([aapl, msft], locations, financials, [], [],
                new DataSetMetadata("sec-2025.10.01", new DateOnly(2025, 10, 1), false, DateTimeOffset.UtcNow));
            SqliteDataStore.ReplaceMarket(dbPath, "sec", initial, new Dictionary<string, string>
            {
                ["data_version"] = "sec-2025.10.01", ["as_of_date"] = "2025-10-01", ["is_sample"] = "false", ["source"] = "SEC", ["region"] = "US"
            });

            var ciks = SqliteDataStore.ReadMarketCiks(dbPath, "sec");
            Assert.Equal("AAPL", ciks[320193]);
            Assert.Equal("MSFT", ciks[789019]);

            // Incrementally update ONLY AAPL with FY2026 numbers; MSFT and AAPL's CareersUrl/Locations must remain intact.
            var updatedAapl = aapl with { AsOfDate = new DateOnly(2026, 9, 26) };
            var newAaplFin = new[]
            {
                financials[0],
                new FinancialPeriod { CompanyId = "AAPL", PeriodType = PeriodType.Annual, FiscalYear = 2026, Revenue = 478_800_000_000m, NetIncome = 132_200_000_000m, SourceFiling = "https://www.sec.gov/Archives/edgar/data/320193/000032019326000090/" },
            };
            SqliteDataStore.UpdateMarketCompanies(dbPath, "sec", [updatedAapl], newAaplFin, [], [], [], [],
                new Dictionary<string, string> { ["data_version"] = "sec-2026.12.20", ["as_of_date"] = "2026-12-20" });

            var after = SqliteDataStore.Read(dbPath, DateTimeOffset.UtcNow);
            Assert.Equal(2, after.Companies.Count);
            var aaplAfter = after.Companies.Single(c => c.CompanyId == "AAPL");
            Assert.Equal(new DateOnly(2026, 9, 26), aaplAfter.AsOfDate);
            Assert.Equal("https://jobs.apple.com", aaplAfter.CareersUrl);
            Assert.Equal(2, after.Financials.Count(f => f.CompanyId == "AAPL"));
            Assert.Equal(478_800_000_000m, after.Financials.Single(f => f.CompanyId == "AAPL" && f.FiscalYear == 2026).Revenue);
            // MSFT completely untouched
            Assert.Single(after.Financials, f => f.CompanyId == "MSFT");
            Assert.Equal(2, after.Locations.Count);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }
}
