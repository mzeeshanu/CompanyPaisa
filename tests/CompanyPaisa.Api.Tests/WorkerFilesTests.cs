using System.IO.Compression;
using System.Security.Cryptography;
using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Client;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Api.Tests;

/// <summary>Two PCs and one server: each has the other's files before a job, and nothing that can't be remade is lost.</summary>
public sealed class WorkerFilesTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("worker-files").FullName;
    private readonly Server _server = new();
    private readonly List<string> _log = [];

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private sealed class Server : IServerFiles
    {
        public readonly Dictionary<string, (StoredFile File, byte[] Bytes)> Stored = [];
        public string? Unreachable;
        public int Downloads, Uploads;

        public Task<IReadOnlyList<StoredFile>> ListFilesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<StoredFile>>([.. Stored.Values.Select(s => s.File)]);

        public async Task<string> DownloadFileAsync(string name, string path, CancellationToken ct = default)
        {
            Downloads++;
            await File.WriteAllBytesAsync(path, Stored[name].Bytes, ct);
            return Stored[name].File.Version;
        }

        public async Task<StoredFile> SendFileAsync(string name, string path, string? replaces, CancellationToken ct = default)
        {
            Uploads++;
            if (name == Unreachable) throw new HttpRequestException("No connection.");
            if (Stored.GetValueOrDefault(name).File?.Version != replaces) throw new BatchRefusedException(RefusalCode.StaleRevision, "changed since");
            var bytes = await File.ReadAllBytesAsync(path, ct);
            var file = new StoredFile(name, Convert.ToHexStringLower(SHA256.HashData(bytes)), bytes.Length, "pc", DateTimeOffset.UnixEpoch);
            Stored[name] = (file, bytes);
            return file;
        }
    }

    private WorkerFiles Pc(string name) => new(_server, new PublisherSettings(Path.Combine(_folder, name, "state"), "1.0", []));
    private string At(string pc, string path) => Path.Combine(_folder, pc, path);
    private WorkerFile[] Files(string pc) => [new("list.csv", At(pc, "data/list.csv")), new("history", At(pc, "data/history.txt"), CantBeRemade: true), new("reports", At(pc, "data/reports"), IsFolder: true)];

    private void Write(string pc, string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(At(pc, path))!);
        File.WriteAllText(At(pc, path), text);
    }

    private string Read(string pc, string path) => File.ReadAllText(At(pc, path));
    private Task Fetch(string pc) => Pc(pc).FetchAsync(Files(pc), _log.Add);
    private Task Save(string pc, bool thisPcIsRight = false) => Pc(pc).SaveAsync(Files(pc), _log.Add, thisPcIsRight);

    private async Task BothHaveTheFirstVersion()
    {
        Write("a", "data/list.csv", "list 1");
        Write("a", "data/history.txt", "history 1");
        Write("a", "data/reports/A.json", "A 1");
        Write("a", "data/reports/B.json", "B 1");
        await Fetch("a");
        await Save("a");
        await Fetch("b");
    }

    [Fact]
    public async Task An_empty_pc_gets_everything_and_only_changes_travel()
    {
        await BothHaveTheFirstVersion();
        Assert.Equal(("list 1", "history 1", "A 1", "B 1"), (Read("b", "data/list.csv"), Read("b", "data/history.txt"), Read("b", "data/reports/A.json"), Read("b", "data/reports/B.json")));
        Assert.Equal((3, 3), (_server.Uploads, _server.Downloads));
        foreach (var pc in new[] { "a", "b" }) { await Fetch(pc); await Save(pc); }
        Assert.Equal((3, 3), (_server.Uploads, _server.Downloads));

        Write("b", "data/list.csv", "list 2");
        File.Delete(At("b", "data/reports/A.json"));
        Write("b", "data/reports/C.json", "C 1");
        await Save("b");
        Assert.Equal(5, _server.Uploads);
        await Fetch("a");
        Assert.Equal("list 2", Read("a", "data/list.csv"));
        Assert.Equal(["B.json", "C.json"], Directory.GetFiles(At("a", "data/reports")).Select(Path.GetFileName).Order());
        Assert.False(Directory.Exists(At("a", "state/set-aside")));
        Assert.Empty(Directory.GetDirectories(At("a", "state")));
    }

    [Fact]
    public async Task What_a_failed_job_left_is_dropped_except_what_cant_be_remade()
    {
        await BothHaveTheFirstVersion();
        Write("b", "data/list.csv", "half a list");
        Write("b", "data/history.txt", "history 1 and today's");
        await Fetch("b");
        Assert.Equal(("list 1", "history 1 and today's"), (Read("b", "data/list.csv"), Read("b", "data/history.txt")));
        await Save("b");
        await Fetch("a");
        Assert.Equal("history 1 and today's", Read("a", "data/history.txt"));
    }

    [Fact]
    public async Task What_a_finished_job_couldnt_send_goes_after_the_next_one_and_doesnt_stop_the_others()
    {
        await BothHaveTheFirstVersion();
        Write("b", "data/list.csv", "list 2");
        Write("b", "data/history.txt", "history 2");
        _server.Unreachable = "list.csv";
        Assert.Contains("list.csv", (await Assert.ThrowsAsync<InvalidOperationException>(() => Save("b"))).Message);
        _server.Unreachable = null;

        await Fetch("b");
        Assert.Equal("list 2", Read("b", "data/list.csv"));
        await Save("b");
        await Fetch("a");
        Assert.Equal(("list 2", "history 2"), (Read("a", "data/list.csv"), Read("a", "data/history.txt")));
    }

    [Fact]
    public async Task When_both_changed_the_servers_is_used_and_this_pcs_history_is_set_aside()
    {
        await BothHaveTheFirstVersion();
        Write("a", "data/history.txt", "history by a");
        await Save("a");
        Write("b", "data/history.txt", "history by b");
        await Assert.ThrowsAsync<InvalidOperationException>(() => Save("b"));   // it hadn't seen a's
        Assert.Equal("history by b", Read("b", "data/history.txt"));

        await Fetch("b");
        Assert.Equal("history by a", Read("b", "data/history.txt"));
        using var zip = new StreamReader(new GZipStream(File.OpenRead(Assert.Single(Directory.GetFiles(At("b", "state/set-aside")))), CompressionMode.Decompress));
        Assert.Equal("history by b", await zip.ReadToEndAsync());
    }

    [Fact]
    public async Task The_pc_that_makes_them_sends_its_own_and_nothing_it_doesnt_have()
    {
        await BothHaveTheFirstVersion();
        Write("b", "data/list.csv", "list by b");
        await Save("b");
        File.Delete(At("a", "data/history.txt"));
        Write("a", "data/list.csv", "list by a");
        await Save("a", thisPcIsRight: true);
        await Fetch("b");
        Assert.Equal(("list by a", "history 1"), (Read("b", "data/list.csv"), Read("b", "data/history.txt")));
    }

    [Fact]
    public async Task A_lost_list_of_versions_or_the_same_file_made_twice_loses_nothing()
    {
        await BothHaveTheFirstVersion();
        File.WriteAllText(At("b", "state/files.json"), "damaged");
        await Fetch("b");
        await Save("b");
        Assert.Equal(3, _server.Uploads);
        Assert.False(Directory.Exists(At("b", "state/set-aside")));
    }

    [Fact]
    public async Task A_database_being_written_to_is_sent_as_it_was_between_changes()
    {
        var path = At("a", "data/ads.db");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var db = new SqliteConnection($"Data Source={path};Pooling=False");
        db.Open();
        void Run(string sql) { using var cmd = db.CreateCommand(); cmd.CommandText = sql; cmd.ExecuteNonQuery(); }
        Run("CREATE TABLE ads (id INTEGER); INSERT INTO ads VALUES (1); BEGIN IMMEDIATE; INSERT INTO ads VALUES (2)");
        var saving = Task.Run(() => Pc("a").SaveAsync([new("ads", path)], _log.Add));
        await Task.Delay(300);
        Assert.False(saving.IsCompleted);   // waits for the change to finish
        Run("COMMIT");
        await saving;
        db.Close();
        await Pc("b").FetchAsync([new("ads", At("b", "ads.db"))], _log.Add);
        Assert.Equal(await File.ReadAllBytesAsync(path), await File.ReadAllBytesAsync(At("b", "ads.db")));
    }

    [Theory]
    [InlineData("../outside.json")]
    [InlineData("C:outside.json")]
    [InlineData("sub/inside.json")]
    public async Task A_folder_cant_write_outside_itself(string entry)
    {
        using var bytes = new MemoryStream();
        using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true)) using (zip.CreateEntry(entry).Open()) { }
        _server.Stored["reports"] = (new StoredFile("reports", "v", 1, "pc", DateTimeOffset.UnixEpoch), bytes.ToArray());
        await Assert.ThrowsAsync<InvalidDataException>(() => Fetch("b"));
        Assert.False(Directory.Exists(At("b", "data")));
    }
}
