using CompanyPaisa.Archive.Sec;

namespace CompanyPaisa.Archive.Tests;

/// <summary>The SEC index readers on real index files (cut down from the 2026-12-02 archive run).</summary>
public class SecIndexesTests
{
    [Fact]
    public void Reads_the_submissions_index_and_its_older_pages()
    {
        var s = SecIndexes.ParseSubmissions(Fixtures.Bytes("gs-submissions.json"));
        Assert.Equal("0000886982", s.Cik);
        Assert.Contains("GOLDMAN", s.Name, StringComparison.OrdinalIgnoreCase);
        // Goldman files ~2,000 structured notes every two months: its recent list holds just one 10-K.
        Assert.Single(s.Filings, f => f.Form == "10-K");
        Assert.Equal(39, s.OlderPages.Count);
        Assert.Equal(new SecFilingRef("0000886982-26-000091", "10-K", new DateOnly(2026, 2, 25), new DateOnly(2025, 12, 31), "gs-20251231.htm"),
            s.Filings.Single(f => f.Form == "10-K"));
    }

    [Fact]
    public void Reads_an_older_page()
    {
        var filings = SecIndexes.ParseOlderPage(Fixtures.Bytes("gs-submissions-032.json"));
        var tenK = Assert.Single(filings, f => f.Form == "10-K");
        Assert.Equal("0001193125-17-056804", tenK.Accession);
        Assert.Equal(new DateOnly(2017, 2, 27), tenK.Filed);
    }

    [Fact]
    public void Older_pages_are_read_only_as_far_back_as_needed()
    {
        var s = SecIndexes.ParseSubmissions(Fixtures.Bytes("gs-submissions.json"));
        var pages = SecIndexes.PagesReaching(s, new DateOnly(2016, 12, 2)).ToList();
        Assert.All(pages, p => Assert.True(p.To >= new DateOnly(2016, 12, 2)));
        Assert.DoesNotContain(pages, p => p.To < new DateOnly(2016, 12, 2));
        Assert.True(pages.Count < s.OlderPages.Count);
    }

    [Fact]
    public void Selects_annual_reports_in_the_window_newest_first_each_once()
    {
        var filings = new[]
        {
            new SecFilingRef("a-1", "10-K", new DateOnly(2025, 2, 1), null, "a.htm"),
            new SecFilingRef("a-2", "10-Q", new DateOnly(2025, 5, 1), null, "b.htm"),
            new SecFilingRef("a-3", "10-K/A", new DateOnly(2025, 3, 1), null, "c.htm"),
            new SecFilingRef("a-4", "10-K", new DateOnly(2014, 2, 1), null, "d.htm"),   // too old
            new SecFilingRef("a-1", "10-K", new DateOnly(2025, 2, 1), null, "a.htm"),   // listed twice (recent + older page)
            new SecFilingRef("a-5", "20-F", new DateOnly(2024, 4, 1), null, "e.htm"),
        };
        var selected = SecIndexes.SelectFilings(filings, SecArchiveOptions.AnnualReports, new DateOnly(2016, 12, 2));
        Assert.Equal(["a-3", "a-1", "a-5"], selected.Select(f => f.Accession).ToArray());
    }

    [Theory]
    [InlineData("aapl-2025-index.json", "aapl-20250927_htm.xml")]   // inline XBRL: the extracted instance
    [InlineData("gs-2018-index.json", "gs-20181231.xml")]           // 2019 filing, before inline XBRL
    [InlineData("cpt-2024-index.json", "cpt-20241231_htm.xml")]
    public void Finds_the_xbrl_instance_not_its_linkbases(string index, string expected) =>
        Assert.Equal(expected, SecIndexes.FindXbrlInstance(SecIndexes.ParseFolderIndex(Fixtures.Bytes(index))));

    [Fact]
    public void Keeps_the_schema_and_the_linkbases_a_statement_is_built_from()
    {
        var names = SecIndexes.ParseFolderIndex(Fixtures.Bytes("aapl-2025-index.json"));
        Assert.Equal(["aapl-20250927.xsd", "aapl-20250927_cal.xml", "aapl-20250927_lab.xml", "aapl-20250927_pre.xml"],
            SecIndexes.XbrlStatementFiles(names));
    }

    [Theory]
    [InlineData("aapl-2025-FilingSummary.xml", "R3.htm")]   // Consolidated Statements of Operations
    [InlineData("gs-2018-FilingSummary.xml", "R2.htm")]     // Consolidated Statements of Earnings
    [InlineData("cpt-2024-FilingSummary.xml", "R5.htm")]    // Statements Of Income And Comprehensive Income (combined)
    [InlineData("ko-2021-FilingSummary.xml", "R3.htm")]     // filed under "Uncategorized", beside comprehensive income in "Statements"
    public void Picks_the_income_statement_page(string summary, string expected)
    {
        var pages = SecIndexes.IncomeStatementPages(SecIndexes.ParseFilingSummary(Fixtures.Bytes(summary)), max: 3);
        Assert.Equal([expected], pages.Select(p => p.HtmlFileName).ToArray());
    }

    [Fact]
    public void Builds_the_sec_urls()
    {
        Assert.Equal("https://data.sec.gov/submissions/CIK0000320193.json", SecIndexes.SubmissionsUrl("320193").ToString());
        Assert.Equal("https://data.sec.gov/api/xbrl/companyfacts/CIK0000320193.json", SecIndexes.CompanyFactsUrl("0000320193").ToString());
        Assert.Equal("https://www.sec.gov/Archives/edgar/data/320193/000032019325000079/index.json",
            SecIndexes.FilingIndexUrl("320193", "0000320193-25-000079").ToString());
    }
}
