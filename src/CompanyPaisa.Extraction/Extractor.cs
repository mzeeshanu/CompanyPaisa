using CompanyPaisa.Archive;
using CompanyPaisa.Extraction.Statements;
using Microsoft.Extensions.Logging;

namespace CompanyPaisa.Extraction;

/// <summary>What extracting one company did.</summary>
public sealed record CompanyExtractResult(string Cik, int Filings, IReadOnlyDictionary<string, int> ReadingsByReader, IReadOnlyList<string> Problems);

/// <summary>Runs every registered in-process reader (A and B) over a company's archived annual reports.</summary>
public interface IExtractor
{
    Task<CompanyExtractResult> ExtractCompanyAsync(string cik, CancellationToken ct = default);
}

/// <summary>
/// The shell around the readers: load a company's filings from the archive, give each to every reader, and replace
/// that company's readings in facts.db. A reader that throws on one filing is reported and the rest carry on.
/// </summary>
public sealed class Extractor(ArchiveFilings archive, IEnumerable<IFactReader> readers, IFactsStore store, TimeProvider clock,
    ILogger<Extractor> logger) : IExtractor
{
    public async Task<CompanyExtractResult> ExtractCompanyAsync(string cik, CancellationToken ct = default)
    {
        var cik10 = long.Parse(cik).ToString("D10");
        var filings = archive.FilingsOf(cik10);
        var facts = await archive.CompanyFactsAsync(cik10, ct);
        var byReader = readers.ToDictionary(r => r.Name, _ => new List<Reading>());
        var problems = new List<string>();
        foreach (var filing in filings)
        {
            ct.ThrowIfCancellationRequested();
            var input = new FilingInput(cik10, filing.Accession, filing.Form, filing.Filed, await archive.DocumentsAsync(filing, ct), facts);
            foreach (var reader in readers)
            {
                try { byReader[reader.Name].AddRange(reader.Read(input)); }
                catch (Exception e) when (e is FormatException or System.Xml.XmlException or System.Text.Json.JsonException
                                              or InvalidOperationException or ArgumentException or OverflowException)
                {
                    problems.Add($"reader {reader.Name}, {filing.Accession}: {e.GetType().Name}: {e.Message}");
                    logger.LogWarning("Reader {Reader} failed on {Accession}: {Message}", reader.Name, filing.Accession, e.Message);
                }
            }
        }
        var now = clock.GetUtcNow();
        foreach (var (name, readings) in byReader) store.Replace(name, cik10, readings, now);
        return new CompanyExtractResult(cik10, filings.Count, byReader.ToDictionary(kv => kv.Key, kv => kv.Value.Count), problems);
    }
}
