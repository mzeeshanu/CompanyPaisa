using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Client;

namespace CompanyPaisa.Agent.Tests;

/// <summary>CP-20: getting the published data into a checkout, and publishing a change made there by hand.</summary>
public sealed class LocalDataTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("local-data").FullName;
    private readonly List<string> _log = [], _checks = [];
    private readonly Server _server = new();
    private int _exitCode;

    public LocalDataTests() => File.WriteAllText(Path.Combine(_folder, "CompanyPaisa.slnx"), "");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Database => Path.Combine(_folder, "data", "companypaisa.db");

    private Task<int> Run(string command, bool publishes = true) =>
        new LocalData(_server, _server, _server, publishes, (check, folder, _, _, _) =>
        {
            Assert.Equal(_folder, folder);
            _checks.Add(string.Join(' ', check.Arguments.TakeLast(2)));
            return Task.FromResult(_exitCode);
        }).RunAsync([.. command.Split(' '), "--folder", _folder], _log.Add, CancellationToken.None);

    private sealed class Server : IPublishedData, IWorkerFiles, IJobTurns
    {
        public string Text = "published";
        public int Revision = 1, Turns;
        public readonly List<string> Fetched = [], Saved = [];

        public async Task<string> DownloadAsync(string database, Action<string> log, CancellationToken ct = default)
        {
            await File.WriteAllTextAsync(database, Text, ct);
            return $"r{Revision}";
        }

        public async Task<PublishResult> PublishAsync(string database, string basedOn, string job, Action<string> log, CancellationToken ct = default)
        {
            Assert.Equal("by-hand", job);
            if (basedOn != $"r{Revision}") throw new BatchRefusedException(RefusalCode.StaleRevision, "The data moved on.");
            var text = await File.ReadAllTextAsync(database, ct);
            var changes = text == Text ? 0 : 1;
            (Text, Revision) = (text, Revision + changes);
            return new PublishResult($"r{Revision}", changes, new Dictionary<string, TableCounts>());
        }

        public Task<PublishResult> PublishAsync(string database, string job, Action<string> log, CancellationToken ct = default) => throw new NotSupportedException();

        public Task FetchAsync(IReadOnlyList<WorkerFile> files, Action<string> log, CancellationToken ct = default) { Fetched.AddRange(files.Select(f => f.Name)); return Task.CompletedTask; }
        public Task SaveAsync(IReadOnlyList<WorkerFile> files, Action<string> log, bool thisPcIsRight = false, CancellationToken ct = default) { Saved.AddRange(files.Select(f => f.Name)); return Task.CompletedTask; }

        public Task<string> RunAsync(string group, string job, DateTimeOffset? due, Func<CancellationToken, Task<string>> work, Action<string> log, CancellationToken ct = default)
        {
            Assert.Equal(("sec", "by-hand", null), (group, job, due));
            Turns++;
            return work(ct);
        }
    }

    [Fact]
    public async Task A_change_made_by_hand_is_checked_and_published()
    {
        Assert.Equal(0, await Run("get"));
        File.AppendAllText(Database, "+corrected");
        Assert.Equal(0, await Run("publish"));
        Assert.Equal(("published+corrected", 1), (_server.Text, _server.Turns));
        Assert.Equal(["--validate --strict"], _checks);

        // What was published is where the next change starts from.
        File.AppendAllText(Database, "+again");
        Assert.Equal(0, await Run("publish"));
        Assert.Equal("published+corrected+again", _server.Text);
        Assert.Equal(0, await Run("get"));
        Assert.Empty(_server.Fetched.Concat(_server.Saved));
    }

    [Fact]
    public async Task Errors_and_newer_data_stop_it()
    {
        await Run("get");
        File.AppendAllText(Database, "+wrong");
        _exitCode = 1;
        Assert.Equal(1, await Run("publish"));
        Assert.Equal("published", _server.Text);

        _exitCode = 0;
        (_server.Text, _server.Revision) = ("tonight's", 2);
        Assert.Equal(1, await Run("publish"));
        Assert.Contains(_log, l => l.Contains("moved on"));
        Assert.Equal("tonight's", _server.Text);
    }

    [Fact]
    public async Task Work_that_isnt_published_isnt_overwritten_unasked()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Database)!);
        File.WriteAllText(Database, "from somewhere");
        Assert.Equal(1, await Run("get"));
        Assert.Equal(1, await Run("publish"));   // nobody knows what it was made from
        Assert.Equal("from somewhere", File.ReadAllText(Database));
        Assert.Equal(0, await Run("get --overwrite"));
        Assert.Equal("published", File.ReadAllText(Database));

        File.AppendAllText(Database, "+mine");
        Assert.Equal(1, await Run("get"));
        Assert.Equal("published+mine", File.ReadAllText(Database));
    }

    [Fact]
    public async Task Not_while_the_jobs_publish_through_git()
    {
        await Run("get", publishes: false);
        File.AppendAllText(Database, "+mine");
        Assert.Equal(1, await Run("publish", publishes: false));
        Assert.Equal("published", _server.Text);
        Assert.Empty(_checks);
    }

    [Fact]
    public async Task The_lists_come_and_go_only_when_asked()
    {
        await Run("get --files");
        await Run("publish --files");
        Assert.Contains("company-sites.csv", _server.Fetched);
        Assert.Contains("import-report-pk.md", _server.Saved);
        Assert.Equal(2, await Run("remove"));
    }
}
