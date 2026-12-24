using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using CompanyPaisa.Api.Ops;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Data;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Sqlite;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CompanyPaisa.Api.Tests;

/// <summary>The ingestion API over HTTP: who may call it, what it answers, and that it isn't there unless switched on.</summary>
public sealed class IngestionApiTests : IDisposable
{
    private const string Agent = "test-pc";
    private readonly string _folder = Directory.CreateTempSubdirectory("ingestion-api").FullName;

    private sealed class Factory(string folder, string environment, bool enabled) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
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
                         (HttpMethod.Put, $"batches/{Guid.NewGuid()}"), (HttpMethod.Post, $"batches/{Guid.NewGuid()}/allow-removals") })
            {
                using var request = new HttpRequestMessage(method, "/ops/ingest/v1/" + path);
                request.Headers.Host = host;
                using var response = await client.SendAsync(request);
                // On the console's host: a worker without a signature is unknown (401), a person without a sign-in not allowed (403).
                var expected = host == "companypaisa.com" ? HttpStatusCode.NotFound : method == HttpMethod.Post ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized;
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
        var revision = response.Headers.GetValues(IngestionEndpoints.RevisionHeader).Single();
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
            request.Headers.Add(IngestionEndpoints.BodyHashHeader, hash);
        }
        request.Headers.Add("X-Agent-Id", Agent);
        request.Headers.Add("X-Agent-Timestamp", time);
        request.Headers.Add("X-Agent-Nonce", nonce);
        request.Headers.Add("X-Agent-Signature", OpsSecurity.SignatureHex(key, method.Method, path, time, nonce, hash));
        return client.SendAsync(request);
    }
}
