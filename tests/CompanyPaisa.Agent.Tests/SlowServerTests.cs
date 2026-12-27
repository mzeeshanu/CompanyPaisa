using System.Net;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Agent.Tests;

/// <summary>A console that doesn't answer in time must not end the agent's check-ins or a job (CP-181).</summary>
public sealed class SlowServerTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("slow-server").FullName;
    private readonly Console _console = new();
    private readonly IOptions<AgentOptions> _options;
    private readonly AgentStore _store;
    private readonly ControlPlaneClient _client;

    public SlowServerTests()
    {
        _options = Options.Create(new AgentOptions
        {
            ControlPlaneUrl = "http://console.test", SigningKey = "test", DataFolder = _folder, DbPath = Path.Combine(_folder, "agent.db"),
            HeartbeatIntervalSeconds = 5, EnableScheduler = false
        });
        _store = new AgentStore(_options);
        _client = new ControlPlaneClient(_console, _options, NullLogger<ControlPlaneClient>.Instance);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>Lets the first calls run into the client's time limit, then answers.</summary>
    private sealed class Console : HttpMessageHandler, IHttpClientFactory
    {
        public int Unanswered = int.MaxValue;
        private int _calls;
        public readonly TaskCompletionSource Answered = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false) { Timeout = TimeSpan.FromMilliseconds(100) };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (Interlocked.Increment(ref _calls) <= Unanswered) await Task.Delay(Timeout.Infinite, ct);
            Answered.TrySetResult();
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"serverUtc":"2026-12-26T00:00:00Z","commands":[]}""") };
        }
    }

    private JobRunner Runner() => new(_options, _store, _client, NullLogger<JobRunner>.Instance);

    [Fact]
    public async Task The_agent_checks_in_again_after_an_answer_that_never_came()
    {
        _console.Unanswered = 1;
        using var worker = new AgentWorker(_options, new JobCatalog([]), _store, Runner(), _client, NullLogger<AgentWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);
        await _console.Answered.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await worker.StopAsync(CancellationToken.None);
        Assert.True(worker.ExecuteTask!.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task A_job_finishes_although_none_of_its_reports_arrive()
    {
        var job = new CatalogJob { Id = "job", Name = "Job", Description = "", ConcurrencyGroup = "test", BuiltInAction = (_, _) => Task.FromResult("Did its work.") };
        var runner = Runner();
        Assert.True(runner.TryStart(job, new Dictionary<string, string>(), "manual", CancellationToken.None).Started);
        for (var i = 0; runner.IsJobRunning("job"); i++)
        {
            Assert.True(i < 600, "Still running after 30 seconds.");
            await Task.Delay(50);
        }
        using var db = new SqliteConnection($"Data Source={_options.Value.DbPath};Pooling=False");
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT status || ': ' || summary FROM agent_runs";
        Assert.Equal("succeeded: Did its work.", cmd.ExecuteScalar());
    }

    [Fact]
    public async Task Stopping_the_agent_still_stops_a_call_at_once()
    {
        using var stop = new CancellationTokenSource();
        await stop.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _client.SendHeartbeatAsync(new { }, stop.Token));
    }
}
