using System.IO.Compression;
using CompanyPaisa.Archive;
using Microsoft.Extensions.Logging;

namespace CompanyPaisa.Extraction.DataSets;

/// <summary>What one reader D run did.</summary>
public sealed record DataSetExtractResult(int DataSets, int FilingsRead, int Readings, int Companies, int FilingsNotInAnyDataSet);

/// <summary>Reader D over every archived quarter of the SEC's Financial Statement Data Sets.</summary>
public interface IDataSetExtractor
{
    Task<DataSetExtractResult> ExtractAsync(CancellationToken ct = default);
}

/// <summary>
/// The shell around <see cref="StatementDataSet"/> and <see cref="DataSetReader"/>: the archive's complete annual
/// reports (each with every company that lists it), each archived quarter's zip read once, and every company's D
/// readings replaced in facts.db. Reads only the archive.
/// </summary>
public sealed class DataSetExtractor(IArchive archive, IArchiveCatalog catalog, IFactsStore store, TimeProvider clock,
    ILogger<DataSetExtractor> logger) : IDataSetExtractor
{
    private const string Source = "sec";
    private const string Folder = "sec/datasets/financial-statements/";

    public async Task<DataSetExtractResult> ExtractAsync(CancellationToken ct = default)
    {
        // Accession → the companies that list it (a joint 10-K is read once and given to each).
        var companiesOf = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var cik in catalog.Filings(Source).Select(f => f.Cik).Distinct())
            foreach (var filing in catalog.Filings(Source, cik).Where(f => f.Complete))
                (companiesOf.TryGetValue(filing.Accession, out var list) ? list : companiesOf[filing.Accession] = []).Add(cik);
        var accessions = companiesOf.Keys.ToHashSet(StringComparer.Ordinal);

        var byCompany = companiesOf.Values.SelectMany(c => c).Distinct().ToDictionary(c => c, _ => new List<Reading>());
        var read = new HashSet<string>(StringComparer.Ordinal);
        var zips = catalog.Files(Folder).Where(f => f.Key.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f.Key.Name, StringComparer.Ordinal).ToList();
        foreach (var file in zips)
        {
            ct.ThrowIfCancellationRequested();
            if (await archive.ReadAsync(file.Key, ct) is not { } bytes) continue;
            using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
            var filings = StatementDataSet.Read(zip, accessions);
            var count = 0;
            foreach (var filing in filings)
            {
                read.Add(filing.Accession);
                var readings = DataSetReader.Read(filing);
                foreach (var cik in companiesOf[filing.Accession])
                    byCompany[cik].AddRange(readings.Select(r => r with { Cik = cik }));
                count += readings.Count;
            }
            logger.LogInformation("{DataSet}: {Filings} of our filings, {Readings} readings", file.Key.Name, filings.Count, count);
        }

        var now = clock.GetUtcNow();
        foreach (var (cik, readings) in byCompany) store.Replace(DataSetReader.Name, cik, readings, now);
        return new DataSetExtractResult(zips.Count, read.Count, byCompany.Values.Sum(r => r.Count),
            byCompany.Count(kv => kv.Value.Count > 0), accessions.Count - read.Count);
    }
}
