using CompanyPaisa.Archive;
using CompanyPaisa.Archive.Sec;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyPaisa.Extraction.Tests;

/// <summary>
/// The extraction host as composed in production (AddArchiveStore + AddExtraction) over a temporary archive: it can't
/// reach the network, and it reads an archived filing end to end into facts.db.
/// </summary>
public sealed class ExtractionCompositionTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "cp-extraction-" + Guid.NewGuid().ToString("N"));

    private ServiceProvider Build()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Archive:Root"] = Path.Combine(_root, "archive"),
            ["Extraction:FactsDb"] = Path.Combine(_root, "facts.db"),
        }).Build();
        var services = new ServiceCollection().AddLogging();
        services.AddArchiveStore(configuration).AddExtraction(configuration);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    [Fact]
    public void The_extraction_host_has_no_way_to_the_network()
    {
        using var provider = Build();

        Assert.Null(provider.GetService<IHttpClientFactory>());
        Assert.Null(provider.GetService<ISecFetcher>());
        Assert.Null(provider.GetService<ISecArchiver>());
        Assert.Equal(["A", "B"], provider.GetServices<IFactReader>().Select(r => r.Name).Order());
    }

    [Fact]
    public async Task Extracts_an_archived_filing_into_facts_db_where_both_readers_agree()
    {
        using var provider = Build();
        var archive = provider.GetRequiredService<IArchive>();
        var catalog = provider.GetRequiredService<IArchiveCatalog>();
        const string cik = "0000320193", accession = "0000320193-26-000026";
        await archive.StoreAsync(SecArchiver.FactsKey(cik, new(2026, 12, 1)), Fixtures.Bytes("aapl-facts.json"), "test");
        await archive.StoreAsync(SecArchiver.FilingFileKey(cik, accession, "R3.htm"), Fixtures.Bytes("aapl-2026-R3.htm"), "test");
        await archive.StoreAsync(SecArchiver.FilingFileKey(cik, accession, "aapl-20260926_htm.xml"), Fixtures.Bytes("aapl-2026-instance.xml"), "test");
        catalog.RecordFiling(new ArchivedFiling("sec", cik, accession, "10-K", new(2026, 11, 3), new(2026, 9, 26), "aapl-20260926.htm",
            Complete: true, Missing: null, DateTimeOffset.UtcNow));

        var result = await provider.GetRequiredService<IExtractor>().ExtractCompanyAsync("320193");

        Assert.Equal((1, 0), (result.Filings, result.Problems.Count));
        var store = provider.GetRequiredService<IFactsStore>();
        foreach (var measure in new[] { Measure.Revenue, Measure.NetIncome })
        {
            var a = store.Readings(cik, "A").Headline(measure, new(2026, 9, 26));
            var b = store.Readings(cik, "B").Headline(measure, new(2026, 9, 26));
            Assert.Equal(a.Value, b.Value);
            Assert.Equal((accession, accession), (a.Accession, b.Accession));
        }
        Assert.Equal(478_834_000_000m, store.Readings(cik, "B").Headline(Measure.Revenue, new(2026, 9, 26)).Value);
    }

    [Fact]
    public async Task Extracting_again_replaces_a_companys_readings_rather_than_adding_to_them()
    {
        using var provider = Build();
        var archive = provider.GetRequiredService<IArchive>();
        var catalog = provider.GetRequiredService<IArchiveCatalog>();
        const string cik = "0000320193", accession = "0000320193-26-000026";
        await archive.StoreAsync(SecArchiver.FilingFileKey(cik, accession, "R3.htm"), Fixtures.Bytes("aapl-2026-R3.htm"), "test");
        catalog.RecordFiling(new ArchivedFiling("sec", cik, accession, "10-K", new(2026, 11, 3), null, "", true, null, DateTimeOffset.UtcNow));
        var extractor = provider.GetRequiredService<IExtractor>();

        await extractor.ExtractCompanyAsync(cik);
        var first = provider.GetRequiredService<IFactsStore>().Readings(cik).Count;
        await extractor.ExtractCompanyAsync(cik);

        Assert.Equal(6, first);
        Assert.Equal(first, provider.GetRequiredService<IFactsStore>().Readings(cik).Count);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
