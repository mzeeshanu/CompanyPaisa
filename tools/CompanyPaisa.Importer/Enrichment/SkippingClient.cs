using CompanyPaisa.Importer.Sec;
using Microsoft.Extensions.Logging;

namespace CompanyPaisa.Importer.Enrichment;

/// <summary>
/// For sources the run can do without: a website that doesn't answer is logged once and not asked again in this run, so
/// its caller can keep last month's data. On 27 December 2026 api.nasdaq.com stayed silent and stopped a five-hour refresh
/// (CP-205). Not for the sources the figures come from: there, a gap must stop the run.
/// </summary>
internal sealed class SkippingClient(ISecClient inner, ILogger log) : ISecClient
{
    private readonly HashSet<string> _silent = new(StringComparer.OrdinalIgnoreCase);

    public int NetworkRequests => inner.NetworkRequests;

    /// <summary>Whether this address's website stopped answering in this run.</summary>
    public bool IsSilent(string url) => _silent.Contains(new Uri(url).Host);

    public Task<string?> GetStringAsync(string url, CachePolicy policy, CancellationToken ct = default) =>
        TryAsync(url, () => inner.GetStringAsync(url, policy, ct), ct);

    public Task<byte[]?> GetBytesAsync(string url, CachePolicy policy, CancellationToken ct = default) =>
        TryAsync(url, () => inner.GetBytesAsync(url, policy, ct), ct);

    private async Task<T?> TryAsync<T>(string url, Func<Task<T?>> get, CancellationToken ct) where T : class
    {
        if (IsSilent(url)) return null;
        try { return await get(); }
        // A timeout arrives as a cancellation too; one asked for by the user still stops the run.
        catch (Exception ex) when (ex is HttpRequestException or IOException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            _silent.Add(new Uri(url).Host);
            log.LogWarning("{Host} doesn't answer ({Message}); skipped for the rest of this run", new Uri(url).Host, ex.Message);
            return null;
        }
    }
}
