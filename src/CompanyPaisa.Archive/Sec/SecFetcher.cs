using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Archive.Sec;

/// <summary>Fetches one URL from the SEC. The archive's only door to the network.</summary>
public interface ISecFetcher
{
    /// <summary>The response body, or null for a 404 (or after giving up on retries).</summary>
    Task<byte[]?> GetAsync(Uri url, CancellationToken ct = default);

    int Requests { get; }
}

/// <summary>
/// Polite HTTP to sec.gov: the required identity, an even pace under the SEC's limit, backoff on 429/503/403, and a
/// hard refusal of any other host. The identity carries Zee's contact email, approved for sec.gov only (2026-11-21).
/// </summary>
public sealed class SecFetcher(HttpClient http, IOptions<ArchiveOptions> options, TimeProvider clock, ILogger<SecFetcher> logger)
    : ISecFetcher
{
    private readonly SecArchiveOptions _options = options.Value.Sec;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTimeOffset _nextSlot = DateTimeOffset.MinValue;
    private int _requests;

    public int Requests => _requests;

    public async Task<byte[]?> GetAsync(Uri url, CancellationToken ct = default)
    {
        if (!IsSec(url)) throw new InvalidOperationException($"Refused {url.Host}: the archive's SEC identity is only sent to sec.gov over HTTPS.");
        if (string.IsNullOrWhiteSpace(_options.UserAgent) || !_options.UserAgent.Contains('@'))
            throw new InvalidOperationException("Archive:Sec:UserAgent needs a name and contact email (the SEC requires one).");

        var target = url;
        var redirects = 0;
        for (var attempt = 1; attempt <= 6; attempt++)
        {
            await WaitForSlotAsync(ct);
            Interlocked.Increment(ref _requests);
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, target);
                request.Headers.TryAddWithoutValidation("User-Agent", _options.UserAgent);
                using var response = await http.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct);
                if (response.StatusCode == HttpStatusCode.NotFound) return null;
                // Redirects are followed here, never by the handler, so the identity is checked before it goes anywhere.
                if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Location is { } location)
                {
                    var next = location.IsAbsoluteUri ? location : new Uri(target, location);
                    if (!IsSec(next)) throw new InvalidOperationException($"Redirected off sec.gov to {next.Host}");
                    if (++redirects > 5) break;
                    target = next;
                    attempt--;   // a redirect isn't a failed attempt
                    continue;
                }
                if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable or HttpStatusCode.Forbidden
                    or HttpStatusCode.BadGateway or HttpStatusCode.GatewayTimeout)
                {
                    var wait = TimeSpan.FromSeconds(Math.Min(120, Math.Pow(2, attempt) * 2));
                    logger.LogWarning("{Status} from {Url}; waiting {Wait}s (attempt {Attempt})", (int)response.StatusCode, url, wait.TotalSeconds, attempt);
                    await Task.Delay(wait, clock, ct);
                    continue;
                }
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsByteArrayAsync(ct);
            }
            catch (HttpRequestException e) when (attempt < 6)
            {
                logger.LogWarning("Request to {Url} failed ({Message}); retrying", url, e.Message);
                await Task.Delay(TimeSpan.FromSeconds(attempt * 2), clock, ct);
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested)
            {
                // A timeout, not a stop: retried, and after the last attempt it ends as the HttpRequestException below,
                // which the archiver records as an unfinished filing instead of abandoning the company.
                logger.LogWarning("Request to {Url} timed out (attempt {Attempt})", url, attempt);
            }
        }
        logger.LogError("Giving up on {Url}", url);
        throw new HttpRequestException(redirects > 5 ? $"Too many redirects from {url}" : $"Giving up on {url} after 6 attempts");
    }

    internal static bool IsSec(Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttps && (uri.IdnHost.Equals("sec.gov", StringComparison.OrdinalIgnoreCase)
                                             || uri.IdnHost.EndsWith(".sec.gov", StringComparison.OrdinalIgnoreCase));

    private async Task WaitForSlotAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var now = clock.GetUtcNow();
            if (_nextSlot > now) await Task.Delay(_nextSlot - now, clock, ct);
            _nextSlot = clock.GetUtcNow().AddMilliseconds(1000.0 / _options.MaxRequestsPerSecond);
        }
        finally { _gate.Release(); }
    }
}
