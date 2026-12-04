using System.Text.Json;
using CompanyPaisa.Archive.Sec;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Archive.Tests;

/// <summary>
/// The archiver end to end, offline: a fake SEC serving real index files, the real archive on a temp folder. Covers the
/// layout, resuming, the dated snapshots, big issuers' older pages, and retrying a filing that failed.
/// </summary>
public sealed class SecArchiverTests : IDisposable
{
    private const string Cik = "42";
    private const string Recent10K = "0000000042-26-000001";   // in the recent list
    private const string Older10K = "0000000042-19-000001";    // only in an older page
    private static readonly DateOnly Today = new(2026, 12, 2);

    private readonly TempFolder _folder = new();
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 12, 2, 6, 0, 0, TimeSpan.Zero));
    private readonly FakeSecFetcher _sec = new();
    private readonly SqliteArchiveCatalog _catalog;
    private readonly FileArchive _archive;
    private readonly SecArchiver _archiver;

    public SecArchiverTests()
    {
        _catalog = new SqliteArchiveCatalog(Path.Combine(_folder.Path, "catalog.db"));
        _archive = new FileArchive(new LocalDiskBlobStore(_folder.Path), _catalog, _clock);
        var options = Options.Create(new ArchiveOptions { Root = _folder.Path, Sec = { UserAgent = "Test test@test.invalid" } });
        _archiver = new SecArchiver(_sec, _archive, _catalog, options, _clock, NullLogger<SecArchiver>.Instance);

        _sec.Serve(SecIndexes.SubmissionsUrl(Cik), Submissions(
            recent: [(Recent10K, "10-K", "2026-02-20", "co-20251231.htm"), ("0000000042-26-000002", "8-K", "2026-03-01", "x.htm")],
            older: [("CIK0000000042-submissions-001.json", "2018-01-01", "2020-06-30")]));
        _sec.Serve(SecIndexes.OlderSubmissionsUrl("CIK0000000042-submissions-001.json"), OlderPage(
            [(Older10K, "10-K", "2019-02-26", "co-20181231.htm"), ("0000000042-19-000002", "424B2", "2019-03-01", "n.htm")]));
        _sec.Serve(SecIndexes.CompanyFactsUrl(Cik), """{"cik":42,"facts":{}}""");
        ServeFiling(Recent10K, "co-20251231.htm");
        ServeFiling(Older10K, "co-20181231.htm");
    }

    public void Dispose()
    {
        _catalog.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public async Task Archives_each_annual_report_where_anyone_can_find_it()
    {
        var result = await _archiver.ArchiveCompanyAsync(Cik);

        Assert.Empty(result.Problems);
        Assert.Equal(2, result.FilingsArchived);
        foreach (var (acc, primary) in new[] { (Recent10K, "co-20251231.htm"), (Older10K, "co-20181231.htm") })
        {
            var folder = Path.Combine(_folder.Path, "sec", "cik", "0000000042", "filings", acc);
            foreach (var name in new[] { "index.json", primary, "aapl-20250927_htm.xml", "FilingSummary.xml", "R3.htm" }.Concat(StatementFiles))
                Assert.True(File.Exists(Path.Combine(folder, name + ".gz")), $"{acc}/{name}");
            Assert.True(_catalog.FindFiling("sec", acc)!.Complete);
        }
        Assert.True(_archive.Contains(SecArchiver.SubmissionsKey(Cik, Today)));
        Assert.True(_archive.Contains(SecArchiver.FactsKey(Cik, Today)));
        // The 8-K and the 424B2 aren't annual reports.
        Assert.DoesNotContain(_sec.Asked, u => u.Contains("000000004226000002") || u.Contains("000000004219000002"));
    }

    [Fact]
    public async Task A_filing_archived_before_the_statement_files_gets_only_those_and_nothing_else_again()
    {
        // As the first full run left them: complete, without the schema and linkbases.
        foreach (var name in StatementFiles) _sec.Unserve(SecIndexes.FilingFileUrl(Cik, Recent10K, name));
        await _archiver.ArchiveCompanyAsync(Cik);
        Assert.True(_catalog.FindFiling("sec", Recent10K)!.Complete);
        foreach (var name in StatementFiles)
            _sec.Serve(SecIndexes.FilingFileUrl(Cik, Recent10K, name), $"<xml>{name}</xml>");
        var before = _sec.Asked.Count;

        var again = await _archiver.ArchiveCompanyAsync(Cik);

        Assert.Equal(StatementFiles.Select(n => SecIndexes.FilingFileUrl(Cik, Recent10K, n).ToString()).Order(), _sec.Asked.Skip(before).Order());
        Assert.Equal((1, 1, 4), (again.FilingsArchived, again.FilingsAlreadyComplete, again.FilesStored));
    }

    [Fact]
    public async Task A_joint_annual_report_is_kept_once_and_listed_for_both_companies()
    {
        // Like Eversource and NSTAR Electric: one 10-K, listed in both companies' submissions.
        _sec.Serve(SecIndexes.SubmissionsUrl("43"), Submissions(recent: [(Recent10K, "10-K", "2026-02-20", "co-20251231.htm")], older: []));
        _sec.Serve(SecIndexes.CompanyFactsUrl("43"), """{"cik":43,"facts":{}}""");
        await _archiver.ArchiveCompanyAsync(Cik);

        var second = await _archiver.ArchiveCompanyAsync("43");

        Assert.Empty(second.Problems);
        Assert.Equal(1, second.FilingsAlreadyComplete);
        Assert.DoesNotContain(_sec.Asked, u => u.Contains("/data/43/"));
        var shared = Assert.Single(_catalog.Filings("sec", "0000000043"));
        Assert.Equal((Recent10K, "0000000042"), (shared.Accession, shared.Cik));   // its files are in 42's folder
        Assert.Equal(2, _catalog.Filings("sec", "0000000042").Count);
    }

    [Fact]
    public async Task A_second_run_the_same_day_asks_the_sec_nothing()
    {
        await _archiver.ArchiveCompanyAsync(Cik);
        var asked = _sec.Requests;

        var again = await _archiver.ArchiveCompanyAsync(Cik);

        Assert.Equal(asked, _sec.Requests);
        Assert.Equal(2, again.FilingsAlreadyComplete);   // both checked against the archive, without asking the SEC
        Assert.Equal(0, again.FilesStored);
    }

    [Fact]
    public async Task Next_month_takes_new_snapshots_but_skips_old_pages_and_finished_filings()
    {
        await _archiver.ArchiveCompanyAsync(Cik);
        var asked = _sec.Requests;
        _clock.Now = _clock.Now.AddDays(30);

        var later = await _archiver.ArchiveCompanyAsync(Cik);

        Assert.Equal(asked + 2, _sec.Requests);   // today's submissions index and company facts only
        Assert.True(_archive.Contains(SecArchiver.SubmissionsKey(Cik, Today)));
        Assert.True(_archive.Contains(SecArchiver.SubmissionsKey(Cik, Today.AddDays(30))));
        Assert.Equal(2, later.FilingsAlreadyComplete);   // both, from the catalog; the older page wasn't fetched again
        Assert.Empty(later.Problems);
    }

    [Fact]
    public async Task A_filing_that_failed_is_retried_next_time_even_from_a_page_not_read_again()
    {
        var page = SecIndexes.FilingFileUrl(Cik, Older10K, "R3.htm").ToString();
        _sec.Failing.Add(page);

        var first = await _archiver.ArchiveCompanyAsync(Cik);
        Assert.Single(first.Problems);
        Assert.False(_catalog.FindFiling("sec", Older10K)!.Complete);

        _sec.Failing.Clear();
        _clock.Now = _clock.Now.AddDays(30);
        var second = await _archiver.ArchiveCompanyAsync(Cik);

        Assert.Empty(second.Problems);
        Assert.True(_catalog.FindFiling("sec", Older10K)!.Complete);
        Assert.DoesNotContain(SecIndexes.OlderSubmissionsUrl("CIK0000000042-submissions-001.json").ToString(), _sec.Asked.Skip(_sec.Asked.IndexOf(page) + 1));
    }

    [Fact]
    public async Task A_company_the_sec_does_not_know_is_reported_not_thrown()
    {
        var result = await _archiver.ArchiveCompanyAsync("999999");
        Assert.Equal(["no submissions index at the SEC"], result.Problems);
    }

    [Fact]
    public async Task The_fetcher_refuses_every_host_but_the_sec()
    {
        var fetcher = new SecFetcher(new HttpClient(new NoNetwork()),
            Options.Create(new ArchiveOptions { Root = "C:\\x", Sec = { UserAgent = "Test test@test.invalid" } }), _clock,
            NullLogger<SecFetcher>.Instance);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fetcher.GetAsync(new Uri("https://example.com/x")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => fetcher.GetAsync(new Uri("http://www.sec.gov/x")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => fetcher.GetAsync(new Uri("https://sec.gov.evil.test/x")));
    }

    [Fact]
    public async Task A_redirect_off_the_sec_is_refused_before_the_identity_is_sent_there()
    {
        var handler = new Scripted(_ => Redirect("https://evil.test/x"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Fetcher(handler).GetAsync(new Uri("https://www.sec.gov/a")));
        Assert.Equal(["https://www.sec.gov/a"], handler.Asked);
    }

    [Fact]
    public async Task A_redirect_within_the_sec_is_followed()
    {
        var handler = new Scripted(r => r.RequestUri!.AbsolutePath == "/a"
            ? Redirect("/b")
            : new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) });
        Assert.Equal(new byte[] { 1, 2, 3 }, await Fetcher(handler).GetAsync(new Uri("https://www.sec.gov/a")));
        Assert.Equal(["https://www.sec.gov/a", "https://www.sec.gov/b"], handler.Asked);
    }

    [Fact]
    public async Task Timeouts_on_every_attempt_end_as_a_failed_request_the_archiver_records()
    {
        var handler = new Scripted(_ => throw new TaskCanceledException("timed out"));
        await Assert.ThrowsAsync<HttpRequestException>(() => Fetcher(handler).GetAsync(new Uri("https://www.sec.gov/a")));
        Assert.Equal(6, handler.Asked.Count);
    }

    private SecFetcher Fetcher(HttpMessageHandler handler) => new(new HttpClient(handler),
        Options.Create(new ArchiveOptions { Root = "C:\\x", Sec = { UserAgent = "Test test@test.invalid" } }), _clock,
        NullLogger<SecFetcher>.Instance);

    private static HttpResponseMessage Redirect(string to) =>
        new(System.Net.HttpStatusCode.MovedPermanently) { Headers = { Location = new Uri(to, UriKind.RelativeOrAbsolute) } };

    private sealed class Scripted(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<string> Asked { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Asked.Add(request.RequestUri!.ToString());
            return Task.FromResult(respond(request));
        }
    }

    private sealed class NoNetwork : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            throw new InvalidOperationException("no network in tests");
    }

    /// <summary>A filing folder built from Apple's real index.json and FilingSummary.xml (R3 = the income statement).</summary>
    private void ServeFiling(string accession, string primary)
    {
        var index = JsonSerializer.Deserialize<JsonElement>(Fixtures.Bytes("aapl-2025-index.json"));
        var names = index.GetProperty("directory").GetProperty("item").EnumerateArray().Select(i => i.GetProperty("name").GetString()!)
            .Where(n => !n.StartsWith("aapl-20250927.htm", StringComparison.Ordinal)).Append(primary);
        _sec.Serve(SecIndexes.FilingIndexUrl(Cik, accession),
            JsonSerializer.Serialize(new { directory = new { item = names.Select(n => new { name = n }) } }));
        _sec.Serve(SecIndexes.FilingFileUrl(Cik, accession, primary), $"<html>{accession}</html>");
        _sec.Serve(SecIndexes.FilingFileUrl(Cik, accession, "aapl-20250927_htm.xml"), $"<xbrl>{accession}</xbrl>");
        _sec.Serve(SecIndexes.FilingFileUrl(Cik, accession, "FilingSummary.xml"), Fixtures.Bytes("aapl-2025-FilingSummary.xml"));
        _sec.Serve(SecIndexes.FilingFileUrl(Cik, accession, "R3.htm"), $"<html>income {accession}</html>");
        foreach (var name in StatementFiles)
            _sec.Serve(SecIndexes.FilingFileUrl(Cik, accession, name), $"<xml>{name} {accession}</xml>");
    }

    private static readonly string[] StatementFiles =
        ["aapl-20250927.xsd", "aapl-20250927_cal.xml", "aapl-20250927_lab.xml", "aapl-20250927_pre.xml"];

    private static string Submissions((string Acc, string Form, string Filed, string Primary)[] recent, (string Name, string From, string To)[] older) =>
        JsonSerializer.Serialize(new
        {
            cik = Cik,
            name = "TEST CO",
            filings = new
            {
                recent = Columns(recent),
                files = older.Select(o => new { name = o.Name, filingCount = 2, filingFrom = o.From, filingTo = o.To })
            }
        });

    private static string OlderPage((string Acc, string Form, string Filed, string Primary)[] rows) => JsonSerializer.Serialize(Columns(rows));

    private static object Columns((string Acc, string Form, string Filed, string Primary)[] rows) => new
    {
        accessionNumber = rows.Select(r => r.Acc),
        form = rows.Select(r => r.Form),
        filingDate = rows.Select(r => r.Filed),
        reportDate = rows.Select(_ => ""),
        primaryDocument = rows.Select(r => r.Primary)
    };
}
