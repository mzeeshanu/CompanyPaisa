using System.ComponentModel.DataAnnotations;
using System.Threading.Channels;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.EdgeCache;

/// <summary>
/// appsettings section "EdgeCache" — the cache in front of the site that keeps rendered pages. After each start (a
/// deploy) and each change of the data the app empties it, so visitors and crawlers see the new data at once. Each adapter reads
/// its own keys from this section (Cloudflare: EdgeCache:Cloudflare:ZoneId and ApiToken).
/// </summary>
public sealed class EdgeCacheOptions
{
    public const string SectionName = "EdgeCache";

    /// <summary>"None" (nothing to purge) or an adapter's name, such as "Cloudflare". Empty means None.</summary>
    public string? Provider { get; set; } = EdgeCacheAdapters.None;

    /// <summary>
    /// How long after starting to purge. The platform keeps sending visitors to the old copy until the new one passes its
    /// health check; purging before then would let the edge fill up again with the old pages.
    /// </summary>
    [Range(0, 3600)] public int PurgeDelaySeconds { get; set; } = 60;
}

/// <summary>
/// Empties the edge cache <see cref="EdgeCacheOptions.PurgeDelaySeconds"/> after the app has started, and again whenever
/// the data changes while it runs. Tries three times; if it still fails the site carries on and the log says so (pages then refresh when the edge's copy expires).
/// Registered whenever a provider is named: without a usable cache (settings missing) it only logs why it won't purge.
/// </summary>
public sealed class EdgeCachePurger(IEdgeCache? cache, EdgeCacheStatus status, IOptions<EdgeCacheOptions> options,
    IHostApplicationLifetime lifetime, IDataChangeSignal dataChange, ILogger<EdgeCachePurger> logger,
    IReadOnlyList<TimeSpan>? retries = null, TimeSpan? settle = null) : BackgroundService
{
    private readonly IReadOnlyList<TimeSpan> _retries = retries ?? [TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(60)];

    /// <summary>After a change: pages that were being written from the old data are out by then, so none is kept.</summary>
    private readonly TimeSpan _settle = settle ?? TimeSpan.FromSeconds(5);

    /// <summary>Whether the last run purged (for tests).</summary>
    public bool Purged { get; private set; }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (cache is null)
        {
            logger.LogWarning("The {Provider} edge cache won't be purged after a deploy: {Reason}", status.Provider, status.Reason);
            return;
        }
        // One waiting change is enough: a purge covers everything that changed before it.
        var changes = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });
        void Changed() => changes.Writer.TryWrite(true);
        dataChange.Changed += Changed;
        try { await PurgeWhenNeededAsync(changes.Reader, stoppingToken); }
        catch (OperationCanceledException) { }
        finally { dataChange.Changed -= Changed; }
    }

    private async Task PurgeWhenNeededAsync(ChannelReader<bool> changes, CancellationToken stoppingToken)
    {
        var started = new TaskCompletionSource();
        using (lifetime.ApplicationStarted.Register(() => started.TrySetResult()))
        using (stoppingToken.Register(() => started.TrySetCanceled()))
        {
            await started.Task;
        }
        await Task.Delay(TimeSpan.FromSeconds(options.Value.PurgeDelaySeconds), stoppingToken);
        await PurgeAsync(stoppingToken);

        while (await changes.WaitToReadAsync(stoppingToken))
        {
            await Task.Delay(_settle, stoppingToken);
            changes.TryRead(out _);
            await PurgeAsync(stoppingToken);
        }
    }

    public async Task PurgeAsync(CancellationToken ct)
    {
        if (cache is null) return;
        await Retry.RunAsync(
            async token =>
            {
                await cache.PurgeAllAsync(token);
                Purged = true;
                logger.LogInformation("Purged the {Cache} cache, so pages show the current data", cache.Name);
            },
            _retries,
            ex => logger.LogWarning(ex, "Purging the {Cache} cache failed; retrying", cache.Name),
            ex => logger.LogError(ex, "Couldn't purge the {Cache} cache; pages may show the previous data until they expire. "
                                      + "Check the EdgeCache settings, or purge from the provider's dashboard.", cache.Name),
            ct);
    }
}
