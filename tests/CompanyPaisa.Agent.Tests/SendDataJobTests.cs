using System.Diagnostics;
using CompanyPaisa.Ingestion;

namespace CompanyPaisa.Agent.Tests;

public sealed class SendDataJobTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("send-data").FullName;

    public void Dispose()
    {
        foreach (var file in Directory.EnumerateFiles(_folder, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);   // git's are read-only
        Directory.Delete(_folder, recursive: true);
    }

    private sealed class Publisher(int changes) : IDataSetPublisher
    {
        public byte[]? Sent { get; private set; }

        public async Task<PublishResult> PublishAsync(string database, string job, Action<string> log, CancellationToken ct = default)
        {
            Sent = await File.ReadAllBytesAsync(database, ct);
            return new PublishResult("7-abc", changes, new Dictionary<string, TableCounts>());
        }
    }

    private string Git(string folder, params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in (string[])["-c", "user.name=test", "-c", "user.email=test@example.invalid", .. arguments]) start.ArgumentList.Add(a);
        using var git = Process.Start(start)!;
        var text = git.StandardOutput.ReadToEnd();
        var errors = git.StandardError.ReadToEnd();
        git.WaitForExit();
        Assert.True(git.ExitCode == 0, errors);
        return text;
    }

    [Fact]
    public async Task Sends_the_database_on_main_byte_for_byte_whatever_the_working_folder_holds()
    {
        // Bytes git or a text conversion would damage: line ends, zeros, invalid UTF-8.
        byte[] older = [1, 2, 3], published = [.. Enumerable.Range(0, 70_000).Select(i => (byte)(i % 7 == 0 ? 13 : i % 7 == 1 ? 10 : i))];
        string origin = Path.Combine(_folder, "origin.git"), other = Path.Combine(_folder, "other"), mine = Path.Combine(_folder, "mine");
        Git(_folder, "init", "--quiet", "--bare", "--initial-branch=main", origin);
        Git(_folder, "clone", "--quiet", origin, other);
        void Commit(byte[] database)
        {
            Directory.CreateDirectory(Path.Combine(other, "data"));
            File.WriteAllBytes(Path.Combine(other, "data", "companypaisa.db"), database);
            Git(other, "add", ".");
            Git(other, "commit", "--quiet", "-m", "data");
            Git(other, "push", "--quiet", "origin", "HEAD:main");
        }
        Commit(older);
        Git(_folder, "clone", "--quiet", origin, mine);
        Commit(published);   // main moved on after this PC last looked
        await File.WriteAllBytesAsync(Path.Combine(mine, "data", "companypaisa.db"), [9]);

        var (publisher, files, log) = (new Publisher(1234), new NoFiles(), new List<string>());
        var summary = await new SendDataJob(publisher, files).RunAsync(mine, log.Add, CancellationToken.None);

        Assert.Equal(published, publisher.Sent);
        Assert.Contains("1,234 changes", summary);
        Assert.Contains("7-abc", summary);
        Assert.Contains("commit ", log[0]);
        // What is on this PC only goes along; made here, so its version counts.
        var (names, mineCounts) = Assert.Single(files.Saved);
        Assert.Equal(["annual-reports", "job-ads"], names);
        Assert.True(mineCounts);
        Assert.Equal([9], await File.ReadAllBytesAsync(Path.Combine(mine, "data", "companypaisa.db")));
        Assert.Contains("the same", await new SendDataJob(new Publisher(0), new NoFiles()).RunAsync(mine, log.Add, CancellationToken.None));
    }

    [Fact]
    public async Task Says_why_when_git_fails()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => new SendDataJob(new Publisher(0), new NoFiles()).RunAsync(_folder, _ => { }, CancellationToken.None));
        Assert.StartsWith("git fetch failed", error.Message);
    }
}
