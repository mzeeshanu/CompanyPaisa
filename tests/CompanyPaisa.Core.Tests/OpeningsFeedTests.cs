using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Data;
using CompanyPaisa.Importer.Postings;
using Microsoft.Extensions.Logging.Abstractions;

namespace CompanyPaisa.Core.Tests;

/// <summary>What a board read says about itself, and the feed file made from it (docs/openings-feed.md).</summary>
public sealed class OpeningsFeedTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 6, 0, 0, TimeSpan.Zero);
    private static readonly JobBoard Workday = new(JobBoard.Workday, "acme/Jobs", "acme.wd1.myworkdayjobs.com");
    private readonly string _folder = Directory.CreateTempSubdirectory("openings-feed").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task Greenhouse_ads_keep_their_text_and_posted_date()
    {
        var read = await Read(new JobBoard(JobBoard.Greenhouse, "acme"), _ => """
            {"jobs":[{"id":7,"title":"Engineer","absolute_url":"https://x.test/7","first_published":"2026-12-01T10:00:00-05:00","location":{"name":"Remote - US"},
              "content":"&lt;p&gt;Build &amp;amp; run&lt;/p&gt;&lt;ul&gt;&lt;li&gt;C#&lt;/li&gt;&lt;li&gt;SQL&lt;/li&gt;&lt;/ul&gt;"},
              {"id":8,"title":"Ingenieur","absolute_url":"https://x.test/8","location":{"name":"Berlin, Germany"}}]}
            """);
        var ad = Assert.Single(read.Open);
        Assert.Equal(("Build & run\n- C#\n- SQL", "remote"), (ad.Text, ad.WorkMode));
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.Zero), ad.PostedAt);
        Assert.Equal((null, "7"), (read.Problem, Assert.Single(read.Listed)));
    }

    [Fact]
    public async Task Lever_and_ashby_ads_keep_theirs_too()
    {
        var lever = Assert.Single((await Read(new JobBoard(JobBoard.Lever, "acme"), _ => """
            [{"id":"a","text":"Engineer","hostedUrl":"https://x.test/a","createdAt":1764547200000,"country":"US","workplaceType":"hybrid","categories":{"location":"Lehi, UT"},
              "description":"<div>Hello</div>","lists":[{"text":"You bring","content":"<li>Care</li>"}],"additional":"<div>Bye</div>"}]
            """)).Open);
        Assert.Equal(("Hello\nYou bring\n- Care\nBye", "hybrid", 2025), (lever.Text, lever.WorkMode, lever.PostedAt!.Value.Year));

        var ashby = Assert.Single((await Read(new JobBoard(JobBoard.Ashby, "acme"), _ => """
            {"jobs":[{"id":"b","title":"Engineer","jobUrl":"https://x.test/b","location":"New York, NY","isListed":true,"workplaceType":"OnSite",
              "publishedAt":"2026-12-02T00:00:00.000+00:00","descriptionHtml":"<p>Hi</p>"}]}
            """)).Open);
        Assert.Equal(("Hi", "onSite", 2), (ashby.Text, ashby.WorkMode, ashby.PostedAt!.Value.Day));
    }

    [Theory]
    [InlineData("greenhouse", "acme")]
    [InlineData("lever", "acme")]
    [InlineData("ashby", "acme")]
    [InlineData("smartrecruiters", "acme")]
    [InlineData("workday", "acme/Jobs")]
    public async Task A_board_that_cannot_be_read_says_so(string system, string board)
    {
        var read = await Read(new JobBoard(system, board, "acme.wd1.myworkdayjobs.com"), _ => null);
        Assert.Equal(BoardRead.Unreachable, read.Problem);
        Assert.Empty(read.Listed);
    }

    [Fact]
    public async Task A_workday_board_that_breaks_off_half_way_is_not_whole()
    {
        var read = await Read(Workday, r => r.Body.Contains("\"offset\":0", StringComparison.Ordinal) ? Page(0, 20) : r.Url.EndsWith("/jobs", StringComparison.Ordinal) ? null : Detail);
        Assert.Equal((BoardRead.Unreachable, 20), (read.Problem, read.Listed.Count));
    }

    [Fact]
    public async Task Ads_beyond_the_limit_of_a_run_are_listed_without_details()
    {
        var read = await Read(Workday, r => r.Url.EndsWith("/jobs", StringComparison.Ordinal) ? Page(0, 5) : Detail, maxNew: 2);
        Assert.Equal((null, 5, 2), (read.Problem, read.Listed.Count, read.Open.Count));
    }

    [Fact]
    public async Task The_file_has_every_board_and_only_new_details()
    {
        var known = new Dictionary<string, Posting> { ["/job/0"] = new("/job/0", "Engineer", "Lehi, UT", "https://x.test/0", null) };
        var read = await Read(Workday, r => r.Url.EndsWith("/jobs", StringComparison.Ordinal) ? Page(0, 2) : Detail, known: known);
        using (var feed = OpeningsFeed.Start(_folder, Now))
        {
            feed.Board(Workday, Acme, Now, read, known);
            feed.Board(new JobBoard(JobBoard.Lever, "acme"), Acme, Now, BoardRead.Failed, known);
            Assert.False(File.Exists(Path.Combine(_folder, OpeningsFeed.OpeningsFile)));   // not before it's finished
            feed.Finish(Now);
        }

        var lines = Lines(OpeningsFeed.OpeningsFile);
        Assert.Equal(["run", "board", "board", "end"], lines.Select(l => l.GetProperty("type").GetString()));
        Assert.Equal(["/job/0", "/job/1"], lines[1].GetProperty("listed").EnumerateArray().Select(x => x.GetString()));
        var ad = Assert.Single(lines[1].GetProperty("openings").EnumerateArray());
        Assert.Equal(("/job/1", "Do it", "ACME"), (ad.GetProperty("id").GetString(), ad.GetProperty("text").GetString(), lines[1].GetProperty("companyId").GetString()));
        Assert.False(lines[1].TryGetProperty("problem", out _));
        Assert.Equal("unreachable", lines[2].GetProperty("problem").GetString());
        Assert.Equal((2, 1, 1), (lines[3].GetProperty("boardCount").GetInt32(), lines[3].GetProperty("incompleteBoardCount").GetInt32(), lines[3].GetProperty("openingCount").GetInt32()));
    }

    [Fact]
    public void An_unfinished_run_leaves_the_last_file_alone()
    {
        using (var feed = OpeningsFeed.Start(_folder, Now)) feed.Finish(Now);
        using (OpeningsFeed.Start(_folder, Now.AddDays(1))) { }
        Assert.Equal(Now, Lines(OpeningsFeed.OpeningsFile)[0].GetProperty("startedAt").GetDateTimeOffset());
    }

    [Fact]
    public void History_has_every_ad_with_its_days()
    {
        using var store = new PostingStore(Path.Combine(_folder, "postings.db"));
        var board = new JobBoard(JobBoard.Ashby, "acme");
        store.Save(board, "ACME", [new("1", "Engineer", "Lehi, UT; Austin, TX", "https://x.test/1", new PayRange(90_000, 120_000))], new DateOnly(2026, 10, 1));
        store.Save(board, "ACME", [new("1", "Engineer", "Lehi, UT; Austin, TX", "https://x.test/1", null)], new DateOnly(2026, 12, 1));
        OpeningsFeed.WriteHistory(_folder, store.All());

        var lines = Lines(OpeningsFeed.HistoryFile);
        Assert.Equal(("2026-10-01", "2026-12-01", 90_000), (lines[0].GetProperty("firstSeen").GetString(), lines[0].GetProperty("lastSeen").GetString(), lines[0].GetProperty("payFrom").GetInt32()));
        Assert.Equal(["Lehi, UT", "Austin, TX"], lines[0].GetProperty("places").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(1, lines[^1].GetProperty("lines").GetInt32());
    }

    [Fact]
    public void A_backup_has_every_ad_and_only_the_newest_copies_stay()
    {
        var copies = Path.Combine(_folder, "copies");
        var board = new JobBoard(JobBoard.Ashby, "acme");
        using var store = new PostingStore(Path.Combine(_folder, "postings.db"));
        for (var day = 1; day <= 3; day++)
        {
            store.Save(board, "ACME", [new($"{day}", "Engineer", "Lehi, UT", $"https://x.test/{day}", null)], new DateOnly(2026, 12, day));
            store.BackupTo(copies, new DateOnly(2026, 12, day), keep: 2);
        }
        var again = store.BackupTo(copies, new DateOnly(2026, 12, 3), keep: 2);

        Assert.Equal(["postings-2026-12-02.db", "postings-2026-12-03.db"], Directory.GetFiles(copies).Select(Path.GetFileName).Order());
        using var copy = new PostingStore(again);
        Assert.Equal(store.Counts(), copy.Counts());
        Assert.Equal(3, copy.Counts().All);
    }

    [Fact]
    public void Companies_come_with_their_board_and_what_they_pay()
    {
        var other = Acme with { CompanyId = "NONE", Name = "No board" };
        var pay = new WorkerPay { CompanyId = "ACME", Year = 2025, MedianEmployeePay = 81_000, CeoPay = 8_100_000, Ratio = 100 };
        var data = new CompanyData([Acme, other], [], [], [], [], new DataSetMetadata("test", null, true, Now), WorkerPayRows: [pay],
            SalarySourceRows: [new(new(2024, 10, 1), new(2026, 6, 30), "US Department of Labor")]);
        OpeningsFeed.WriteCompanies(_folder, data, data.Companies, id => id == "ACME" ? new JobBoard(JobBoard.Lever, "acme") : null);

        var lines = Lines(OpeningsFeed.CompaniesFile);
        Assert.Equal(("salarySource", "h1b", "2024-10-01", "2026-06-30"),
            (lines[0].GetProperty("type").GetString(), lines[0].GetProperty("source").GetString(), lines[0].GetProperty("from").GetString(), lines[0].GetProperty("to").GetString()));
        lines.RemoveAt(0);
        Assert.Equal("lever", lines[0].GetProperty("jobBoard").GetProperty("system").GetString());
        Assert.Equal(81_000, lines[0].GetProperty("medianEmployeePay")[0].GetProperty("amount").GetInt32());
        Assert.False(lines[1].TryGetProperty("jobBoard", out _));
    }

    [Theory]
    [InlineData("<p>One&nbsp;two</p><p></p><script>x()</script><p>a &lt; b</p>", "One two\na < b")]
    [InlineData("Plain words", "Plain words")]
    [InlineData("<p> </p>", null)]
    [InlineData(null, null)]
    public void Ad_text_is_plain_and_keeps_its_shape(string? html, string? text) => Assert.Equal(text, AdText.From(html));

    private static Company Acme => new() { CompanyId = "ACME", Name = "Acme", Ticker = "ACME", Exchange = "NYSE", Sector = "Industrials" };

    private const string Detail = """{"jobPostingInfo":{"title":"Engineer","location":"Lehi, UT","externalUrl":"https://x.test/j","jobDescription":"<p>Do it</p>","startDate":"2026-12-01"}}""";

    private static string Page(int from, int count) =>
        $$"""{"total":{{count}},"jobPostings":[{{string.Join(',', Enumerable.Range(from, count).Select(n => $$"""{"title":"Engineer","externalPath":"/job/{{n}}","locationsText":"Lehi, UT"}"""))}}]}""";

    private static Task<BoardRead> Read(JobBoard board, Func<(string Url, string Body), string?> answer, int maxNew = 100, Dictionary<string, Posting>? known = null) =>
        new BoardReader(new HttpClient(new Web(answer)), NullLogger.Instance, maxNew).ReadAsync(board, id => known?.GetValueOrDefault(id), CancellationToken.None);

    private List<JsonElement> Lines(string file)
    {
        using var reader = new StreamReader(new GZipStream(File.OpenRead(Path.Combine(_folder, file)), CompressionMode.Decompress));
        return [.. reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonDocument.Parse(l).RootElement)];
    }

    /// <summary>Answers instead of the internet; null is a 404.</summary>
    private sealed class Web(Func<(string Url, string Body), string?> answer) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
            return answer((request.RequestUri!.AbsoluteUri, body)) is { } json
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }
}
