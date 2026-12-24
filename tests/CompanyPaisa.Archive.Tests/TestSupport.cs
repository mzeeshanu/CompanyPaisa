using System.Collections.Concurrent;
using System.Text;
using CompanyPaisa.Archive;
using CompanyPaisa.Archive.Sec;

namespace CompanyPaisa.Archive.Tests;

/// <summary>A folder under the temp directory, deleted after the test.</summary>
public sealed class TempFolder : IDisposable
{
    public TempFolder() => Directory.CreateDirectory(Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "cp-archive-" + Guid.NewGuid().ToString("N")));
    public string Path { get; }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(Path, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}

/// <summary>A clock the test sets.</summary>
public sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>Blobs in memory: the second adapter the contract tests run against.</summary>
public sealed class InMemoryBlobStore : IDeletableBlobStore
{
    private readonly ConcurrentDictionary<string, byte[]> _blobs = new(StringComparer.Ordinal);

    public Task<bool> TryAddAsync(string path, ReadOnlyMemory<byte> content, CancellationToken ct = default)
    {
        _ = new ArchiveKey(path);
        return Task.FromResult(_blobs.TryAdd(path, content.ToArray()));
    }

    public Task<byte[]?> ReadAsync(string path, CancellationToken ct = default) =>
        Task.FromResult(_blobs.TryGetValue(path, out var b) ? b.ToArray() : null);

    public bool Exists(string path) => _blobs.ContainsKey(path);
    public IEnumerable<string> List(string prefix = "") => _blobs.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).Order();

    public Task DeleteAsync(string path, CancellationToken ct = default)
    {
        _blobs.TryRemove(path, out _);
        return Task.CompletedTask;
    }

    /// <summary>Simulates disk rot: replaces a blob's bytes behind the store's back.</summary>
    public void Corrupt(string path, byte[] bytes) => _blobs[path] = bytes;
}

/// <summary>The SEC, offline: answers from a table of URL → bytes and counts what was asked.</summary>
public sealed class FakeSecFetcher : ISecFetcher
{
    private readonly Dictionary<string, byte[]> _responses = new(StringComparer.Ordinal);
    private int _requests;

    public HashSet<string> Failing { get; } = new(StringComparer.Ordinal);
    public List<string> Asked { get; } = [];
    public int Requests => _requests;

    public FakeSecFetcher Serve(Uri url, string body) { _responses[url.ToString()] = Encoding.UTF8.GetBytes(body); return this; }
    public FakeSecFetcher Serve(Uri url, byte[] body) { _responses[url.ToString()] = body; return this; }
    public FakeSecFetcher Unserve(Uri url) { _responses.Remove(url.ToString()); return this; }

    public Task<byte[]?> GetAsync(Uri url, CancellationToken ct = default)
    {
        Interlocked.Increment(ref _requests);
        lock (Asked) Asked.Add(url.ToString());
        if (Failing.Contains(url.ToString())) throw new HttpRequestException($"simulated failure for {url}");
        return Task.FromResult(_responses.TryGetValue(url.ToString(), out var b) ? b : null);
    }
}

public static class Fixtures
{
    public static byte[] Bytes(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
    public static string Text(string name) => Encoding.UTF8.GetString(Bytes(name));
}
