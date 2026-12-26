using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Client;
using CompanyPaisa.Ingestion.Sqlite;

namespace CompanyPaisa.Api.Tests;

/// <summary>Two PCs with the same schedule and one server that says whose turn it is.</summary>
public sealed class JobTurnsTests : IDisposable
{
    private static readonly DateTimeOffset Tonight = new(2026, 12, 29, 4, 30, 0, TimeSpan.Zero);
    private readonly string _folder = Directory.CreateTempSubdirectory("job-turns").FullName;
    private readonly Clock _clock = new();
    private readonly List<string> _log = [];

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private sealed class Clock : IClock { public DateTimeOffset UtcNow { get; set; } = Tonight; }
    private sealed class Paths(string folder) : IFilePathResolver { public string Resolve(string path) => Path.Combine(folder, path); }

    private SqliteLeases Server() => new(Microsoft.Extensions.Options.Options.Create(new IngestionOptions { DatabasePath = "live.db" }), new Paths(_folder), _clock);

    /// <summary>The line from one PC to the server.</summary>
    private sealed class Pc(string name, ILeases server) : IServerLeases
    {
        public volatile bool Offline;
        public int Asked, Failed;

        public Task<Lease> TakeLeaseAsync(string group, LeaseRequest request, CancellationToken ct = default)
        {
            Interlocked.Increment(ref Asked);
            return Offline ? throw Lost() : Task.FromResult(server.Take(group, name, request));
        }

        public Task ReleaseLeaseAsync(string group, LeaseRelease release, CancellationToken ct = default)
        {
            if (Offline) throw Lost();
            server.Release(group, name, release);
            return Task.CompletedTask;
        }

        private HttpRequestException Lost() { Interlocked.Increment(ref Failed); return new HttpRequestException("No connection."); }
    }

    private Task<string> Run(Pc pc, Func<CancellationToken, Task<string>> work, DateTimeOffset? due = null, string job = "daily-sec-feed", CancellationToken ct = default) =>
        new JobTurns(pc, new TurnTimes(TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(10), [TimeSpan.Zero]))
            .RunAsync("sec", job, due, work, line => { lock (_log) _log.Add(line); }, ct);

    private static async Task Until(Func<bool> condition)
    {
        for (var i = 0; !condition(); i++)
        {
            Assert.True(i < 3000, "Waited 30 seconds for nothing.");
            await Task.Delay(10);
        }
    }

    [Fact]
    public async Task One_pc_does_the_scheduled_run_and_the_other_skips_it()
    {
        Pc a = new("a", Server()), b = new("b", Server());
        var finish = new TaskCompletionSource<string>();
        var first = Run(a, _ => finish.Task, Tonight);
        var second = Run(b, _ => throw new InvalidOperationException("Ran twice."), Tonight);
        await Until(() => b.Asked > 2);
        Assert.False(second.IsCompleted);
        finish.SetResult("Published 5 changes.");

        Assert.Equal("Published 5 changes.", await first);
        Assert.Contains("a finished this run", await second);
        Assert.Single(_log, l => l == "a is running daily-sec-feed; waiting for it to finish.");
        // The next night is another run.
        Assert.Equal("ran", await Run(b, _ => Task.FromResult("ran"), Tonight.AddDays(1)));
    }

    [Fact]
    public async Task When_the_first_fails_the_other_does_it()
    {
        Pc a = new("a", Server()), b = new("b", Server());
        var finish = new TaskCompletionSource<string>();
        var first = Run(a, _ => finish.Task, Tonight);
        var second = Run(b, _ => Task.FromResult("ran on b"), Tonight);
        await Until(() => b.Asked > 1);
        finish.SetException(new InvalidOperationException("The SEC was away."));
        Assert.Equal("The SEC was away.", (await Assert.ThrowsAsync<InvalidOperationException>(() => first)).Message);
        Assert.Equal("ran on b", await second);
    }

    [Fact]
    public async Task A_run_a_person_started_waits_its_turn_but_is_never_skipped()
    {
        Pc a = new("a", Server()), b = new("b", Server());
        await Run(a, _ => Task.FromResult("ran"), Tonight);
        Assert.Equal("again", await Run(b, _ => Task.FromResult("again")));
        // And it doesn't stand in for the scheduled one: it may have been a trial.
        await Run(a, _ => Task.FromResult("by hand"), job: "import-salaries");
        Assert.Equal("scheduled", await Run(b, _ => Task.FromResult("scheduled"), Tonight, "import-salaries"));
    }

