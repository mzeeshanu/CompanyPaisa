using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Archive.Sec;

/// <summary>What archiving one company did.</summary>
public sealed record CompanyArchiveResult(string Cik, int FilingsSelected, int FilingsArchived, int FilingsAlreadyComplete, int FilesStored,
    IReadOnlyList<string> Problems);

/// <summary>Archives SEC companies: their submissions index and company facts (dated snapshots) and their annual reports.</summary>
public interface ISecArchiver
{
    Task<CompanyArchiveResult> ArchiveCompanyAsync(string cik, CancellationToken ct = default);
}

/// <summary>
/// The imperative shell around <see cref="SecIndexes"/>: fetch, store, record. Resumable: a filing marked complete in the
/// catalog is never fetched again, and a company's snapshots are taken at most once a day.
/// </summary>
public sealed class SecArchiver(ISecFetcher sec, IArchive archive, IArchiveCatalog catalog, IOptions<ArchiveOptions> options,
    TimeProvider clock, ILogger<SecArchiver> logger) : ISecArchiver
{
    public const string Source = "sec";
    private readonly SecArchiveOptions _options = options.Value.Sec;

    public static string CompanyFolder(string cik) => $"sec/cik/{SecIndexes.Cik10(cik)}";
    public static ArchiveKey SubmissionsKey(string cik, DateOnly day, string? page = null) =>
        new($"{CompanyFolder(cik)}/company/submissions-{day:yyyy-MM-dd}{(page is null ? "" : "-" + page)}.json");
    public static ArchiveKey FactsKey(string cik, DateOnly day) => new($"{CompanyFolder(cik)}/company/facts-{day:yyyy-MM-dd}.json");
    public static ArchiveKey FilingFileKey(string cik, string accession, string name) =>
        new($"{CompanyFolder(cik)}/filings/{accession}/{ArchiveKey.SafeSegment(name)}");

    public async Task<CompanyArchiveResult> ArchiveCompanyAsync(string cik, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var since = today.AddYears(-_options.YearsBack);
        var problems = new List<string>();
        var stored = 0;

        // 1. The submissions index (today's snapshot), and the older pages when the recent list doesn't reach back far enough.
        var (submissionsBytes, fresh) = await FetchAndStoreAsync(SubmissionsKey(cik, today), SecIndexes.SubmissionsUrl(cik), ct);
        if (submissionsBytes is null)
            return new CompanyArchiveResult(cik, 0, 0, 0, 0, ["no submissions index at the SEC"]);
        stored += fresh;
        var submissions = SecIndexes.ParseSubmissions(submissionsBytes);
        var all = new List<SecFilingRef>(submissions.Filings);
        // Big issuers (Goldman Sachs: ~2,000 note filings a page, 39 pages) push their annual reports into the older pages.
        // Those are read once; after a full scan, only pages that reach back to it (with a margin for late listings).
        var cik10 = SecIndexes.Cik10(cik);
        var pagesSince = catalog.LastScan(Source, cik10) is { } scanned && scanned.AddDays(-45) > since ? scanned.AddDays(-45) : since;
        var pagesRead = true;
        foreach (var page in SecIndexes.PagesReaching(submissions, pagesSince))
        {
            var pageId = Path.GetFileNameWithoutExtension(page.Name).Split('-').Last();
            var (bytes, f) = await FetchAndStoreAsync(SubmissionsKey(cik, today, pageId), SecIndexes.OlderSubmissionsUrl(page.Name), ct);
            stored += f;
            if (bytes is null) { problems.Add($"older submissions page {page.Name} not found"); pagesRead = false; }
            else all.AddRange(SecIndexes.ParseOlderPage(bytes));
        }
        // Every filing already in the catalog is visited too, even when its page wasn't read this time: one a past run
        // couldn't finish is tried again, and a finished one gets any file this archiver now keeps that it lacks.
        all.AddRange(catalog.Filings(Source, cik10)
            .Select(f => new SecFilingRef(f.Accession, f.Form, f.Filed, f.ReportDate, f.PrimaryDocument)));

        // 2. Company facts (today's snapshot): what the XBRL frames say now, kept so a later restatement can't erase it.
        var (facts, factsFresh) = await FetchAndStoreAsync(FactsKey(cik, today), SecIndexes.CompanyFactsUrl(cik), ct);
        stored += factsFresh;
        if (facts is null) problems.Add("no company facts at the SEC");

        // 3. Each annual report. One already complete is checked against the archive only (no network) and gets just the
        //    files a newer version of this archiver keeps that it lacks (the XBRL statement files were added later).
        var selected = SecIndexes.SelectFilings(all, _options.EffectiveForms, since);
        int archived = 0, alreadyComplete = 0;
        foreach (var filing in selected)
        {
            ct.ThrowIfCancellationRequested();
            var known = catalog.FindFiling(Source, filing.Accession);
            // A joint filing (one 10-K for two companies) lives in the folder of whichever archived it first; the link
            // records that it is this company's too.
            var owner = known?.Cik ?? cik10;
            if (owner != cik10) catalog.LinkFiling(Source, filing.Accession, cik10);
            try
            {
                var (files, missing) = await ArchiveFilingAsync(owner, filing, ct);
                stored += files;
                if (known is { Complete: true } && files == 0) { alreadyComplete++; continue; }
                archived++;
                catalog.RecordFiling(new ArchivedFiling(Source, owner, filing.Accession, filing.Form, filing.Filed,
                    filing.ReportDate, filing.PrimaryDocument, Complete: true, missing.Count == 0 ? null : string.Join("; ", missing), clock.GetUtcNow()));
            }
            catch (Exception e) when (e is HttpRequestException or ArchiveConflictException or System.Text.Json.JsonException or System.Xml.XmlException)
            {
                // Recorded as incomplete, so the next run tries it again; one bad filing never stops the company.
                problems.Add($"{filing.Accession} ({filing.Form}): {e.Message}");
                catalog.RecordFiling(new ArchivedFiling(Source, owner, filing.Accession, filing.Form, filing.Filed,
                    filing.ReportDate, filing.PrimaryDocument, Complete: false, e.Message, clock.GetUtcNow()));
                logger.LogWarning("CIK {Cik} {Accession}: {Message}", cik, filing.Accession, e.Message);
            }
        }
        if (pagesRead) catalog.RecordScan(Source, cik10, today);
        return new CompanyArchiveResult(cik, selected.Count, archived, alreadyComplete, stored, problems);
    }

    /// <summary>The filing's folder index, primary document, XBRL instance and statement files (schema, presentation,
    /// label and calculation linkbases), FilingSummary and income statement pages.</summary>
    private async Task<(int Stored, List<string> Missing)> ArchiveFilingAsync(string cik, SecFilingRef filing, CancellationToken ct)
    {
        var missing = new List<string>();
        var stored = 0;
        var indexUrl = SecIndexes.FilingIndexUrl(cik, filing.Accession);
        var index = await FetchAndStoreAsync(FilingFileKey(cik, filing.Accession, "index.json"), indexUrl, ct);
        if (index.Bytes is null) { missing.Add("index.json"); return (0, missing); }
        stored += index.Fresh;
        var names = SecIndexes.ParseFolderIndex(index.Bytes);

        var wanted = new List<string>();
        if (filing.PrimaryDocument.Length > 0) wanted.Add(filing.PrimaryDocument);
        if (SecIndexes.FindXbrlInstance(names) is { } instance) wanted.Add(instance);
        wanted.AddRange(SecIndexes.XbrlStatementFiles(names));
        foreach (var name in wanted.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var r = await EnsureStoredAsync(FilingFileKey(cik, filing.Accession, name), SecIndexes.FilingFileUrl(cik, filing.Accession, name), ct);
            if (r is null) missing.Add(name); else stored += r.Value;
        }

        if (names.Contains("FilingSummary.xml", StringComparer.OrdinalIgnoreCase))
        {
            var summary = await FetchAndStoreAsync(FilingFileKey(cik, filing.Accession, "FilingSummary.xml"),
                SecIndexes.FilingFileUrl(cik, filing.Accession, "FilingSummary.xml"), ct);
            if (summary.Bytes is null) missing.Add("FilingSummary.xml");
            else
            {
                stored += summary.Fresh;
                foreach (var page in SecIndexes.IncomeStatementPages(SecIndexes.ParseFilingSummary(summary.Bytes), _options.MaxStatementPages))
                {
                    var r = await EnsureStoredAsync(FilingFileKey(cik, filing.Accession, page.HtmlFileName),
                        SecIndexes.FilingFileUrl(cik, filing.Accession, page.HtmlFileName), ct);
                    if (r is null) missing.Add(page.HtmlFileName); else stored += r.Value;
                }
            }
        }
        return (stored, missing);
    }

    /// <summary>Read from the archive when the key is there (a filing file, or today's snapshot), else fetched and stored.</summary>
    private async Task<(byte[]? Bytes, int Fresh)> FetchAndStoreAsync(ArchiveKey key, Uri url, CancellationToken ct)
    {
        if (archive.Contains(key)) return (await archive.ReadAsync(key, ct), 0);
        var bytes = await sec.GetAsync(url, ct);
        if (bytes is null) return (null, 0);
        await archive.StoreAsync(key, bytes, url.ToString(), ct);
        return (bytes, 1);
    }

    /// <summary>Makes sure the file is archived without reading it back: 0 when it already was, 1 when it was fetched now,
    /// null when the SEC doesn't have it.</summary>
    private async Task<int?> EnsureStoredAsync(ArchiveKey key, Uri url, CancellationToken ct)
    {
        if (archive.Contains(key)) return 0;
        var bytes = await sec.GetAsync(url, ct);
        if (bytes is null) return null;
        await archive.StoreAsync(key, bytes, url.ToString(), ct);
        return 1;
    }
}
