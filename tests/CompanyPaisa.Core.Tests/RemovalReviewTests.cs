using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Importer.Anz;
using CompanyPaisa.Importer.Publishing;

namespace CompanyPaisa.Core.Tests;

/// <summary>CP-206: companies an import no longer has are explained, kept when only the reading failed, and never lost in bulk.</summary>
public class RemovalReviewTests
{
    private static Company Co(string id, string? asOf = null) => new()
    {
        CompanyId = id, Ticker = id, Name = id + " Inc", Exchange = "NYSE", Sector = "Other", Currency = "USD",
        AsOfDate = asOf is null ? null : DateOnly.Parse(asOf, System.Globalization.CultureInfo.InvariantCulture)
    };

    private static FinancialPeriod Filed(string id, string filer) => new()
    {
        CompanyId = id, PeriodType = PeriodType.Annual, FiscalYear = 2025, Revenue = 1, NetIncome = 1,
        SourceFiling = $"https://www.sec.gov/Archives/edgar/data/{filer}/000/"
    };

    private static RemovedCompany Unread(int i) => new($"C{i}", "X", "no annual report found on its website", null, true);
    private static RemovedCompany Gone(int i) => new($"C{i}", "X", "no longer on the list this market is built from", null, false);

    [Fact]
    public void Says_why_each_published_company_goes_even_when_as_many_arrive()
    {
        var removed = RemovalReview.Compare([Co("AAA"), Co("BBB"), Co("CCC"), Co("DDD")], [Filed("CCC", "77")], [Co("AAA"), Co("NEW"), Co("CCCQ")], [Filed("CCCQ", "77")],
            RemovalReview.Reasons(["BBB Bbb Inc: unknown postal code  (Radnor, PA)", "ZZZ Never Published: no revenue data in XBRL filings"]));

        Assert.Equal(["BBB", "CCC", "DDD"], removed.Select(r => r.CompanyId));
        Assert.True(removed[0].Unread);
        Assert.Equal(("CCCQ", false), (removed[1].NowId, removed[1].Unread));
        Assert.Equal("no longer on the list this market is built from", removed[2].Reason);
    }

    [Theory]
    [InlineData("no annual report found on its website", true)]
    [InlineData("no revenue and profit read from its report (layout not recognised)", true)]
    [InlineData("no address found", true)]
    [InlineData("couldn't be read (The operation was canceled.)", true)]
    [InlineData("headquartered outside the UK (Dublin, IE)", false)]
    [InlineData("already shown from its US filings (RMD)", false)]
    [InlineData("OTC, annual revenue $4.6M below $5.0M", false)]
    [InlineData("latest report found is for FY2022 (not recent)", false)]
    public void Tells_a_failed_reading_from_a_fact_about_the_company(string reason, bool unread) =>
        Assert.Equal(unread, RemovalReview.IsUnread(reason));

    [Fact]
    public void Uk_reasons_get_the_ending_their_ids_have() =>
        Assert.Equal("no revenue in its tagged reports", RemovalReview.Reasons(["ABC Abc plc: no revenue in its tagged reports"], ".L")["ABC.L"]);

    [Fact]
    public void Too_many_unread_companies_stop_the_import()
    {
        Assert.Null(RemovalReview.Refusal([.. Enumerable.Range(1, 5).Select(Unread)], 4000, 5, 2));
        Assert.Contains("C6", RemovalReview.Refusal([.. Enumerable.Range(1, 6).Select(Unread)], 4000, 5, 2));
    }

    [Fact]
    public void A_half_read_list_stops_the_import_but_new_tickers_do_not()
    {
        Assert.Null(RemovalReview.Refusal([.. Enumerable.Range(1, 10).Select(Gone)], 80, 5, 2));     // small market
        Assert.Null(RemovalReview.Refusal([.. Enumerable.Range(1, 80).Select(Gone)], 4000, 5, 2));
        Assert.NotNull(RemovalReview.Refusal([.. Enumerable.Range(1, 81).Select(Gone)], 4000, 5, 2));
        Assert.Null(RemovalReview.Refusal([.. Enumerable.Range(1, 200).Select(i => Gone(i) with { NowId = "N" + i })], 4000, 5, 2));
    }

    [Fact]
    public void Logs_removals_as_csv_and_adds_to_the_log()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory().FullName, "removed.csv");
        RemovalReview.Append(path, new DateOnly(2026, 12, 27), "sec", []);
        Assert.False(File.Exists(path));
        RemovalReview.Append(path, new DateOnly(2026, 12, 27), "sec", [new("AES", "Aes, Corp", "gone", null, false)]);
        RemovalReview.Append(path, new DateOnly(2026, 12, 31), "uk", [new("SPI.L", "Spire", "gone", null, false)]);

        Assert.Equal(["date,market,company_id,name,reason", "2026-12-27,sec,AES,\"Aes, Corp\",gone", "2026-12-31,uk,SPI.L,Spire,gone"], File.ReadAllLines(path));
    }

    [Fact]
    public void Australian_companies_keep_their_figures_only_while_listed_recent_and_unread()
    {
        var reasons = RemovalReview.Reasons(["WOW.AX Woolworths: no annual report found on its website", "OLD.AX Old: no annual report found on its website",
            "GON.AX Gone: no annual report found on its website", "RMD.AX ResMed: already shown from its US filings (RMD)"]);
        var kept = AnzImportPipeline.ToKeep([Co("WOW.AX", "2026-06-28"), Co("OLD.AX", "2023-06-30"), Co("GON.AX", "2026-06-30"), Co("RMD.AX", "2026-06-30"), Co("BHP.AX", "2026-06-30")],
            ["WOW.AX", "OLD.AX", "RMD.AX", "BHP.AX"], ["BHP.AX"], reasons, new DateOnly(2025, 1, 1));

        Assert.Equal(["WOW.AX"], kept.Select(k => k.Company.CompanyId));
    }
}
