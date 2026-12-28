using System.Globalization;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Data;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Importer.Sec;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Importer.Publishing;

/// <summary>
/// Publishes one market's rows into the website's database (Importer:Output:DatabasePath). Every importer ends here, so
/// they share one output format and one safety net: the new file is read back and checked with the API's own rules
/// before it replaces the old one, and other markets' rows are left untouched.
/// </summary>
public sealed class DataPublisher(IOptions<ImporterOptions> options, RepoPaths paths, ILogger<DataPublisher> logger)
{
    public string DatabasePath => paths.Resolve(options.Value.Output.DatabasePath);

    /// <param name="market">The importer run's market id: "sec" (US, Canada, Australia…), "uk", "eu".</param>
    /// <param name="source">Where the figures come from, stored with the market's metadata.</param>
    /// <param name="region">The areas covered, for the metadata.</param>
    /// <param name="reasons">Why companies were left out, by id: the published ones among them are logged with it.</param>
    public void Publish(string market, IReadOnlyList<Company> companies, IReadOnlyList<CompanyLocation> locations,
        IReadOnlyList<FinancialPeriod> financials, IReadOnlyList<ExecutiveCompensation> pay, IReadOnlyList<Person> people,
        IReadOnlyList<NewExecutive> newExecutives, string source, string region, IReadOnlyList<WorkerPay>? workerPay = null,
        IReadOnlyDictionary<string, string>? reasons = null)
    {
        var removed = Removed(market, companies, financials, reasons ?? new Dictionary<string, string>());
        var now = DateTime.UtcNow;
        var meta = new Dictionary<string, string>
        {
            ["data_version"] = $"{market}-{now:yyyy.MM.dd}",
            ["as_of_date"] = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["is_sample"] = "false",
            ["source"] = source,
            ["region"] = region
        };
        // Websites, careers pages, street positions and exchange categories found by --enrich outlive each import.
        var enrichment = options.Value.Enrichment;
        (companies, locations) = Enrichment.EnrichmentTables.Apply(companies, locations,
            Enrichment.EnrichmentTables.ReadSites(paths.Resolve(enrichment.SitesPath)),
            Enrichment.EnrichmentTables.ReadPoints(paths.Resolve(enrichment.PointsPath)),
            Enrichment.EnrichmentTables.ReadCategories(paths.Resolve(enrichment.CategoriesPath)),
            Enrichment.EnrichmentTables.ReadCategoryOverrides(paths.Resolve(enrichment.CategoryOverridesPath)));
        var data = new CompanyData(companies, locations, financials, pay, people,
            new DataSetMetadata(meta["data_version"], DateOnly.FromDateTime(now), false, now), newExecutives, workerPay);

        var watch = System.Diagnostics.Stopwatch.StartNew();
        SqliteDataStore.ReplaceMarket(DatabasePath, market, data, meta);
        logger.LogInformation("Published market '{Market}' ({Companies} companies, {Periods} periods, {Pay} pay rows) to {Path}, checked with the API's rules, in {Seconds:0.0}s",
            market, companies.Count, financials.Count, pay.Count, DatabasePath, watch.Elapsed.TotalSeconds);
        RemovalReview.Append(paths.Resolve(RemovalReview.LogPath), DateOnly.FromDateTime(now), market, removed);
        PublishCorrections();
    }

    /// <summary>The published companies this import would drop; throws when there are too many to be true.</summary>
    private List<RemovedCompany> Removed(string market, IReadOnlyList<Company> companies, IReadOnlyList<FinancialPeriod> financials,
        IReadOnlyDictionary<string, string> reasons)
    {
        if (!File.Exists(DatabasePath)) return [];
        SqliteDataStore.Upgrade(DatabasePath);
        var data = SqliteDataStore.Read(DatabasePath, DateTimeOffset.UtcNow);
        var published = data.Companies.Where(c => c.Market == market).ToList();
        var removed = RemovalReview.Compare(published, data.Financials, companies, financials, reasons);
        foreach (var r in removed) logger.LogInformation("Removed from '{Market}': {Id} {Name}: {Reason}", market, r.CompanyId, r.Name, r.Reason);
        var o = options.Value.Output;
        return RemovalReview.Refusal(removed, published.Count, o.MaxUnreadRemovals, o.MaxRemovedPercent) is { } refusal
            ? throw new InvalidOperationException($"Market '{market}' wasn't published. {refusal}")
            : removed;
    }

    /// <summary>Copies data/curated/financial-corrections.csv into the database (also run on its own: --corrections).</summary>
    /// <param name="database">Another copy to write to, such as one still being checked; the website's database when null.</param>
    public int PublishCorrections(string? database = null)
    {
        var (applied, unmatched) = CorrectionsFile.Publish(paths.Resolve(CorrectionsFile.Path), database ?? DatabasePath);
        logger.LogInformation("Hand corrections: {Applied} figures applied from {File}", applied, CorrectionsFile.Path);
        foreach (var c in unmatched) logger.LogWarning("Hand correction {Company} FY {Year} matches no stored year", c.CompanyId, c.FiscalYear);
        return unmatched.Count;
    }
}
