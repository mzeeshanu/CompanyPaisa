using System.IO.Compression;
using CompanyPaisa.Backups;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Archive.Tests;

public sealed class DatabaseBackupTests : IDisposable
{
    private readonly TempFolder _folder = new();
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 12, 24, 10, 0, 0, TimeSpan.Zero));
    private readonly BackupStatus _status = new();
    private readonly InMemoryBlobStore _store = new();
    private readonly string _path;
    private readonly SqliteConnection _live;

    public DatabaseBackupTests()
    {
        _path = Path.Combine(_folder.Path, "live.db");
        _live = new SqliteConnection($"Data Source={_path};Pooling=False");
        _live.Open();   // stays open and in WAL mode, as the site's own files do
        Run("PRAGMA journal_mode = WAL; CREATE TABLE facts (id INTEGER PRIMARY KEY, name TEXT); CREATE TABLE keys (secret TEXT); INSERT INTO facts (name) VALUES ('a'), ('b'); INSERT INTO keys VALUES ('top-secret-value')");
    }

    public void Dispose()
    {
        _live.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public async Task A_backup_opens_and_has_everything_but_the_secrets()
    {
        await Backup(_store).RunAsync();
        Assert.Equal(["main/2026-12-24.db.gz"], _store.List());
        var restored = await RestoreAsync("main/2026-12-24.db.gz");
        using (var db = new SqliteConnection($"Data Source={restored};Pooling=False"))
        {
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT (SELECT group_concat(name) FROM facts) || (SELECT count(*) FROM keys)";
            Assert.Equal("a,b0", cmd.ExecuteScalar());
        }
        Assert.DoesNotContain("top-secret-value", System.Text.Encoding.Latin1.GetString(await File.ReadAllBytesAsync(restored)));
        Assert.Equal((new DateOnly(2026, 12, 24), 1, null), (_status.States[0].Latest, _status.States[0].Count, _status.States[0].Error));
    }

    [Fact]
    public async Task One_a_day_after_the_nightly_update()
    {
        var backup = Backup(_store);
        await backup.RunAsync();
        await backup.RunAsync();
        _clock.Now = new(2026, 12, 25, 8, 59, 0, TimeSpan.Zero);
        await backup.RunAsync();
        Assert.Single(_store.List());
        _clock.Now = _clock.Now.AddMinutes(1);
        await backup.RunAsync();
        Assert.Equal(["main/2026-12-24.db.gz", "main/2026-12-25.db.gz"], _store.List());
    }

    [Fact]
    public async Task A_backup_that_reads_back_wrong_is_removed_reported_and_made_again()
    {
        var store = new RottenStore(_store) { Rotten = true };
        var backup = Backup(store);
        _store.TryAddAsync("main/2026-12-23.db.gz", new byte[] { 1 }).Wait();
        await backup.RunAsync();
        Assert.Equal(["main/2026-12-23.db.gz"], _store.List());
        Assert.NotNull(_status.States[0].Error);
        Assert.Equal(new DateOnly(2026, 12, 23), _status.States[0].Latest);
        store.Rotten = false;
        await backup.RunAsync();
        Assert.Null(_status.States[0].Error);
        Assert.Equal(new DateOnly(2026, 12, 24), _status.States[0].Latest);
    }

    [Fact]
    public async Task Only_our_own_old_backups_are_removed()
    {
        for (var day = new DateOnly(2026, 12, 1); day < new DateOnly(2026, 12, 24); day = day.AddDays(1)) await _store.TryAddAsync($"main/{day:yyyy-MM-dd}.db.gz", new byte[] { 1 });
        await _store.TryAddAsync("main/keep-this.db.gz", new byte[] { 1 });
        await _store.TryAddAsync("other/2020-01-01.db.gz", new byte[] { 1 });
        await Backup(_store).RunAsync();
        Assert.Equal(["main/2026-12-06.db.gz", "main/2026-12-13.db.gz", "main/2026-12-18.db.gz", "main/2026-12-19.db.gz", "main/2026-12-20.db.gz", "main/2026-12-21.db.gz",
            "main/2026-12-22.db.gz", "main/2026-12-23.db.gz", "main/2026-12-24.db.gz", "main/keep-this.db.gz", "other/2020-01-01.db.gz"], _store.List());
    }

    [Fact]
    public async Task An_empty_disk_gets_the_newest_backup_that_opens()
    {
        await Backup(_store).RunAsync();
        await _store.TryAddAsync("main/2026-12-25.db.gz", new byte[] { 1 });   // damaged
        var lost = Path.Combine(_folder.Path, "new", "volume", "live.db");
        var restore = Restore(new BackupSource("main", lost, RestoreWhenMissing: true), new BackupSource("none", lost + ".none", RestoreWhenMissing: true),
            new BackupSource("main", lost + ".not-asked"));
        await restore.RunAsync();
        Assert.Equal([lost], Directory.GetFiles(Path.GetDirectoryName(lost)!));
        using (var db = new SqliteConnection($"Data Source={lost};Pooling=False"))
        {
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT group_concat(name) FROM facts";
            Assert.Equal("a,b", cmd.ExecuteScalar());
        }
        await File.WriteAllTextAsync(lost, "mine");
        await restore.RunAsync();
        Assert.Equal("mine", await File.ReadAllTextAsync(lost));
    }

    [Fact]
    public async Task It_doesnt_start_empty_when_every_backup_is_damaged()
    {
        await _store.TryAddAsync("main/2026-12-25.db.gz", new byte[] { 1 });
        var lost = Path.Combine(_folder.Path, "volume", "live.db");
        await Assert.ThrowsAsync<InvalidDataException>(() => Restore(new BackupSource("main", lost, RestoreWhenMissing: true)).RunAsync());
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(lost)!));
    }

    private DatabaseRestore Restore(params BackupSource[] sources) => new(_store, sources, NullLogger<DatabaseRestore>.Instance);

    [Fact]
    public void Kept_over_a_year_seven_days_four_weeks_six_months()
    {
        // Day by day, as it really goes: what was removed can't come back.
        IReadOnlySet<DateOnly> kept = new HashSet<DateOnly>();
        for (var day = new DateOnly(2026, 1, 1); day <= new DateOnly(2026, 12, 24); day = day.AddDays(1)) kept = BackupRetention.Keep([.. kept, day], new BackupOptions());
        Assert.Equal(["2026-07-31", "2026-08-31", "2026-09-30", "2026-10-31", "2026-11-30", "2026-12-06", "2026-12-13", "2026-12-18", "2026-12-19", "2026-12-20", "2026-12-21",
            "2026-12-22", "2026-12-23", "2026-12-24"], kept.Order().Select(d => d.ToString("yyyy-MM-dd")));
    }

    private DatabaseBackup Backup(IDeletableBlobStore store) => new(store,
        [new BackupSource("main", _path, "DELETE FROM keys"), new BackupSource("missing", Path.Combine(_folder.Path, "none.db"))],
        Options.Create(new BackupOptions()), _status, _clock, NullLogger<DatabaseBackup>.Instance);

    private async Task<string> RestoreAsync(string name)
    {
        var path = Path.Combine(_folder.Path, "restored.db");
        await using var zip = new GZipStream(new MemoryStream((await _store.ReadAsync(name))!), CompressionMode.Decompress);
        await using var file = File.Create(path);
        await zip.CopyToAsync(file);
        return path;
    }

    private void Run(string sql)
    {
        using var cmd = _live.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    /// <summary>Gives back only half of what was stored.</summary>
    private sealed class RottenStore(IDeletableBlobStore inner) : IDeletableBlobStore
    {
        public bool Rotten { get; set; }
        public Task<bool> TryAddAsync(string path, ReadOnlyMemory<byte> content, CancellationToken ct = default) => inner.TryAddAsync(path, content, ct);
        public async Task<byte[]?> ReadAsync(string path, CancellationToken ct = default) => await inner.ReadAsync(path, ct) is { } b ? Rotten ? b[..(b.Length / 2)] : b : null;
        public bool Exists(string path) => inner.Exists(path);
        public IEnumerable<string> List(string prefix = "") => inner.List(prefix);
        public Task DeleteAsync(string path, CancellationToken ct = default) => inner.DeleteAsync(path, ct);
    }
}
