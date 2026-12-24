namespace CompanyPaisa.Archive;

/// <summary>
/// Blobs as ordinary files under a root folder, so the archive can be browsed in Explorer. Writes go to a temporary file
/// that is flushed to disk and then renamed into place without overwriting, so a crash leaves either nothing or the
/// whole file, and two writers can't replace each other's bytes.
/// </summary>
public sealed class LocalDiskBlobStore : IDeletableBlobStore
{
    private const string TempMarker = ".partial-";
    private readonly string _root;

    public LocalDiskBlobStore(string root)
    {
        _root = Path.GetFullPath(root);
        Directory.CreateDirectory(_root);
    }

    public string Root => _root;

    public async Task<bool> TryAddAsync(string path, ReadOnlyMemory<byte> content, CancellationToken ct = default)
    {
        var file = FullPath(path);
        if (File.Exists(file)) return false;
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        var temp = file + TempMarker + Guid.NewGuid().ToString("N");
        try
        {
            await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await stream.WriteAsync(content, ct);
                stream.Flush(flushToDisk: true);
            }
            try
            {
                File.Move(temp, file, overwrite: false);
                return true;
            }
            catch (IOException) when (File.Exists(file))
            {
                return false;   // someone else stored it first; theirs stays
            }
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    public async Task<byte[]?> ReadAsync(string path, CancellationToken ct = default)
    {
        var file = FullPath(path);
        return File.Exists(file) ? await File.ReadAllBytesAsync(file, ct) : null;
    }

    public bool Exists(string path) => File.Exists(FullPath(path));

    public IEnumerable<string> List(string prefix = "")
    {
        if (!Directory.Exists(_root)) yield break;
        foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
        {
            if (file.Contains(TempMarker, StringComparison.Ordinal)) continue;
            var relative = Path.GetRelativePath(_root, file).Replace('\\', '/');
            if (relative.StartsWith(prefix, StringComparison.Ordinal)) yield return relative;
        }
    }

    public Task DeleteAsync(string path, CancellationToken ct = default)
    {
        var file = FullPath(path);
        if (File.Exists(file)) File.Delete(file);
        return Task.CompletedTask;
    }

    private string FullPath(string path)
    {
        _ = new ArchiveKey(path);   // validates: no "..", no rooted paths, plain characters only
        var full = Path.GetFullPath(Path.Combine(_root, path.Replace('/', Path.DirectorySeparatorChar)));
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"'{path}' is outside the archive", nameof(path));
        return full;
    }
}
