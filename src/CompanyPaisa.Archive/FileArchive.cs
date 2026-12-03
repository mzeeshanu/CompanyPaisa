using System.IO.Compression;
using System.Security.Cryptography;

namespace CompanyPaisa.Archive;

/// <summary>What the rest of the platform uses: store a fetched file, read it back verified, check the whole archive.</summary>
public interface IArchive
{
    /// <summary>Stores the bytes under the key, compressed when they're text, and records them in the catalog. Storing
    /// the same bytes again is a no-op; different bytes under an existing key throw <see cref="ArchiveConflictException"/>.</summary>
    Task<ArchivedFile> StoreAsync(ArchiveKey key, byte[] content, string sourceUrl, CancellationToken ct = default);

    /// <summary>The original bytes, checked against the recorded checksum; null when the key isn't archived.</summary>
    Task<byte[]?> ReadAsync(ArchiveKey key, CancellationToken ct = default);

    bool Contains(ArchiveKey key);

    /// <summary>Re-reads every recorded file and compares its checksum; lists blobs the catalog doesn't know.</summary>
    Task<VerifyReport> VerifyAsync(IProgress<int>? progress = null, CancellationToken ct = default);
}

/// <summary>The archive as blobs (any <see cref="IBlobStore"/>) plus a catalog. Pure policy: no knowledge of the SEC.</summary>
public sealed class FileArchive(IBlobStore blobs, IArchiveCatalog catalog, TimeProvider clock) : IArchive
{
    private static readonly HashSet<string> TextExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".json", ".htm", ".html", ".xml", ".xsd", ".txt", ".csv", ".xbrl" };

    public async Task<ArchivedFile> StoreAsync(ArchiveKey key, byte[] content, string sourceUrl, CancellationToken ct = default)
    {
        var sha = Sha256(content);
        if (catalog.Find(key) is { } known)
            return known.Sha256 == sha ? known : throw new ArchiveConflictException(key, known.Sha256, sha);

        var compress = TextExtensions.Contains(Path.GetExtension(key.Name));
        var storedPath = compress ? key.Path + ".gz" : key.Path;
        var stored = compress ? Gzip(content) : content;

        if (!await blobs.TryAddAsync(storedPath, stored, ct))
        {
            // The blob is there but the catalog didn't record it (a crash between the two): adopt it if it's the same file.
            var existing = await blobs.ReadAsync(storedPath, ct) ?? throw new IOException($"{storedPath} vanished");
            var existingSha = Sha256(compress ? Gunzip(existing) : existing);
            if (existingSha != sha) throw new ArchiveConflictException(key, existingSha, sha);
            stored = existing;
        }

        var file = new ArchivedFile(key, storedPath, sha, content.LongLength, stored.LongLength, sourceUrl, clock.GetUtcNow());
        catalog.Record(file);
        return file;
    }

    public async Task<byte[]?> ReadAsync(ArchiveKey key, CancellationToken ct = default)
    {
        if (catalog.Find(key) is not { } file) return null;
        var stored = await blobs.ReadAsync(file.StoredPath, ct) ?? throw new ArchiveCorruptException(key);
        var content = file.StoredPath.EndsWith(".gz", StringComparison.Ordinal) && !key.Path.EndsWith(".gz", StringComparison.Ordinal)
            ? Gunzip(stored) : stored;
        return Sha256(content) == file.Sha256 ? content : throw new ArchiveCorruptException(key);
    }

    public bool Contains(ArchiveKey key) => catalog.Find(key) is not null;

    public async Task<VerifyReport> VerifyAsync(IProgress<int>? progress = null, CancellationToken ct = default)
    {
        var corrupt = new List<string>();
        var missing = new List<string>();
        var files = catalog.Files();
        var known = new HashSet<string>(StringComparer.Ordinal);
        var done = 0;
        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();
            known.Add(file.StoredPath);
            if (!blobs.Exists(file.StoredPath)) missing.Add(file.Key.Path);
            else
            {
                try { await ReadAsync(file.Key, ct); }
                catch (Exception e) when (e is ArchiveCorruptException or InvalidDataException) { corrupt.Add(file.Key.Path); }
            }
            if (++done % 1000 == 0) progress?.Report(done);
        }
        var unrecorded = blobs.List().Where(p => !known.Contains(p) && p != CatalogFileName && !p.StartsWith(CatalogFileName, StringComparison.Ordinal)).ToList();
        return new VerifyReport(files.Count, corrupt, missing, unrecorded);
    }

    /// <summary>The catalog's own file name at the archive root (not a blob).</summary>
    public const string CatalogFileName = "catalog.db";

    internal static string Sha256(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    internal static byte[] Gzip(byte[] bytes)
    {
        using var output = new MemoryStream();
        using (var gz = new GZipStream(output, CompressionLevel.Optimal)) gz.Write(bytes);
        return output.ToArray();
    }

    internal static byte[] Gunzip(byte[] bytes)
    {
        using var gz = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
        using var output = new MemoryStream();
        gz.CopyTo(output);
        return output.ToArray();
    }
}
