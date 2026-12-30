using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using CompanyPaisa.Archive;

namespace CompanyPaisa.Api.Ops;

/// <summary>One version that can be downloaded, numbered as the worker reports it: 2026.1230.204.</summary>
public sealed record InstallerRelease(string Version, long Size, string Sha256, int Parts, DateTimeOffset UploadedUtc, string UploadedBy)
{
    public string FileName => $"CompanyPaisaSetup-{Version}.exe";
}

/// <summary>An upload that can't be taken; the message is for the person uploading.</summary>
public sealed class InstallerRefusedException(string message) : Exception(message);

/// <summary>
/// The worker's installers, in the private bucket the backups go to (CP-210). Kept in parts: Cloudflare takes no upload over
/// 100 MB, and the server never has more than one part in memory. The list of a version is written last, so a version is
/// either there whole or not at all.
/// </summary>
/// <param name="blobs">Null when the server has no bucket.</param>
public sealed partial class InstallerStore(IDeletableBlobStore? blobs)
{
    public const int PartBytes = 8 * 1024 * 1024;
    public const int MostParts = 64;
    /// <summary>The newest ones; an older one can always be built again.</summary>
    public const int Keep = 3;

    private const string Root = "installers/";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _one = new(1, 1);

    public bool IsAvailable => blobs is not null;
    private IDeletableBlobStore Blobs => blobs ?? throw new InstallerRefusedException("This server has no private storage: turn on Backups first.");

    /// <summary>Newest first.</summary>
    public async Task<IReadOnlyList<InstallerRelease>> ListAsync(CancellationToken ct)
    {
        if (blobs is null) return [];
        var found = new List<InstallerRelease>();
        foreach (var path in await Task.Run(() => blobs.List(Root).Where(p => p.EndsWith("/list.json", StringComparison.Ordinal)).ToList(), ct))
            if (await blobs.ReadAsync(path, ct) is { } bytes) found.Add(JsonSerializer.Deserialize<InstallerRelease>(bytes, Json)!);
        return [.. found.OrderByDescending(r => System.Version.Parse(r.Version))];
    }

    public async Task<InstallerRelease?> FindAsync(string version, CancellationToken ct) =>
        IsVersion(version) && await Blobs.ReadAsync(ListPath(version), ct) is { } bytes ? JsonSerializer.Deserialize<InstallerRelease>(bytes, Json) : null;

    /// <summary>Stores one part. The same part again replaces it, so an upload can be repeated from the start.</summary>
    public async Task AddPartAsync(string version, int part, ReadOnlyMemory<byte> bytes, CancellationToken ct)
    {
        if (!IsVersion(version)) throw new InstallerRefusedException("The file's name must hold its version, as tools/build-installer.ps1 makes it.");
        if (part is < 0 or >= MostParts || bytes.Length is 0 or > PartBytes) throw new InstallerRefusedException("That isn't a part of an installer.");
        // Windows programs start with "MZ": catches another file picked by mistake before all of it is sent.
        if (part == 0 && !bytes.Span.StartsWith("MZ"u8)) throw new InstallerRefusedException("That file isn't a Windows program.");
        await _one.WaitAsync(ct);
        try
        {
            if (await Blobs.ReadAsync(ListPath(version), ct) is not null) throw new InstallerRefusedException($"Version {version} is already there, and a version never changes. Build a new one.");
            if (await Blobs.TryAddAsync(PartPath(version, part), bytes, ct)) return;
            await Blobs.DeleteAsync(PartPath(version, part), ct);
            if (!await Blobs.TryAddAsync(PartPath(version, part), bytes, ct)) throw new InstallerRefusedException("Somebody else is uploading this version.");
        }
        finally { _one.Release(); }
    }

    /// <summary>Reads what was stored and offers it for download only if it is the file that was sent.</summary>
    public async Task<InstallerRelease> FinishAsync(string version, long size, string sha256, string by, CancellationToken ct)
    {
        if (!IsVersion(version) || size is <= 0 or > (long)PartBytes * MostParts) throw new InstallerRefusedException("That isn't an installer.");
        await _one.WaitAsync(ct);
        try
        {
            var parts = (int)((size + PartBytes - 1) / PartBytes);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long stored = 0;
            for (var part = 0; part < parts; part++)
            {
                var bytes = await Blobs.ReadAsync(PartPath(version, part), ct) ?? throw new InstallerRefusedException($"Part {part + 1} of {parts} didn't arrive. Upload the file again.");
                hash.AppendData(bytes);
                stored += bytes.Length;
            }
            if (stored != size || !string.Equals(Convert.ToHexStringLower(hash.GetHashAndReset()), sha256, StringComparison.OrdinalIgnoreCase))
                throw new InstallerRefusedException("What arrived isn't the file that was sent. Upload it again.");

            var release = new InstallerRelease(version, size, sha256.ToLowerInvariant(), parts, DateTimeOffset.UtcNow, by);
            if (!await Blobs.TryAddAsync(ListPath(version), JsonSerializer.SerializeToUtf8Bytes(release, Json), ct))
                throw new InstallerRefusedException($"Version {version} is already there.");
            foreach (var old in (await ListAsync(ct)).Skip(Keep)) await RemoveAsync(old, ct);
            return release;
        }
        finally
        {
            _one.Release();
            GiveMemoryBack();
        }
    }

    public async Task WriteAsync(InstallerRelease release, Stream target, CancellationToken ct)
    {
        try
        {
            for (var part = 0; part < release.Parts; part++)
                await target.WriteAsync(await Blobs.ReadAsync(PartPath(release.Version, part), ct) ?? throw new IOException($"Part {part + 1} of {release.FileName} is gone."), ct);
        }
        finally { GiveMemoryBack(); }
    }

    // Railway bills memory by the minute, and .NET would keep these large blocks for a long time (CP-176).
    private static void GiveMemoryBack() => GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);

    private async Task RemoveAsync(InstallerRelease release, CancellationToken ct)
    {
        await Blobs.DeleteAsync(ListPath(release.Version), ct);   // first: a version without all its parts must not be offered
        for (var part = 0; part < release.Parts; part++) await Blobs.DeleteAsync(PartPath(release.Version, part), ct);
    }

    private static string ListPath(string version) => $"{Root}{version}/list.json";
    private static string PartPath(string version, int part) => $"{Root}{version}/{part:000}";
    private static bool IsVersion(string version) => VersionPattern().IsMatch(version);

    [GeneratedRegex(@"\A20\d{2}\.\d{3,4}\.\d{1,4}\z", RegexOptions.CultureInvariant)]
    private static partial Regex VersionPattern();
}
