using System.Text;

namespace CompanyPaisa.Archive.Tests;

/// <summary>What every <see cref="IBlobStore"/> adapter must do. A new adapter (an object store later) gets a subclass
/// and must pass all of these before it can hold the archive.</summary>
public abstract class BlobStoreContractTests
{
    protected abstract IBlobStore Store { get; }

    [Fact]
    public async Task Stores_and_reads_back_the_same_bytes()
    {
        Assert.True(await Store.TryAddAsync("sec/a/b.json", "hello"u8.ToArray()));
        Assert.Equal("hello", Encoding.UTF8.GetString((await Store.ReadAsync("sec/a/b.json"))!));
        Assert.True(Store.Exists("sec/a/b.json"));
    }

    [Fact]
    public async Task Never_overwrites_what_is_stored()
    {
        await Store.TryAddAsync("x/file.txt", "first"u8.ToArray());
        Assert.False(await Store.TryAddAsync("x/file.txt", "second"u8.ToArray()));
        Assert.Equal("first", Encoding.UTF8.GetString((await Store.ReadAsync("x/file.txt"))!));
    }

    [Fact]
    public async Task A_missing_blob_reads_as_null()
    {
        Assert.Null(await Store.ReadAsync("nothing/here.json"));
        Assert.False(Store.Exists("nothing/here.json"));
    }

    [Fact]
    public async Task Lists_by_prefix()
    {
        await Store.TryAddAsync("sec/cik/1/a.json", new byte[] { 1 });
        await Store.TryAddAsync("sec/cik/2/b.json", new byte[] { 2 });
        await Store.TryAddAsync("uk/c.json", new byte[] { 3 });
        Assert.Equal(["sec/cik/1/a.json", "sec/cik/2/b.json"], Store.List("sec/").Order().ToArray());
    }

    [Theory]
    [InlineData("../outside.txt")]
    [InlineData("sec/../../outside.txt")]
    [InlineData("C:/Windows/x.txt")]
    [InlineData("/etc/passwd")]
    [InlineData("sec\\evil.txt")]
    public async Task Refuses_paths_that_leave_the_archive(string path) =>
        await Assert.ThrowsAsync<ArgumentException>(() => Store.TryAddAsync(path, new byte[] { 1 }));

    [Fact]
    public async Task Concurrent_writers_of_one_key_leave_exactly_one_version()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 16).Select(i => Store.TryAddAsync("race/one.bin", new byte[] { (byte)i })));
        Assert.Single(results, r => r);
        Assert.Single((await Store.ReadAsync("race/one.bin"))!);
        Assert.Equal(["race/one.bin"], Store.List("race/").ToArray());
    }
}

public sealed class LocalDiskBlobStoreTests : BlobStoreContractTests, IDisposable
{
    private readonly TempFolder _folder = new();
    public LocalDiskBlobStoreTests() => Store = new LocalDiskBlobStore(_folder.Path);
    protected override IBlobStore Store { get; }
    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task Files_sit_where_the_key_says_so_the_archive_can_be_browsed()
    {
        await Store.TryAddAsync("sec/cik/0000320193/filings/0000320193-25-000079/index.json", "{}"u8.ToArray());
        Assert.True(File.Exists(Path.Combine(_folder.Path, "sec", "cik", "0000320193", "filings", "0000320193-25-000079", "index.json")));
    }

    [Fact]
    public async Task Leaves_no_partial_files_behind()
    {
        await Store.TryAddAsync("a/b.txt", new byte[] { 1, 2, 3 });
        Assert.DoesNotContain(Directory.EnumerateFiles(_folder.Path, "*", SearchOption.AllDirectories), f => f.Contains(".partial-"));
    }
}

public sealed class InMemoryBlobStoreTests : BlobStoreContractTests
{
    protected override IBlobStore Store { get; } = new InMemoryBlobStore();
}
