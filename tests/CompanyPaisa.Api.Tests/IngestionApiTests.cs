using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using CompanyPaisa.Api.Ops;
using CompanyPaisa.Archive;
using CompanyPaisa.Backups;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Data;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Client;
using CompanyPaisa.Ingestion.Sqlite;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyPaisa.Api.Tests;

/// <summary>The ingestion API over HTTP: who may call it, what it answers, and that it isn't there unless switched on.</summary>
public sealed class IngestionApiTests : IDisposable
{
    private const string Agent = "test-pc";
    private readonly string _folder = Directory.CreateTempSubdirectory("ingestion-api").FullName;

    private sealed class Factory(string folder, string environment, bool enabled, params (string Key, string Value)[] settings) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.UseWebRoot(Directory.CreateDirectory(Path.Combine(folder, "web")).FullName);   // not whatever was built on this PC
            File.WriteAllText(Path.Combine(folder, "web", "index.html"), SitePagesFactory.IndexHtml);
            builder.UseSetting("DataSource:Provider", "Excel");
            builder.UseSetting("DataSource:Excel:Path", "../../data/sample/companypaisa.sample.xlsx");
            builder.UseSetting("DataSource:Excel:ReloadOnChange", "false");
            builder.UseSetting("Geo:ZipTablePath", "../../data/reference/us-zip-centroids.sample.csv");
            builder.UseSetting("Analytics:Provider", "None");
            builder.UseSetting("Ops:Enabled", "true");
            builder.UseSetting("Ops:Host", "admin.companypaisa.com");
            builder.UseSetting("Ops:DbPath", Path.Combine(folder, "ops.db"));
            builder.UseSetting("Ingestion:Enabled", enabled ? "true" : "false");
            builder.UseSetting("Ingestion:DatabasePath", Path.Combine(folder, "live.db"));
            builder.UseSetting("Ingestion:SeedPath", Path.Combine(folder, "seed.db"));
            builder.UseSetting("Ingestion:MaxBatchMegabytes", "1");
            if (environment == "Production") builder.UseSetting("Hosting:PublicOrigin", "https://companypaisa.com");
            foreach (var (key, value) in settings) builder.UseSetting(key, value);
        }
    }

    public IngestionApiTests() => SqliteDataStore.ReplaceMarket(Path.Combine(_folder, "seed.db"), "sec", new CompanyData(
        Enumerable.Range(1, 40).Select(i => new Company
        {
            CompanyId = $"C{i}", Name = $"Company {i}", Ticker = $"C{i}", Exchange = "Nasdaq", Sector = "Technology", Currency = "USD", Market = "sec"
        }).ToList(), [], [], [], [], new DataSetMetadata("test", null, false, DateTimeOffset.UnixEpoch)),
        new Dictionary<string, string> { ["data_version"] = "test", ["as_of_date"] = "2026-12-24" });

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { }
    }

    [Fact]
    public async Task Off_means_not_there()
    {
        using var factory = new Factory(_folder, "Development", enabled: false);
        using var client = factory.CreateClient();
        var key = await KeyAsync(client);
        using var on = await SendAsync(client, key, HttpMethod.Get, "/ops/ingest/v1/status");
        // The site's page answers unknown addresses; what matters is that nothing of the API does.
        Assert.NotEqual("application/json", on.Content.Headers.ContentType?.MediaType);
        using var put = await SendAsync(client, key, HttpMethod.Put, $"/ops/ingest/v1/batches/{Guid.NewGuid()}", [1, 2, 3]);
        Assert.False(put.IsSuccessStatusCode);
        Assert.False(File.Exists(Path.Combine(_folder, "live.db")));
    }

    [Fact]
    public async Task Hidden_from_the_public_host_and_closed_to_strangers()
    {
        using var factory = new Factory(_folder, "Production", enabled: true);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        foreach (var host in new[] { "companypaisa.com", "admin.companypaisa.com" })
            foreach (var (method, path) in new[] { (HttpMethod.Get, "status"), (HttpMethod.Get, "snapshot"), (HttpMethod.Get, $"batches/{Guid.NewGuid()}"),
                         (HttpMethod.Put, $"batches/{Guid.NewGuid()}"), (HttpMethod.Get, "files"), (HttpMethod.Get, "files/job-ads"),
                         (HttpMethod.Put, "files/job-ads"), (HttpMethod.Post, "leases/sec"), (HttpMethod.Post, "leases/sec/release"), (HttpMethod.Post, $"batches/{Guid.NewGuid()}/allow-removals"),
                         (HttpMethod.Get, "revisions"), (HttpMethod.Post, "revisions/1-aaaaaaaa/go-back") })
            {
                using var request = new HttpRequestMessage(method, "/ops/ingest/v1/" + path);
                request.Headers.Host = host;
                if (path.EndsWith("go-back", StringComparison.Ordinal)) request.Content = JsonContent.Create(new { current = "1-aaaaaaaa" });
                using var response = await client.SendAsync(request);
                // On the console's host: a worker without a signature is unknown (401), a person without a sign-in not allowed (403).
                var expected = host == "companypaisa.com" ? HttpStatusCode.NotFound : path.EndsWith("allow-removals", StringComparison.Ordinal) || path.StartsWith("revisions", StringComparison.Ordinal) ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized;
                Assert.True(expected == response.StatusCode, $"{host} {method} {path}: {response.StatusCode}");
            }
    }

    [Fact]
    public async Task A_worker_syncs_sends_its_changes_and_may_send_them_again()
    {
        using var factory = new Factory(_folder, "Development", enabled: true);
        using var client = factory.CreateClient();
        var key = await KeyAsync(client);

        var (before, revision) = await SnapshotAsync(client, key);
        var after = Path.Combine(_folder, "after.db");
        File.Copy(before, after);
        Execute(after, "UPDATE companies SET name = 'Renamed' WHERE company_id = 'C1'");
        var path = $"/ops/ingest/v1/batches/{Guid.NewGuid():D}";
        var body = Batch(before, after);

        using var first = await SendAsync(client, key, HttpMethod.Put, path, body);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var result = await first.Content.ReadFromJsonAsync<BatchResult>();
        Assert.True(result!.Changed);
        Assert.NotEqual(revision, result.Revision);
        Assert.Equal(1, result.Tables["companies"].Changed);

        using var second = await SendAsync(client, key, HttpMethod.Put, path, body);
        Assert.True((await second.Content.ReadFromJsonAsync<BatchResult>())!.Repeated);
        using var found = await SendAsync(client, key, HttpMethod.Get, path);
        Assert.Equal(result.Revision, (await found.Content.ReadFromJsonAsync<BatchResult>())!.Revision);
        using var status = await SendAsync(client, key, HttpMethod.Get, "/ops/ingest/v1/status");
        var now = await status.Content.ReadFromJsonAsync<IngestionStatus>();
        Assert.Equal(result.Revision, now!.Revision);
        Assert.Equal(["repeated", "applied"], now.Recent.Select(a => a.Outcome));

        // Another worker that started from the older data.
        using var stale = await SendAsync(client, key, HttpMethod.Put, $"/ops/ingest/v1/batches/{Guid.NewGuid()}", body);
        Assert.Equal((HttpStatusCode.Conflict, "StaleRevision"), (stale.StatusCode, await CodeAsync(stale)));
        Assert.Equal(result.Revision, (await SnapshotAsync(client, key)).Revision);
    }

    [Fact]
    public async Task A_body_other_than_the_signed_one_is_refused()
    {
        using var factory = new Factory(_folder, "Development", enabled: true);
        using var client = factory.CreateClient();
        var key = await KeyAsync(client);
        using var swapped = await SendAsync(client, key, HttpMethod.Put, $"/ops/ingest/v1/batches/{Guid.NewGuid()}", [1, 2, 3], signed: [4, 5, 6]);
        Assert.Equal((HttpStatusCode.BadRequest, "Malformed"), (swapped.StatusCode, await CodeAsync(swapped)));
        using var wrongKey = await SendAsync(client, "another key", HttpMethod.Put, $"/ops/ingest/v1/batches/{Guid.NewGuid()}", [1, 2, 3]);
        Assert.Equal(HttpStatusCode.Forbidden, wrongKey.StatusCode);
        using var large = await SendAsync(client, key, HttpMethod.Put, $"/ops/ingest/v1/batches/{Guid.NewGuid()}", new byte[1024 * 1024 + 1]);
        Assert.Equal((HttpStatusCode.RequestEntityTooLarge, "TooLarge"), (large.StatusCode, await CodeAsync(large)));
    }

    /// <summary>Breaks chosen requests, before or after the server handled them.</summary>
    private sealed class Line(Func<HttpRequestMessage, string?> fault) : DelegatingHandler
    {
        public List<string> Calls { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls.Add($"{request.Method} {request.RequestUri!.AbsolutePath.Split('/')[4]}");
            var what = fault(request);
            if (what == "busy") return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            var response = await base.SendAsync(request, ct);
            if (what != "answer lost") return response;
            response.Dispose();
            throw new HttpRequestException("The connection dropped.");
        }
    }

    private (ApiDataSetPublisher Publisher, Line Line) Worker(Factory factory, string key, Func<HttpRequestMessage, string?>? fault = null)
    {
        var line = new Line(fault ?? (_ => null));
        var api = new HttpIngestionApi(factory.CreateDefaultClient(line), new WorkerCredentials(Agent, key));
        return (new ApiDataSetPublisher(api, new PublisherSettings(Path.Combine(_folder, "worker"), "1.0", [TimeSpan.Zero, TimeSpan.Zero])), line);
    }

    private string Database(string name, string sql)
    {
        var path = Path.Combine(_folder, name);
        File.Copy(Path.Combine(_folder, "seed.db"), path);
        Execute(path, sql);
        return path;
    }

    [Fact]
    public async Task Publishing_sends_only_the_difference_and_checks_the_result()
    {
        using var factory = new Factory(_folder, "Development", enabled: true);
        var (publisher, line) = Worker(factory, await KeyAsync(factory.CreateClient()));
        var log = new List<string>();
        var one = Database("one.db", "UPDATE companies SET name = 'Renamed' WHERE company_id = 'C1'; DELETE FROM companies WHERE company_id = 'C2'");
        var bytes = await File.ReadAllBytesAsync(one);

        var first = await publisher.PublishAsync(one, "test", log.Add);
        Assert.Equal(2, first.Changes);
        Assert.Equal((0, 1, 1), (first.Tables["companies"].Added, first.Tables["companies"].Changed, first.Tables["companies"].Removed));
        Assert.Contains(log, l => l.StartsWith("Checked: revision " + first.Revision, StringComparison.Ordinal));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(one));   // only read

        line.Calls.Clear();
        var again = await publisher.PublishAsync(one, "test", log.Add);
        Assert.Equal((first.Revision, 0), (again.Revision, again.Changes));
        Assert.Equal(["GET status"], line.Calls);   // the copy it kept is enough
        Assert.Equal(["published.db"], Directory.GetFiles(Path.Combine(_folder, "worker")).Select(Path.GetFileName));
    }

    /// <summary>CP-208: a new layout on the site doesn't change the revision, so the revision alone can't tell the kept copy is out of date.</summary>
    [Fact]
    public async Task A_kept_copy_in_an_older_layout_is_downloaded_again()
    {
        using var factory = new Factory(_folder, "Development", enabled: true);
        var (publisher, line) = Worker(factory, await KeyAsync(factory.CreateClient()));
        var one = Database("one.db", "UPDATE companies SET name = 'Renamed' WHERE company_id = 'C1'");
        var first = await publisher.PublishAsync(one, "test", _ => { });
        Execute(Path.Combine(_folder, "worker", "published.db"), $"PRAGMA user_version = {CompanyPaisa.Data.Sqlite.SqliteDataStore.SchemaVersion - 1}");

        line.Calls.Clear();
        var again = await publisher.PublishAsync(one, "test", _ => { });
        Assert.Equal((first.Revision, 0), (again.Revision, again.Changes));
        Assert.Equal(2, line.Calls.Count);   // the status, then the download
    }

    [Fact]
    public async Task Work_from_an_older_revision_is_refused_instead_of_undoing_the_newer_one()
    {
        using var factory = new Factory(_folder, "Development", enabled: true);
        IPublishedData published = Worker(factory, await KeyAsync(factory.CreateClient())).Publisher;
        string mine = Path.Combine(_folder, "mine.db"), theirs = Path.Combine(_folder, "theirs.db");
        var start = await published.DownloadAsync(mine, _ => { });
        Assert.Equal(start, await published.DownloadAsync(theirs, _ => { }));
        void Rename(string path, string id)
        {
            using var db = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Pooling=False");
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = $"UPDATE companies SET name = 'Renamed' WHERE company_id = '{id}'";
            cmd.ExecuteNonQuery();
        }
        Rename(theirs, "C1");
        Rename(mine, "C2");
        var first = await published.PublishAsync(theirs, start, "test", _ => { });
        Assert.Equal(1, first.Changes);

        Assert.Equal(RefusalCode.StaleRevision, (await Assert.ThrowsAsync<BatchRefusedException>(() => published.PublishAsync(mine, start, "test", _ => { }))).Code);
        // Started again from the newer one, both changes are there.
        var now = await published.DownloadAsync(mine, _ => { });
        Assert.Equal(first.Revision, now);
        Rename(mine, "C2");
        Assert.Equal(1, (await published.PublishAsync(mine, now, "test", _ => { })).Changes);
    }

    private static async Task<bool> ShowsAsync(HttpClient client, string name) => (await client.GetStringAsync("/company/C1")).Contains(name, StringComparison.Ordinal);

    [Fact]
    public async Task The_site_follows_updates_without_a_restart_and_one_setting_goes_back()
    {
        (string, string)[] old = [("DataSource:Provider", "Sqlite"), ("DataSource:Sqlite:Path", Path.Combine(_folder, "seed.db")), ("DataSource:Sqlite:ReloadOnChange", "false")];
        var renamed = Database("one.db", "UPDATE companies SET name = 'Renamed' WHERE company_id = 'C1'");
        using (var factory = new Factory(_folder, "Development", enabled: true, ("DataSource:Provider", "Published")))
        {
            using var client = factory.CreateClient();
            var publisher = Worker(factory, await KeyAsync(client)).Publisher;
            Assert.True(await ShowsAsync(client, "Company 1"));
            await publisher.PublishAsync(renamed, "test", _ => { });
            Assert.True(await ShowsAsync(client, "Renamed"));   // the page had been made, and its answers cached, before

            await Assert.ThrowsAsync<BatchRefusedException>(() => publisher.PublishAsync(Database("few.db", "DELETE FROM companies WHERE company_id <> 'C1'"), "test", _ => { }));
            Assert.True(await ShowsAsync(client, "Renamed"));
        }
        using (var back = new Factory(_folder, "Development", enabled: true, old))
            Assert.True(await ShowsAsync(back.CreateClient(), "Company 1"));
        // And forward again; it doesn't need the API to be on.
        using (var again = new Factory(_folder, "Development", enabled: false, ("DataSource:Provider", "Published")))
            Assert.True(await ShowsAsync(again.CreateClient(), "Renamed"));
    }

    [Fact]
    public async Task A_busy_server_and_a_lost_answer_still_end_in_one_update()
    {
        using var factory = new Factory(_folder, "Development", enabled: true);
        using var client = factory.CreateClient();
        var key = await KeyAsync(client);
        var (busy, lost) = (true, true);
        var (publisher, line) = Worker(factory, key, r =>
        {
            if (busy) { busy = false; return "busy"; }
            if (r.Method != HttpMethod.Put || !lost) return null;
            lost = false;
            return "answer lost";
        });
        var result = await publisher.PublishAsync(Database("one.db", "UPDATE companies SET name = 'Renamed' WHERE company_id = 'C1'"), "test", _ => { });

        Assert.StartsWith("1-", result.Revision);
        Assert.Single(line.Calls, "PUT batches");
        using var status = await SendAsync(client, key, HttpMethod.Get, "/ops/ingest/v1/status");
        Assert.Equal(["applied"], (await status.Content.ReadFromJsonAsync<IngestionStatus>())!.Recent.Select(a => a.Outcome));
    }

    [Fact]
    public async Task What_could_not_be_sent_goes_with_the_next_update()
    {
        using var factory = new Factory(_folder, "Development", enabled: true);
        var key = await KeyAsync(factory.CreateClient());
        var down = Worker(factory, key, _ => "busy").Publisher;
        var lost = await Assert.ThrowsAsync<HttpRequestException>(() => down.PublishAsync(Database("one.db", "UPDATE companies SET name = 'One' WHERE company_id = 'C1'"), "test", _ => { }));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, lost.StatusCode);

        var later = Database("two.db", "UPDATE companies SET name = 'One' WHERE company_id = 'C1'; UPDATE companies SET name = 'Two' WHERE company_id = 'C2'");
        Assert.Equal(2, (await Worker(factory, key).Publisher.PublishAsync(later, "test", _ => { })).Changes);
    }

    [Fact]
    public async Task An_update_a_person_allowed_goes_through_when_sent_again()
    {
        using var factory = new Factory(_folder, "Development", enabled: true);
        using var client = factory.CreateClient();
        var publisher = Worker(factory, await KeyAsync(client)).Publisher;
        var few = Database("few.db", "DELETE FROM companies WHERE company_id NOT IN ('C1', 'C2')");
        var refused = await Assert.ThrowsAsync<BatchRefusedException>(() => publisher.PublishAsync(few, "test", _ => { }));
        Assert.Equal(RefusalCode.TooManyRemovals, refused.Code);

        async Task<JsonElement> Update() => (await client.GetFromJsonAsync<JsonElement>("/ops/overview")).GetProperty("dataUpdates")[0];
        var update = await Update();
        Assert.True(update.GetProperty("needsOk").GetBoolean());
        using var allowed = await client.PostAsync($"/ops/ingest/v1/batches/{update.GetProperty("batchId").GetString()}/allow-removals", null);
        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        Assert.False((await Update()).GetProperty("needsOk").GetBoolean());
        Assert.Equal(38, (await publisher.PublishAsync(few, "test", _ => { })).Tables["companies"].Removed);
    }

    [Fact]
    public async Task A_person_goes_back_to_earlier_data_and_the_worker_builds_on_it()
    {
        using var factory = new Factory(_folder, "Development", enabled: true, ("DataSource:Provider", "Published"));
        using var client = factory.CreateClient();
        var publisher = Worker(factory, await KeyAsync(client)).Publisher;
        await publisher.PublishAsync(Database("bad.db", "UPDATE companies SET name = 'Wrong' WHERE company_id = 'C1'"), "bad-job", _ => { });
        Assert.True(await ShowsAsync(client, "Wrong"));

        var list = await client.GetFromJsonAsync<List<DataSetRevision>>("/ops/ingest/v1/revisions");
        Assert.Equal([(true, "bad-job"), (false, null)], list!.Select(r => (r.Current, r.Job)));
        var (now, first) = (list![0].Revision, list[1].Revision);
        using var gone = await client.PostAsJsonAsync("/ops/ingest/v1/revisions/9-aaaaaaaa/go-back", new { current = now });
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
        using var stale = await client.PostAsJsonAsync($"/ops/ingest/v1/revisions/{first}/go-back", new { current = first });
        Assert.Equal((HttpStatusCode.Conflict, "StaleRevision"), (stale.StatusCode, await CodeAsync(stale)));
        Assert.True(await ShowsAsync(client, "Wrong"));

        using var back = await client.PostAsJsonAsync($"/ops/ingest/v1/revisions/{first}/go-back", new { current = now });
        Assert.Equal(HttpStatusCode.OK, back.StatusCode);
        Assert.True(await ShowsAsync(client, "Company 1"));
        var overview = await client.GetFromJsonAsync<JsonElement>("/ops/overview");
        Assert.Equal("wentBack", overview.GetProperty("dataUpdates")[0].GetProperty("outcome").GetString());
        Assert.Contains(overview.GetProperty("recentAudit").EnumerateArray(), a => a.ToString().Contains("ingest:go_back", StringComparison.Ordinal));

        var next = await publisher.PublishAsync(Database("next.db", "UPDATE companies SET name = 'Right' WHERE company_id = 'C1'"), "next-job", _ => { });
        Assert.StartsWith("3-", next.Revision);
        Assert.True(await ShowsAsync(client, "Right"));
    }

    [Fact]
    public async Task A_worker_is_told_at_once_when_the_api_is_off_or_its_key_is_wrong()
    {
        using var off = new Factory(_folder, "Development", enabled: false);
        var (publisher, line) = Worker(off, await KeyAsync(off.CreateClient()));
        var seed = Path.Combine(_folder, "seed.db");
        Assert.Contains("switched off", (await Assert.ThrowsAsync<HttpRequestException>(() => publisher.PublishAsync(seed, "test", _ => { }))).Message);
        Assert.Single(line.Calls);

        using var on = new Factory(_folder, "Development", enabled: true);
        var wrong = Worker(on, "another key");
        Assert.Equal(HttpStatusCode.Forbidden, (await Assert.ThrowsAsync<HttpRequestException>(() => wrong.Publisher.PublishAsync(seed, "test", _ => { }))).StatusCode);
        Assert.Single(wrong.Line.Calls);
        Assert.DoesNotContain("another key", new WorkerCredentials(Agent, "another key", "id", "secret").ToString());
    }

    [Fact]
    public async Task Removing_many_companies_waits_for_a_person()
    {
        using var factory = new Factory(_folder, "Development", enabled: true);
        using var client = factory.CreateClient();
        var key = await KeyAsync(client);
        var (before, _) = await SnapshotAsync(client, key);
        var after = Path.Combine(_folder, "after.db");
        File.Copy(before, after);
        Execute(after, "DELETE FROM companies WHERE company_id NOT IN ('C1', 'C2')");
        var body = Batch(before, after);
        var path = $"/ops/ingest/v1/batches/{Guid.NewGuid():D}";

        using var early = await client.PostAsync(path + "/allow-removals", null);
        Assert.Equal(HttpStatusCode.NotFound, early.StatusCode);
        using var refused = await SendAsync(client, key, HttpMethod.Put, path, body);
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "TooManyRemovals"), (refused.StatusCode, await CodeAsync(refused)));
        using var allowed = await client.PostAsync(path + "/allow-removals", null);
        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        using var applied = await SendAsync(client, key, HttpMethod.Put, path, body);
        Assert.Equal(38, (await applied.Content.ReadFromJsonAsync<BatchResult>())!.Tables["companies"].Removed);
    }

    [Fact]
    public async Task A_cancelled_key_is_refused_at_once_and_stays_so_after_a_restart()
    {
        var bootstrap = ("Ops:BootstrapAgentKeys:" + Agent, "a key from the settings");
        using (var factory = new Factory(_folder, "Development", enabled: true, bootstrap))
        using (var client = factory.CreateClient())
        {
            using var before = await SendAsync(client, bootstrap.Item2, HttpMethod.Get, "/ops/ingest/v1/status");
            Assert.Equal(HttpStatusCode.OK, before.StatusCode);
            using var cancelled = await client.PostAsync($"/ops/agents/{Agent}/keys/cancel", null);
            Assert.Equal(HttpStatusCode.NoContent, cancelled.StatusCode);
            using var after = await SendAsync(client, bootstrap.Item2, HttpMethod.Get, "/ops/ingest/v1/status");
            Assert.Equal(HttpStatusCode.Forbidden, after.StatusCode);
            using var emptyKey = await SendAsync(client, "", HttpMethod.Get, "/ops/ingest/v1/status");
            Assert.Equal(HttpStatusCode.Forbidden, emptyKey.StatusCode);
            using var again = await client.PostAsync($"/ops/agents/{Agent}/keys/cancel", null);
            Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
            var overview = await client.GetFromJsonAsync<OpsOverviewResponse>("/ops/overview");
            Assert.Equal((Agent, false), (overview!.AgentKeys.Single().AgentId, overview.AgentKeys.Single().Active));
            Assert.Contains(overview.RecentAudit, a => a.Action == "cancel_agent_key" && a.Target == Agent);
        }
        using (var factory = new Factory(_folder, "Development", enabled: true, bootstrap))
        using (var client = factory.CreateClient())
        {
            using var restarted = await SendAsync(client, bootstrap.Item2, HttpMethod.Get, "/ops/ingest/v1/status");
            Assert.Equal(HttpStatusCode.Forbidden, restarted.StatusCode);
            using var newKey = await SendAsync(client, await KeyAsync(client), HttpMethod.Get, "/ops/ingest/v1/status");
            Assert.Equal(HttpStatusCode.OK, newKey.StatusCode);
        }
    }

    [Fact]
    public async Task A_pcs_key_opens_nothing_in_the_console_and_a_public_api_key_nothing_here()
    {
        using var factory = new Factory(_folder, "Production", enabled: true, ("Ops:BootstrapAgentKeys:" + Agent, "worker key"),
            ("Api:Keys:0:Name", "partner"), ("Api:Keys:0:Key", "public-api-key-for-tests"));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://admin.companypaisa.com") });
        using var allowed = await SendAsync(client, "worker key", HttpMethod.Get, "/ops/ingest/v1/status");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        foreach (var (method, path) in new[] { (HttpMethod.Get, "/ops/overview"), (HttpMethod.Post, $"/ops/agents/{Agent}/keys/rotate"),
                     (HttpMethod.Post, $"/ops/agents/{Agent}/keys/cancel"), (HttpMethod.Post, $"/ops/ingest/v1/batches/{Guid.NewGuid()}/allow-removals") })
        {
            using var refused = await SendAsync(client, "worker key", method, path);
            Assert.True(refused.StatusCode == HttpStatusCode.Forbidden, $"{path}: {refused.StatusCode}");
        }
        using var request = new HttpRequestMessage(HttpMethod.Get, "/ops/ingest/v1/status");
        request.Headers.Add("X-Api-Key", "public-api-key-for-tests");
        using var publicKey = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, publicKey.StatusCode);
        using var signedWithIt = await SendAsync(client, "public-api-key-for-tests", HttpMethod.Get, "/ops/ingest/v1/status");
        Assert.Equal(HttpStatusCode.Forbidden, signedWithIt.StatusCode);
    }

    [Fact]
    public async Task Backups_take_the_right_files_and_never_a_pcs_key()
    {
        var bucket = new LocalDiskBlobStore(Path.Combine(_folder, "bucket"));
        using var factory = new Factory(_folder, "Development", enabled: true, ("Ops:BootstrapAgentKeys:" + Agent, "a key from the settings"), ("Backups:Enabled", "true"),
            ("Backups:Store:ServiceUrl", "http://localhost:1"), ("Backups:Store:Bucket", "b"), ("Backups:Store:AccessKeyId", "k"), ("Backups:Store:SecretAccessKey", "s"));
        using var app = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<IDeletableBlobStore>(bucket)));
        using var client = app.CreateClient();
        using var status = await SendAsync(client, "a key from the settings", HttpMethod.Get, "/ops/ingest/v1/status");   // creates both databases
        Assert.Equal(HttpStatusCode.OK, status.StatusCode);

        using var sent = await SendAsync(client, "a key from the settings", HttpMethod.Put, "/ops/ingest/v1/files/job-ads", [1, 2, 3]);
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        await app.Services.GetRequiredService<DatabaseBackup>().RunAsync();

        var states = (await client.GetFromJsonAsync<OpsOverviewResponse>("/ops/overview"))!.Backups;
        Assert.Equal([("database", null), ("files", null), ("ops", null)], states.Select(s => (s.Name, s.Error)));
        var ops = Path.Combine(_folder, "restored-ops.db");
        await using (var zip = new System.IO.Compression.GZipStream(new MemoryStream((await bucket.ReadAsync(bucket.List("ops/").Single()))!), System.IO.Compression.CompressionMode.Decompress))
        await using (var file = File.Create(ops)) await zip.CopyToAsync(file);
        Assert.DoesNotContain("a key from the settings", System.Text.Encoding.Latin1.GetString(await File.ReadAllBytesAsync(ops)));
        // The site itself still has it.
        using var still = await SendAsync(client, "a key from the settings", HttpMethod.Get, "/ops/ingest/v1/status");
        Assert.Equal(HttpStatusCode.OK, still.StatusCode);
    }

    [Fact]
    public void A_failed_or_old_backup_raises_an_alert()
    {
        var now = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        OpsAlert[] Alerts(DateOnly? latest, string? error) => [.. OpsEndpoints.BackupAlerts([new BackupState("database", latest, 1, error, now)], new BackupOptions(), now)];
        Assert.Empty(Alerts(new(2026, 12, 23), null));
        Assert.Equal("warn", Alerts(new(2026, 12, 23), "no connection").Single().Severity);
        Assert.Equal("error", Alerts(new(2026, 12, 20), null).Single().Severity);
        Assert.Equal("error", Alerts(null, "no connection").Single().Severity);
    }

    [Fact]
    public async Task A_file_is_kept_for_the_next_worker_and_only_replaced_by_one_who_had_it()
    {
        using var factory = new Factory(_folder, "Development", enabled: true);
        var api = new HttpIngestionApi(factory.CreateClient(), new WorkerCredentials(Agent, await KeyAsync(factory.CreateClient())));
        string Bytes(string name, byte value, int count)
        {
            var path = Path.Combine(_folder, name);
            File.WriteAllBytes(path, [.. Enumerable.Repeat(value, count)]);
            return path;
        }
        Assert.Empty(await api.ListFilesAsync());
        var one = await api.SendFileAsync("job-ads", Bytes("one", 1, 100_000), null);
        Assert.Equal(one, Assert.Single(await api.ListFilesAsync()));
        Assert.Equal((Agent, 100_000L), (one.Worker, one.Size));

        var got = Path.Combine(_folder, "got");
        Assert.Equal(one.Version, await api.DownloadFileAsync("job-ads", got));
        Assert.Equal(await File.ReadAllBytesAsync(Path.Combine(_folder, "one")), await File.ReadAllBytesAsync(got));

        async Task<RefusalCode> RefusedAsync(string path, string? replaces) => (await Assert.ThrowsAsync<BatchRefusedException>(() => api.SendFileAsync("job-ads", path, replaces))).Code;
        var two = Bytes("two", 2, 100_001);
        Assert.Equal(RefusalCode.StaleRevision, await RefusedAsync(two, null));
        Assert.Equal(RefusalCode.StaleRevision, await RefusedAsync(two, "another version"));
        Assert.Equal(RefusalCode.MuchSmaller, await RefusedAsync(Bytes("small", 3, 49_000), one.Version));
        Assert.Equal(RefusalCode.TooLarge, await RefusedAsync(Bytes("large", 3, 1024 * 1024 + 1), one.Version));
        Assert.Equal(one, Assert.Single(await api.ListFilesAsync()));

        var next = await api.SendFileAsync("job-ads", two, one.Version);
        Assert.Equal(next, await api.SendFileAsync("job-ads", two, one.Version));   // the first answer got lost
        Assert.Equal(next.Version, await api.DownloadFileAsync("job-ads", got));
        Assert.Equal(await File.ReadAllBytesAsync(two), await File.ReadAllBytesAsync(got));
        foreach (var name in new[] { "Job-Ads", "a..b", ".hidden", "a%2Fb", "a%5Cb" })
            await Assert.ThrowsAsync<HttpRequestException>(() => api.SendFileAsync(name, two, null));
    }

    [Fact]
    public async Task The_console_shows_the_report_a_worker_stored()
    {
        using var factory = new Factory(_folder, "Development", enabled: true, ("Ops:DataDirectory", Directory.CreateDirectory(Path.Combine(_folder, "image")).FullName));
        using var client = factory.CreateClient();
        await File.WriteAllTextAsync(Path.Combine(_folder, "image", "validation-report.md"), "# Data validation report — from the image\n- Errors: **7**\n");
        async Task<OpsDataConfidenceResponse> ShownAsync() => factory.Services.GetRequiredService<OpsDataConfidenceService>().ReadSnapshot();
        Assert.Equal(("from the image", 7), ((await ShownAsync()).ValidationReportUtc, (await ShownAsync()).ErrorsCount));

        var report = Path.Combine(_folder, "validation-report.md");
        await File.WriteAllTextAsync(report, "# Data validation report — from a worker\n- Errors: **2**\n");
        var files = new WorkerFiles(new HttpIngestionApi(client, new WorkerCredentials(Agent, await KeyAsync(client))), new PublisherSettings(Path.Combine(_folder, "worker"), "1.0", []));
        await files.SaveAsync([new WorkerFile("validation-report.md", report)], _ => { });
        Assert.Equal(("from a worker", 2), ((await ShownAsync()).ValidationReportUtc, (await ShownAsync()).ErrorsCount));
    }

    [Fact]
    public async Task Workers_take_turns_over_the_api()
    {
        using var factory = new Factory(_folder, "Development", enabled: true, ("Ops:BootstrapAgentKeys:pc-a", "key a"), ("Ops:BootstrapAgentKeys:pc-b", "key b"));
        HttpIngestionApi Api(string agent, string key) => new(factory.CreateClient(), new WorkerCredentials(agent, key));
        HttpIngestionApi a = Api("pc-a", "key a"), b = Api("pc-b", "key b");
        var due = DateTimeOffset.UtcNow.AddMinutes(-1);
        Assert.True((await a.TakeLeaseAsync("sec", new LeaseRequest("1", "daily-sec-feed", due))).Granted);
        var busy = await b.TakeLeaseAsync("sec", new LeaseRequest("2", "daily-sec-feed", due));
        Assert.Equal((false, false, "pc-a", "daily-sec-feed"), (busy.Granted, busy.AlreadyDone, busy.Worker, busy.Job));
        await a.ReleaseLeaseAsync("sec", new LeaseRelease("1", "daily-sec-feed", due, true));
        Assert.True((await b.TakeLeaseAsync("sec", new LeaseRequest("2", "daily-sec-feed", due))).AlreadyDone);
        Assert.True((await b.TakeLeaseAsync("sec", new LeaseRequest("2", "daily-sec-feed", null))).Granted);

        // A run that is still to come can't be reported as done, and a stranger gets no turn.
        var early = new LeaseRelease("2", "daily-sec-feed", DateTimeOffset.UtcNow.AddDays(1), true);
        Assert.Equal(RefusalCode.Malformed, (await Assert.ThrowsAsync<BatchRefusedException>(() => b.ReleaseLeaseAsync("sec", early))).Code);
        Assert.Equal(RefusalCode.Malformed, (await Assert.ThrowsAsync<BatchRefusedException>(() => b.TakeLeaseAsync("sec", new LeaseRequest("", "x", null)))).Code);
        Assert.Equal(HttpStatusCode.Forbidden, (await Assert.ThrowsAsync<HttpRequestException>(() => Api("pc-b", "key a").TakeLeaseAsync("sec", new LeaseRequest("3", "x", null)))).StatusCode);
    }

    [Fact]
    public async Task Too_many_calls_are_turned_away()
    {
        using var factory = new Factory(_folder, "Development", enabled: true, ("Ingestion:RequestsPerMinute", "3"));
        using var client = factory.CreateClient();
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
        {
            using var response = await SendAsync(client, "a guess", HttpMethod.Get, "/ops/ingest/v1/status");
            codes.Add(response.StatusCode);
        }
        // The window may turn over once in between, never twice.
        Assert.Contains(HttpStatusCode.TooManyRequests, codes);
        Assert.Equal(HttpStatusCode.Forbidden, codes[0]);
    }

    private static async Task<string> KeyAsync(HttpClient client)
    {
        using var response = await client.PostAsync($"/ops/agents/{Agent}/keys/rotate", null);
        return (await response.Content.ReadFromJsonAsync<RotateAgentKeyResponse>())!.PlaintextKey;
    }

    private async Task<(string Path, string Revision)> SnapshotAsync(HttpClient client, string key)
    {
        using var response = await SendAsync(client, key, HttpMethod.Get, "/ops/ingest/v1/snapshot");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var path = Path.Combine(_folder, $"{Guid.NewGuid():N}.db");
        await using (var file = File.Create(path))
        await using (var zip = new System.IO.Compression.GZipStream(await response.Content.ReadAsStreamAsync(), System.IO.Compression.CompressionMode.Decompress))
            await zip.CopyToAsync(file);
        var revision = response.Headers.GetValues(IngestionProtocol.RevisionHeader).Single();
        Assert.Equal(revision, DataSetState.Revision(path));
        return (path, revision);
    }

    private static byte[] Batch(string before, string after)
    {
        using var bytes = new MemoryStream();
        DataSetComparer.WriteBatch(before, after, bytes, "test-job", "1.0");
        return bytes.ToArray();
    }

    private static void Execute(string path, string sql)
    {
        using var db = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Pooling=False");
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string key, HttpMethod method, string path, byte[]? body = null, byte[]? signed = null)
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(signed ?? body ?? []));
        var (time, nonce) = (DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), Guid.NewGuid().ToString("N"));
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = new ByteArrayContent(body);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue(BatchFormat.ContentType);
            request.Headers.Add(IngestionProtocol.BodyHashHeader, hash);
        }
        request.Headers.Add("X-Agent-Id", Agent);
        request.Headers.Add("X-Agent-Timestamp", time);
        request.Headers.Add("X-Agent-Nonce", nonce);
        request.Headers.Add("X-Agent-Signature", OpsSecurity.SignatureHex(key, method.Method, path, time, nonce, hash));
        return client.SendAsync(request);
    }
}
