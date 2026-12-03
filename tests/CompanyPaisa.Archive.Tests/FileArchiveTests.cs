using System.Text;

namespace CompanyPaisa.Archive.Tests;

public sealed class FileArchiveTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
    private readonly TempFolder _folder = new();
    private readonly InMemoryBlobStore _blobs = new();
    private readonly SqliteArchiveCatalog _catalog;
    private readonly FileArchive _archive;

    public FileArchiveTests()
    {
        _catalog = new SqliteArchiveCatalog(Path.Combine(_folder.Path, "catalog.db"));
        _archive = new FileArchive(_blobs, _catalog, new FixedClock(Now));
    }

    public void Dispose()
    {
        _catalog.Dispose();
        _folder.Dispose();
    }

    private static readonly ArchiveKey Key = new("sec/cik/0000000001/filings/0000000001-25-000001/report.htm");
    private static byte[] Body(string s) => Encoding.UTF8.GetBytes(s);

    [Fact]
    public async Task Text_is_stored_compressed_and_read_back_as_sent()
    {
        var body = Body(new string('x', 10_000));
        var file = await _archive.StoreAsync(Key, body, "https://www.sec.gov/x");

        Assert.Equal(Key.Path + ".gz", file.StoredPath);
        Assert.True(file.StoredSize < file.Size / 10);
        Assert.Equal(body, await _archive.ReadAsync(Key));
    }

    [Fact]
    public async Task Records_source_checksum_and_time()
    {
        var file = await _archive.StoreAsync(Key, Body("<html/>"), "https://www.sec.gov/x");
        var recorded = _catalog.Find(Key)!;
        Assert.Equal("https://www.sec.gov/x", recorded.SourceUrl);
        Assert.Equal(FileArchive.Sha256(Body("<html/>")), recorded.Sha256);
        Assert.Equal(Now, recorded.FetchedUtc);
        Assert.Equal(file, recorded);
    }

    [Fact]
    public async Task Storing_the_same_bytes_again_changes_nothing()
    {
        var first = await _archive.StoreAsync(Key, Body("a"), "https://www.sec.gov/x");
        var second = await _archive.StoreAsync(Key, Body("a"), "https://www.sec.gov/x");
        Assert.Equal(first, second);
        Assert.Single(_catalog.Files());
    }

    [Fact]
    public async Task Different_bytes_under_an_archived_key_are_refused()
    {
        await _archive.StoreAsync(Key, Body("as filed"), "https://www.sec.gov/x");
        await Assert.ThrowsAsync<ArchiveConflictException>(() => _archive.StoreAsync(Key, Body("changed"), "https://www.sec.gov/x"));
        Assert.Equal(Body("as filed"), await _archive.ReadAsync(Key));
    }

    [Fact]
    public async Task Binary_files_are_stored_as_they_are()
    {
        var key = new ArchiveKey("sec/bulk/2026-12-02/companyfacts.zip");
        var file = await _archive.StoreAsync(key, [0x50, 0x4B, 3, 4], "https://www.sec.gov/z");
        Assert.Equal(key.Path, file.StoredPath);
    }

    [Fact]
    public async Task A_blob_that_rotted_is_caught_on_read_and_by_verify()
    {
        var file = await _archive.StoreAsync(Key, Body("original"), "https://www.sec.gov/x");
        _blobs.Corrupt(file.StoredPath, FileArchive.Gzip(Body("tampered")));

        await Assert.ThrowsAsync<ArchiveCorruptException>(() => _archive.ReadAsync(Key));
        var report = await _archive.VerifyAsync();
        Assert.False(report.Healthy);
        Assert.Equal([Key.Path], report.Corrupt);
    }

    [Fact]
    public async Task Verify_lists_blobs_the_catalog_does_not_know()
    {
        await _archive.StoreAsync(Key, Body("a"), "https://www.sec.gov/x");
        await _blobs.TryAddAsync("stray/file.txt", new byte[] { 1 });
        var report = await _archive.VerifyAsync();
        Assert.True(report.Healthy);
        Assert.Equal(["stray/file.txt"], report.Unrecorded);
    }

    [Fact]
    public async Task A_blob_written_before_a_crash_is_adopted_when_it_matches()
    {
        // The blob reached the disk but the catalog row didn't (the process died between the two).
        await _blobs.TryAddAsync(Key.Path + ".gz", FileArchive.Gzip(Body("same")));
        var file = await _archive.StoreAsync(Key, Body("same"), "https://www.sec.gov/x");
        Assert.Equal(Body("same"), await _archive.ReadAsync(Key));
        Assert.NotNull(_catalog.Find(file.Key));
    }

    [Fact]
    public async Task Unknown_keys_read_as_null() => Assert.Null(await _archive.ReadAsync(new ArchiveKey("nothing/here.json")));
}
