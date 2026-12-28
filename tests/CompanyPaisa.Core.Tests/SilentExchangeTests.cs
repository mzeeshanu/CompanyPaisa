using System.Net;
using System.Net.Sockets;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Importer;
using CompanyPaisa.Importer.Enrichment;
using CompanyPaisa.Importer.Sec;
using Microsoft.Extensions.Logging.Abstractions;

namespace CompanyPaisa.Core.Tests;

/// <summary>CP-205: an exchange's website that never answers costs one wait, not the whole refresh.</summary>
public class SilentExchangeTests
{
    private sealed class Sources(Func<string, string?> answer) : ISecClient
    {
        public List<string> Asked { get; } = [];
        public int NetworkRequests => Asked.Count;
        public Task<string?> GetStringAsync(string url, CachePolicy policy, CancellationToken ct = default) { Asked.Add(url); return Task.FromResult(answer(url)); }
        public Task<byte[]?> GetBytesAsync(string url, CachePolicy policy, CancellationToken ct = default) { Asked.Add(url); answer(url); return Task.FromResult<byte[]?>(null); }
    }

    private static Company Co(string id, string exchange) => new() { CompanyId = id, Ticker = id, Name = id, Exchange = exchange, Sector = "Other", Currency = "EUR" };
    private static readonly DateOnly Today = new(2026, 12, 27);

    [Fact]
    public async Task A_silent_exchange_is_asked_once_and_the_others_are_still_read()
    {
        var sources = new Sources(url => url.Contains("nasdaq.com") ? throw new TaskCanceledException("timed out")
            : url == CategoryFinder.AsxList ? "\"Company\",\"ASX code\",\"GICS industry group\"\nBHP,BHP,Materials" : null);
        var notes = new List<string>();

        var found = await new CategoryFinder(sources, "none", NullLogger.Instance).FindAsync(
            [Co("VOLV.ST", "Nasdaq Stockholm"), Co("NOVO.CO", "Nasdaq Copenhagen"), Co("NOKIA.HE", "Nasdaq Helsinki"), Co("BHP.AX", "ASX")], Today, notes, default);

        Assert.Equal(["BHP.AX"], found.Keys);
        Assert.Single(sources.Asked, u => u.Contains("nasdaq.com"));
        Assert.Contains(notes, n => n.Contains("Nasdaq Stockholm, Nasdaq Copenhagen, Nasdaq Helsinki"));
        Assert.DoesNotContain(notes, n => n.Contains("VOLV.ST"));
    }

    [Fact]
    public async Task An_exchange_that_goes_silent_halfway_loses_no_codes()
    {
        var sources = new Sources(url => url.Contains("summary") ? throw new HttpRequestException("reset")
            : """{"data":{"instrumentListing":{"rows":[{"symbol":"VOLV","sector":"Industrials","orderbookId":"1","isin":""}]}}}""");

        Assert.Empty(await new CategoryFinder(sources, "none", NullLogger.Instance).FindAsync([Co("VOLV.ST", "Nasdaq Stockholm")], Today, [], default));
    }

    [Fact]
    public async Task A_silent_Euronext_keeps_its_categories_too()
    {
        var sources = new Sources(_ => throw new HttpRequestException("reset"));
        var notes = new List<string>();

        Assert.Empty(await new CategoryFinder(sources, "none", NullLogger.Instance).FindAsync([Co("MC.PA", "Euronext Paris")], Today, notes, default));
        Assert.Contains(notes, n => n.Contains("last month's categories stay") || n.Contains("MC.PA"));
        Assert.True(new SkippingClient(sources, NullLogger.Instance).IsSilent(CategoryFinder.EuronextIcb) is false);   // the address pattern is a valid address
    }

    [Fact]
    public async Task Stopping_the_run_still_stops_it()
    {
        using var stop = new CancellationTokenSource();
        var sources = new Sources(_ => { stop.Cancel(); throw new TaskCanceledException(); });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new CategoryFinder(sources, "none", NullLogger.Instance).FindAsync([Co("VOLV.ST", "Nasdaq Stockholm")], Today, [], stop.Token));
    }

    [Fact]
    public async Task A_real_server_that_accepts_and_never_answers_times_out()
    {
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        var folder = Directory.CreateTempSubdirectory().FullName;
        using var client = new SecClient(new SecOptions { UserAgent = "test", CacheDirectory = folder, TimeoutSeconds = 1, MaxAttempts = 2 },
            new RepoPaths(folder), NullLogger<SecClient>.Instance);
        var skipping = new SkippingClient(client, NullLogger.Instance);
        var url = $"http://127.0.0.1:{((IPEndPoint)server.LocalEndpoint).Port}/list";

        Assert.Null(await skipping.GetStringAsync(url, CachePolicy.Index));
        Assert.True(skipping.IsSilent(url));
        Assert.Equal(2, client.NetworkRequests);
    }
}