    [Fact]
    public async Task A_long_job_keeps_its_turn_and_a_short_break_in_the_line_does_not_matter()
    {
        Pc a = new("a", Server()), b = new("b", Server());
        Assert.Equal("done", await Run(a, async ct =>
        {
            for (var i = 0; i < 5; i++)
            {
                var asked = a.Asked;
                await Until(() => a.Asked > asked + 1);
                _clock.UtcNow += TimeSpan.FromMinutes(9);
                Assert.False(b.TakeLeaseAsync("sec", new LeaseRequest("b", "import-market", null), ct).Result.Granted);
            }
            a.Offline = true;
            await Until(() => a.Failed > 0);
            a.Offline = false;
            return "done";
        }));
        Assert.Contains(_log, l => l.StartsWith("Couldn't tell the server", StringComparison.Ordinal));
        Assert.True((await b.TakeLeaseAsync("sec", new LeaseRequest("b", "import-market", null))).Granted);
    }

    [Fact]
    public async Task A_pc_that_disappeared_loses_its_turn_and_stops_when_it_is_back()
    {
        Pc a = new("a", Server()), b = new("b", Server());
        var stopped = false;
        var started = new TaskCompletionSource();
        var first = Run(a, async ct =>
        {
            started.SetResult();
            try { await Task.Delay(Timeout.Infinite, ct); }
            catch (OperationCanceledException) { stopped = true; throw; }
            return "";
        }, Tonight);
        await started.Task;
        a.Offline = true;
        await Until(() => a.Failed > 0);
        _clock.UtcNow += TimeSpan.FromMinutes(11);

        Assert.Equal("ran on b", await Run(b, async _ =>
        {
            a.Offline = false;
            Assert.Contains("b is running daily-sec-feed now", (await Assert.ThrowsAsync<InvalidOperationException>(() => first)).Message);
            return "ran on b";
        }, Tonight));
        Assert.True(stopped);
    }

    [Fact]
    public async Task Cancelling_a_job_gives_the_turn_back_and_cancelling_the_wait_leaves_it_alone()
    {
        Pc a = new("a", Server()), b = new("b", Server());
        using CancellationTokenSource stopA = new(), stopB = new();
        var first = Run(a, async ct => { await Task.Delay(Timeout.Infinite, ct); return ""; }, Tonight, ct: stopA.Token);
        await Until(() => a.Asked > 1);
        var waiting = Run(b, _ => Task.FromResult(""), Tonight, ct: stopB.Token);
        await Until(() => b.Asked > 1);
        await stopB.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        Assert.False((await b.TakeLeaseAsync("sec", new LeaseRequest("b", "x", null))).Granted);

        await stopA.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        Assert.Equal("ran on b", await Run(b, _ => Task.FromResult("ran on b"), Tonight));
    }

    [Fact]
    public async Task Without_the_server_nothing_starts()
    {
        var a = new Pc("a", Server()) { Offline = true };
        await Assert.ThrowsAsync<HttpRequestException>(() => Run(a, _ => throw new InvalidOperationException("Started anyway."), Tonight));
        Assert.Equal(2, a.Asked);
    }

    [Fact]
    public void The_server_remembers_across_a_restart_and_an_older_result_changes_nothing()
    {
        Assert.True(Server().Take("sec", "a", new LeaseRequest("1", "feed", Tonight)).Granted);
        Assert.Equal((false, "a", "feed"), Server().Take("sec", "b", new LeaseRequest("2", "feed", Tonight)) is var busy ? (busy.Granted, busy.Worker, busy.Job) : default);
        Assert.True(Server().Take("other", "b", new LeaseRequest("2", "other", Tonight)).Granted);   // another kind of job

        Server().Release("sec", "b", new LeaseRelease("2", "feed", Tonight.AddDays(-1), true));   // not its turn: the result counts, the turn stays
        Assert.False(Server().Take("sec", "b", new LeaseRequest("2", "feed", Tonight)).Granted);
        Server().Release("sec", "a", new LeaseRelease("1", "feed", Tonight, true));
        Server().Release("sec", "b", new LeaseRelease("2", "feed", Tonight.AddDays(-1), true));
        Assert.Equal((true, "a"), Server().Take("sec", "b", new LeaseRequest("2", "feed", Tonight.ToOffset(TimeSpan.FromHours(-7)))) is var done ? (done.AlreadyDone, done.Worker) : default);
        Assert.True(Server().Take("sec", "b", new LeaseRequest("2", "feed", Tonight.AddMinutes(1))).Granted);
    }
}
