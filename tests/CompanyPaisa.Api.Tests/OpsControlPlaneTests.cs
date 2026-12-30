using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CompanyPaisa.Api.Ops;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CompanyPaisa.Api.Tests;

public sealed class OpsControlPlaneTests
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    private sealed class OpsFactory(string environmentName) : WebApplicationFactory<Program>
    {
        private readonly string _opsDb = Path.Combine(Path.GetTempPath(), $"cp-ops-test-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environmentName);
            builder.UseSetting("DataSource:Provider", "Excel");
            builder.UseSetting("DataSource:Excel:Path", "../../data/sample/companypaisa.sample.xlsx");
            builder.UseSetting("DataSource:Excel:ReloadOnChange", "false");
            builder.UseSetting("Geo:ZipTablePath", "../../data/reference/us-zip-centroids.sample.csv");
            builder.UseSetting("Analytics:Provider", "None");
            builder.UseSetting("Ops:Enabled", "true");
            builder.UseSetting("Ops:Host", "admin.companypaisa.com");
            builder.UseSetting("Ops:DbPath", _opsDb);
            if (environmentName == "Production")
                builder.UseSetting("Hosting:PublicOrigin", "https://companypaisa.com");
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            try { File.Delete(_opsDb); } catch { }
            try { File.Delete(_opsDb + "-wal"); } catch { }
            try { File.Delete(_opsDb + "-shm"); } catch { }
        }
    }

    [Fact]
    public async Task OpsEndpoints_Return404_OnPublicHost()
    {
        using var factory = new OpsFactory("Production");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var req = new HttpRequestMessage(HttpMethod.Get, "/ops/overview");
        req.Headers.Host = "companypaisa.com";
        using var res = await client.SendAsync(req);

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task OpsEndpoints_Return403_OnAdminHost_WithoutCloudflareJwt()
    {
        using var factory = new OpsFactory("Production");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var req = new HttpRequestMessage(HttpMethod.Get, "/ops/overview");
        req.Headers.Host = "admin.companypaisa.com";
        using var res = await client.SendAsync(req);

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task A_new_key_comes_with_a_connection_code_for_setup()
    {
        using var factory = new OpsFactory("Development");
        using var configured = factory.WithWebHostBuilder(b => b.UseSetting("Ops:WorkerAccess:ClientId", "cf-id").UseSetting("Ops:WorkerAccess:ClientSecret", "cf-secret"));
        using var client = configured.CreateClient();

        var response = await client.PostAsync("/ops/agents/new-pc/keys/rotate", null);
        var rotated = (await response.Content.ReadFromJsonAsync<RotateAgentKeyResponse>(JsonOpts))!;
        var code = CompanyPaisa.Ingestion.ConnectionCode.Parse(rotated.ConnectionCode!);
        Assert.Equal(("http://localhost", "new-pc", rotated.PlaintextKey, "cf-id", "cf-secret"), (code.Address, code.AgentId, code.SigningKey, code.AccessClientId, code.AccessClientSecret));
    }

    [Fact]
    public async Task AgentHeartbeat_HmacAuth_CatalogValidation_AndRunReporting_WorkEndToEnd()
    {
        using var factory = new OpsFactory("Development");
        using var client = factory.CreateClient();

        // 1. Rotate/create key for agent "zee-pc"
        var rotRes = await client.PostAsync("/ops/agents/zee-pc/keys/rotate", null);
        Assert.Equal(HttpStatusCode.OK, rotRes.StatusCode);
        var rotated = await rotRes.Content.ReadFromJsonAsync<RotateAgentKeyResponse>(JsonOpts);
        Assert.NotNull(rotated);
        Assert.False(string.IsNullOrWhiteSpace(rotated!.PlaintextKey));

        // 2. Send HMAC-signed heartbeat with job catalog
        var hbBody = JsonSerializer.Serialize(new AgentHeartbeatRequest(
            AgentId: "zee-pc",
            Name: "Zee's Workstation",
            Version: "1.0.0",
            HostName: "ZEE-PC",
            DiskFreeBytes: 250_000_000_000L,
            DiskTotalBytes: 1_000_000_000_000L,
            CatalogHash: "abc123",
            Jobs:
            [
                new OpsJobDefinition(
                    Id: "import-market",
                    Name: "Import Market Filings",
                    Description: "Imports filings for a single market",
                    ConcurrencyGroup: "sec",
                    DefaultSchedule: "0 3 1 * *",
                    NextRunUtc: DateTimeOffset.UtcNow.AddDays(5),
                    Paused: false,
                    TimeoutSeconds: 3600,
                    AllowedOptions: [new OpsJobOptionSpec("market", "Market", ["sec", "uk", "eu", "anz"], "sec")])
            ]), JsonOpts);

        var nonce1 = Guid.NewGuid().ToString("N");
        var hbRes = await SendSignedAsync(client, "/ops/agent/heartbeat", "zee-pc", rotated.PlaintextKey, hbBody, nonce1);
        Assert.Equal(HttpStatusCode.OK, hbRes.StatusCode);

        // 3. Replaying the exact same nonce is rejected (403)
        var replayRes = await SendSignedAsync(client, "/ops/agent/heartbeat", "zee-pc", rotated.PlaintextKey, hbBody, nonce1);
        Assert.Equal(HttpStatusCode.Forbidden, replayRes.StatusCode);

        // 4. Disallowed option value is rejected (400)
        var badCmdRes = await client.PostAsJsonAsync("/ops/commands", new QueueCommandRequest(
            AgentId: "zee-pc", Kind: "run_job", JobId: "import-market", TargetRunId: null,
            Options: new Dictionary<string, string> { ["market"] = "rm -rf /" }));
        Assert.Equal(HttpStatusCode.BadRequest, badCmdRes.StatusCode);

        // 5. Valid command is queued (201) and delivered on next heartbeat
        var goodCmdRes = await client.PostAsJsonAsync("/ops/commands", new QueueCommandRequest(
            AgentId: "zee-pc", Kind: "run_job", JobId: "import-market", TargetRunId: null,
            Options: new Dictionary<string, string> { ["market"] = "uk" }));
        Assert.Equal(HttpStatusCode.Created, goodCmdRes.StatusCode);

        var hbRes2 = await SendSignedAsync(client, "/ops/agent/heartbeat", "zee-pc", rotated.PlaintextKey, hbBody, Guid.NewGuid().ToString("N"));
        Assert.Equal(HttpStatusCode.OK, hbRes2.StatusCode);
        var hbPayload = await hbRes2.Content.ReadFromJsonAsync<AgentHeartbeatResponse>(JsonOpts);
        Assert.NotNull(hbPayload);
        Assert.Single(hbPayload!.Commands);
        Assert.Equal("import-market", hbPayload.Commands[0].JobId);

        // 6. Agent reports a run with log tail, visible in /ops/overview and /ops/runs/{id}
        var runBody = JsonSerializer.Serialize(new AgentRunReportRequest(
            RunId: "run_test_001",
            AgentId: "zee-pc",
            JobId: "import-market",
            JobName: "Import Market Filings",
            Status: "succeeded",
            Trigger: "manual",
            StartedUtc: DateTimeOffset.UtcNow.AddMinutes(-2),
            FinishedUtc: DateTimeOffset.UtcNow,
            ExitCode: 0,
            Summary: "Imported 612 UK companies with 0 errors.",
            WarningsCount: 0,
            CountsBefore: new OpsRunCounts(5690, 42000, 12000, 8000),
            CountsAfter: new OpsRunCounts(5693, 42120, 12015, 8010),
            LogTail: ["[00:01] Starting UK import", "[01:58] Validation passed: 0 errors"]), JsonOpts);
        var runRes = await SendSignedAsync(client, "/ops/agent/runs", "zee-pc", rotated.PlaintextKey, runBody, Guid.NewGuid().ToString("N"));
        Assert.Equal(HttpStatusCode.NoContent, runRes.StatusCode);

        var overview = await client.GetFromJsonAsync<OpsOverviewResponse>("/ops/overview", JsonOpts);
        Assert.NotNull(overview);
        Assert.Equal("healthy", overview!.OverallHealth);
        Assert.Single(overview.Agents);
        Assert.Single(overview.RecentRuns);
        Assert.Equal("run_test_001", overview.RecentRuns[0].RunId);
        Assert.True(overview.RecentAudit.Count >= 3);

        // 7. Data Confidence endpoint + worklist decision + alert acknowledge work cleanly
        var conf = await client.GetFromJsonAsync<OpsDataConfidenceResponse>("/ops/confidence", JsonOpts);
        Assert.NotNull(conf);
        var decRes = await client.PostAsJsonAsync("/ops/confidence/worklist/decide",
            new WorklistDecisionRequest("test-item-1", "verified_real", "Checked 10-K"));
        Assert.Equal(HttpStatusCode.OK, decRes.StatusCode);

        var ackRes = await client.PostAsync("/ops/alerts/agent_none/ack", null);
        Assert.Equal(HttpStatusCode.NoContent, ackRes.StatusCode);
    }

    private static Task<HttpResponseMessage> SendSignedAsync(
        HttpClient client, string path, string agentId, string secret, string body, string nonce)
    {
        var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var sig = OpsSecurity.ComputeAgentSignatureHex(secret, "POST", path, ts, nonce, body);
        var req = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        req.Headers.Add("X-Agent-Id", agentId);
        req.Headers.Add("X-Agent-Timestamp", ts);
        req.Headers.Add("X-Agent-Nonce", nonce);
        req.Headers.Add("X-Agent-Signature", sig);
        return client.SendAsync(req);
    }
}
