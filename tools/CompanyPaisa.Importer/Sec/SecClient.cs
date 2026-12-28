using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Importer.Sec;

/// <summary>How long a downloaded response stays valid in the local cache.</summary>
public enum CachePolicy
{
    /// <summary>Filings never change once published — cache forever.</summary>
    Immutable,
    /// <summary>Indexes and company records change — refresh after Sec:IndexCacheHours.</summary>
    Index,
    /// <summary>Don't read or write the cache — for huge documents we parse once and keep only the result (UK annual reports).</summary>
    NoStore,
    /// <summary>Always fetch fresh from the network and update the local cache (daily incremental SEC refresh).</summary>
    Refresh
}

/// <summary>Polite HTTP access to SEC / Census: identifies itself, stays under the rate limit, retries, and caches to disk.</summary>
public interface ISecClient
{
    Task<string?> GetStringAsync(string url, CachePolicy policy, CancellationToken ct = default);
    Task<byte[]?> GetBytesAsync(string url, CachePolicy policy, CancellationToken ct = default);
    int NetworkRequests { get; }
}

public sealed class SecClient : ISecClient, IDisposable
{
    private readonly HttpClient _http;
    private readonly SecOptions _options;
    private readonly string _cacheDir;
    private readonly ILogger<SecClient> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTime _nextSlot = DateTime.MinValue;
    private int _requests;

    public SecClient(IOptions<ImporterOptions> options, RepoPaths paths, ILogger<SecClient> logger)
        : this(options.Value.Sec, paths, logger) { }

    /// <summary>Same polite client with its own identity, rate and cache folder (used for the UK sources).</summary>
    public SecClient(SecOptions settings, RepoPaths paths, ILogger<SecClient> logger)
    {
        _options = settings;
        _logger = logger;
        _cacheDir = paths.Resolve(_options.CacheDirectory);
        Directory.CreateDirectory(_cacheDir);
        // Redirects are followed by hand, so the identity is chosen again for every host (see IdentityFor).
        _http = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate, AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds)
        };
        _http.DefaultRequestHeaders.AcceptEncoding.ParseAdd("gzip, deflate");
    }

    public int NetworkRequests => _requests;

    public async Task<string?> GetStringAsync(string url, CachePolicy policy, CancellationToken ct = default)
    {
        var bytes = await GetBytesAsync(url, policy, ct);
        return bytes is null ? null : Encoding.UTF8.GetString(bytes);
    }

    public async Task<byte[]?> GetBytesAsync(string url, CachePolicy policy, CancellationToken ct = default)
    {
        var file = Path.Combine(_cacheDir, Hash(url));
        if (policy is not (CachePolicy.NoStore or CachePolicy.Refresh) && File.Exists(file))
        {
            var fresh = policy == CachePolicy.Immutable ||
                        DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < TimeSpan.FromHours(_options.IndexCacheHours);
            if (fresh) return Unpack(await File.ReadAllBytesAsync(file, ct));
        }

        for (var attempt = 1; attempt <= _options.MaxAttempts; attempt++)
        {
            await WaitForSlotAsync(ct);
            Interlocked.Increment(ref _requests);
            try
            {
                using var response = await SendAsync(new Uri(url), ct);
                if (response.StatusCode == HttpStatusCode.NotFound) return null;
                if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable or HttpStatusCode.Forbidden)
                {
                    var wait = TimeSpan.FromSeconds(Math.Pow(2, attempt) * 2);
                    _logger.LogWarning("{Status} from {Url}; waiting {Wait}s (attempt {Attempt})", (int)response.StatusCode, url, wait.TotalSeconds, attempt);
                    await Task.Delay(wait, ct);
                    continue;
                }
                response.EnsureSuccessStatusCode();
                var bytes = await response.Content.ReadAsByteArrayAsync(ct);
                if (policy != CachePolicy.NoStore)
                    await File.WriteAllBytesAsync(file, _options.CompressCache ? Pack(bytes) : bytes, ct);
                return bytes;
            }
            catch (HttpRequestException ex) when (attempt < _options.MaxAttempts)
            {
                _logger.LogWarning("Request to {Url} failed ({Message}); retrying", url, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(attempt * 2), ct);
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested && attempt < _options.MaxAttempts)
            {
                _logger.LogWarning("Request to {Url} timed out; retrying", url);
            }
        }

        _logger.LogError("Giving up on {Url}", url);
        return null;
    }

    private async Task<HttpResponseMessage> SendAsync(Uri uri, CancellationToken ct)
    {
        for (var hop = 0; ; hop++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            // The SEC's required format ("Company contact@email") isn't a valid product token, so skip header validation.
            request.Headers.TryAddWithoutValidation("User-Agent", IdentityFor(uri, _options.UserAgent));
            var response = await _http.SendAsync(request, ct);
            if (hop >= 5 || (int)response.StatusCode is not (301 or 302 or 303 or 307 or 308) || response.Headers.Location is not { } next)
                return response;
            response.Dispose();
            uri = new Uri(uri, next);
        }
    }

    /// <summary>
    /// The contact email is for the SEC and nobody else (decided 2026-11-21): an identity holding an email is sent only
    /// to sec.gov over HTTPS. Any other host gets the plain product name.
    /// </summary>
    internal static string IdentityFor(Uri uri, string configured) =>
        !configured.Contains('@') || IsSec(uri) ? configured : "CompanyPaisa";

    private static bool IsSec(Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttps && (uri.IdnHost.Equals("sec.gov", StringComparison.OrdinalIgnoreCase)
                                             || uri.IdnHost.EndsWith(".sec.gov", StringComparison.OrdinalIgnoreCase));

    /// <summary>Spaces requests evenly so we never exceed MaxRequestsPerSecond.</summary>
    private async Task WaitForSlotAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var now = DateTime.UtcNow;
            if (_nextSlot > now) await Task.Delay(_nextSlot - now, ct);
            _nextSlot = DateTime.UtcNow.AddMilliseconds(1000.0 / _options.MaxRequestsPerSecond);
        }
        finally { _gate.Release(); }
    }

    // Cache files are gzip when CompressCache is on. Files are detected by the gzip magic bytes, so plain files from
    // older runs still work — and already-compressed downloads (like the Census .zip) are stored as-is.
    private static bool IsGzip(byte[] b) => b.Length > 2 && b[0] == 0x1F && b[1] == 0x8B;

    internal static byte[] Pack(byte[] bytes)
    {
        if (IsGzip(bytes) || (bytes.Length > 1 && bytes[0] == 'P' && bytes[1] == 'K')) return bytes;
        using var output = new MemoryStream();
        using (var gz = new GZipStream(output, CompressionLevel.Fastest)) gz.Write(bytes);
        return output.ToArray();
    }

    internal static byte[] Unpack(byte[] bytes)
    {
        if (!IsGzip(bytes)) return bytes;
        using var gz = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
        using var output = new MemoryStream();
        gz.CopyTo(output);
        return output.ToArray();
    }

    private static string Hash(string url) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url)))[..32];

    public void Dispose() => _http.Dispose();
}

