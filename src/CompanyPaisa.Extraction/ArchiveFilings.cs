using System.Text.RegularExpressions;
using CompanyPaisa.Archive;

namespace CompanyPaisa.Extraction;

/// <summary>Filing files held in memory, by name. What readers are given, in production and in tests.</summary>
public sealed class InMemoryFilingDocuments(IReadOnlyDictionary<string, byte[]> files) : IFilingDocuments
{
    public IReadOnlyList<string> Names { get; } = [.. files.Keys.Order(StringComparer.OrdinalIgnoreCase)];
    public byte[]? Read(string name) => files.TryGetValue(name, out var b) ? b : null;
}

/// <summary>
/// The imperative shell between the archive and the readers: which filings a company has, the files of one filing,
/// and the company's newest company-facts snapshot. Everything comes from the archive; nothing from the network.
/// </summary>
public sealed partial class ArchiveFilings(IArchive archive, IArchiveCatalog catalog)
{
    private const string Source = "sec";

    /// <summary>The company's complete annual reports, its own and those it shares with another company.</summary>
    public IReadOnlyList<ArchivedFiling> FilingsOf(string cik10) =>
        catalog.Filings(Source, cik10).Where(f => f.Complete).OrderByDescending(f => f.Filed).ToList();

    /// <summary>The newest company-facts snapshot, parsed; null when the company has none.</summary>
    public async Task<CompanyFacts?> CompanyFactsAsync(string cik10, CancellationToken ct)
    {
        var newest = catalog.Files($"sec/cik/{cik10}/company/").Where(f => FactsName().IsMatch(f.Key.Name))
            .MaxBy(f => f.Key.Name, StringComparer.Ordinal);
        return newest is null || await archive.ReadAsync(newest.Key, ct) is not { } bytes ? null : CompanyFacts.Parse(bytes);
    }

    /// <summary>A filing's files that readers A and B use: the statement pages, the XBRL instance and FilingSummary. The
    /// primary document and the linkbases stay on disk (reader C reads those itself).</summary>
    public async Task<IFilingDocuments> DocumentsAsync(ArchivedFiling filing, CancellationToken ct)
    {
        var folder = $"sec/cik/{filing.Cik}/filings/{filing.Accession}/";
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in catalog.Files(folder))
        {
            var name = file.Key.Path[folder.Length..];
            if (!ForReaders().IsMatch(name)) continue;
            if (await archive.ReadAsync(file.Key, ct) is { } bytes) files[name] = bytes;
        }
        return new InMemoryFilingDocuments(files);
    }

    [GeneratedRegex(@"^facts-\d{4}-\d{2}-\d{2}\.json$")]
    private static partial Regex FactsName();

    [GeneratedRegex(@"^(R\d+\.htm|FilingSummary\.xml|.*_htm\.xml|.*\d{8}\.xml)$", RegexOptions.IgnoreCase)]
    private static partial Regex ForReaders();
}
