using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using CompanyPaisa.Api.Ops;
using CompanyPaisa.Archive;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyPaisa.Api.Tests;

/// <summary>The worker's installers: private, whole or not there, and only put there by the person signed in (CP-210).</summary>
public sealed class InstallerTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("installers").FullName;
    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    private LocalDiskBlobStore Bucket => new(Path.Combine(_folder, "bucket"));

    private WebApplicationFactory<Program> App(string environment = "Development", bool storage = true) => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment(environment);
        b.UseSetting("DataSource:Provider", "Excel");
        b.UseSetting("DataSource:Excel:Path", "../../data/sample/companypaisa.sample.xlsx");
        b.UseSetting("DataSource:Excel:ReloadOnChange", "false");
        b.UseSetting("Geo:ZipTablePath", "../../data/reference/us-zip-centroids.sample.csv");
        b.UseSetting("Analytics:Provider", "None");
        b.UseSetting("Ops:Host", "admin.companypaisa.com");
        b.UseSetting("Ops:DbPath", Path.Combine(_folder, "ops.db"));
        if (environment == "Production") b.UseSetting("Hosting:PublicOrigin", "https://companypaisa.com");
        if (storage) b.ConfigureTestServices(s => s.AddSingleton<IDeletableBlobStore>(Bucket));
    });

    private static byte[] Program(int size)
    {
        var bytes = new byte[size];
        new Random(1).NextBytes(bytes);
        "MZ"u8.CopyTo(bytes);
        return bytes;
    }

    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static Task<HttpResponseMessage> PartAsync(HttpClient client, string version, int part, byte[] bytes) =>
        client.PutAsync($"/ops/installers/{version}/parts/{part}", new ByteArrayContent(bytes) { Headers = { ContentType = new MediaTypeHeaderValue("application/octet-stream") } });

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, string version, byte[] file, string? hash = null)
    {
        foreach (var (bytes, part) in file.Chunk(InstallerStore.PartBytes).Select((b, i) => (b, i)))
            Assert.Equal(HttpStatusCode.NoContent, (await PartAsync(client, version, part, bytes)).StatusCode);
        return await client.PostAsJsonAsync($"/ops/installers/{version}/finish", new FinishInstallerRequest(file.Length, hash ?? Hash(file)));
    }

    private static async Task<string[]> VersionsAsync(HttpClient client) =>
        [.. (await client.GetFromJsonAsync<InstallersResponse>("/ops/installers"))!.Releases.Select(r => r.Version)];

    [Fact]
    public async Task What_is_uploaded_in_parts_is_downloaded_whole_and_both_are_in_the_audit_log()
    {
        using var app = App();
        using var client = app.CreateClient();
        var file = Program(InstallerStore.PartBytes * 2 + 5);
        Assert.Equal(HttpStatusCode.OK, (await UploadAsync(client, "2026.1230.204", file)).StatusCode);

        using var download = await client.GetAsync("/ops/installers/2026.1230.204/download");
        Assert.Equal(file, await download.Content.ReadAsByteArrayAsync());
        Assert.Equal(("CompanyPaisaSetup-2026.1230.204.exe", (long?)file.Length), (download.Content.Headers.ContentDisposition!.FileName, download.Content.Headers.ContentLength));
        Assert.True(download.Headers.CacheControl!.NoStore);
        var audit = (await client.GetFromJsonAsync<OpsOverviewResponse>("/ops/overview"))!.RecentAudit.Select(a => a.Action);
        Assert.Contains("installer:upload", audit);
        Assert.Contains("installer:download", audit);
    }

    [Fact]
    public async Task Nobody_gets_or_puts_one_without_signing_in()
    {
        using (var mine = App())
        using (var client = mine.CreateClient()) await UploadAsync(client, "2026.1230.204", Program(100));

        using var app = App("Production");
        using var stranger = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        foreach (var (method, path) in new[]
        {
            (HttpMethod.Get, "/ops/installers"), (HttpMethod.Get, "/ops/installers/2026.1230.204/download"),
            (HttpMethod.Put, "/ops/installers/2026.1230.205/parts/0"), (HttpMethod.Post, "/ops/installers/2026.1230.205/finish")
        })
            foreach (var (host, expected) in new[] { ("admin.companypaisa.com", HttpStatusCode.Forbidden), ("companypaisa.com", HttpStatusCode.NotFound) })
            {
                using var request = new HttpRequestMessage(method, path) { Content = method == HttpMethod.Get ? null : JsonContent.Create(new FinishInstallerRequest(1, "x")) };
                request.Headers.Host = host;
                Assert.Equal(expected, (await stranger.SendAsync(request)).StatusCode);
            }
    }

    [Fact]
    public async Task A_file_that_did_not_arrive_whole_is_never_offered()
    {
        using var app = App();
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.Conflict, (await UploadAsync(client, "2026.1230.204", Program(100), Hash([1]))).StatusCode);
        // A part missing.
        await PartAsync(client, "2026.1230.205", 0, Program(InstallerStore.PartBytes));
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/ops/installers/2026.1230.205/finish", new FinishInstallerRequest(InstallerStore.PartBytes + 1, "x"))).StatusCode);

        Assert.Empty(await VersionsAsync(client));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/ops/installers/2026.1230.204/download")).StatusCode);
        // Trying again from the start works.
        Assert.Equal(HttpStatusCode.OK, (await UploadAsync(client, "2026.1230.204", Program(200))).StatusCode);
    }

    [Fact]
    public async Task A_version_never_changes_once_it_is_there()
    {
        using var app = App();
        using var client = app.CreateClient();
        var file = Program(100);
        await UploadAsync(client, "2026.1230.204", file);
        Assert.Equal(HttpStatusCode.Conflict, (await PartAsync(client, "2026.1230.204", 0, Program(50))).StatusCode);
        Assert.Equal(file, await client.GetByteArrayAsync("/ops/installers/2026.1230.204/download"));
    }

    [Fact]
    public async Task Another_file_is_refused_at_its_first_part()
    {
        using var app = App();
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.Conflict, (await PartAsync(client, "2026.1230.204", 0, [1, 2, 3])).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PartAsync(client, "1.0.0", 0, Program(100))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PartAsync(client, "2026.1230.204", InstallerStore.MostParts, Program(100))).StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await PartAsync(client, "2026.1230.204", 0, Program(InstallerStore.PartBytes + 1))).StatusCode);
    }

    [Fact]
    public async Task The_newest_three_are_kept_and_nothing_else_in_the_bucket_is_touched()
    {
        var bucket = Bucket;
        await bucket.TryAddAsync("database/2026-12-29.gz", new byte[] { 1 });
        using var app = App();
        using var client = app.CreateClient();
        foreach (var version in new[] { "2026.1230.900", "2026.1230.1015", "2027.105.9", "2027.1010.1" }) await UploadAsync(client, version, Program(100));
        Assert.Equal(["2027.1010.1", "2027.105.9", "2026.1230.1015"], await VersionsAsync(client));
        Assert.Empty(bucket.List("installers/2026.1230.900/"));
        Assert.True(bucket.Exists("database/2026-12-29.gz"));
    }

    [Fact]
    public async Task Without_a_bucket_the_page_says_so()
    {
        using var app = App(storage: false);
        using var client = app.CreateClient();
        Assert.False((await client.GetFromJsonAsync<InstallersResponse>("/ops/installers"))!.Available);
        var response = await PartAsync(client, "2026.1230.204", 0, Program(100));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("Backups", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
    }
}