/// <summary>
/// Resolves paths from appsettings relative to the repository root (found by walking up to the .slnx) or, on a PC without
/// the source code, to the worker's data folder.
/// </summary>
public sealed class RepoPaths
{
    /// <summary>
    /// Environment variable naming the download cache to use instead of this checkout's data/cache. The nightly publish
    /// runs in a checkout of its own (tools/publish-daily.ps1) and shares the main one's downloads.
    /// </summary>
    public const string CacheRootVariable = "COMPANYPAISA_CACHE_ROOT";
    /// <summary>Environment variable naming the folder that holds data/ when there is no repository (CP-171).</summary>
    public const string DataRootVariable = "COMPANYPAISA_DATA_ROOT";
    private const string CachePrefix = "data/cache/";
    private readonly string? _cacheRoot;

    public RepoPaths() : this(Environment.GetEnvironmentVariable(CacheRootVariable), Environment.GetEnvironmentVariable(DataRootVariable)) { }

    internal RepoPaths(string? cacheRoot, string? dataRoot = null)
    {
        _cacheRoot = string.IsNullOrWhiteSpace(cacheRoot) ? null : cacheRoot;
        if (!string.IsNullOrWhiteSpace(dataRoot))
        {
            Root = Path.GetFullPath(dataRoot);
            return;
        }
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !dir.GetFiles("*.slnx").Any()) dir = dir.Parent;
        Root = dir?.FullName ?? Directory.GetCurrentDirectory();
    }

    public string Root { get; }
    public string Resolve(string path)
    {
        if (_cacheRoot is not null && path.Replace('\\', '/').StartsWith(CachePrefix, StringComparison.OrdinalIgnoreCase))
            return Path.GetFullPath(Path.Combine(_cacheRoot, path[CachePrefix.Length..]));
        return Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(Root, path));
    }
}
