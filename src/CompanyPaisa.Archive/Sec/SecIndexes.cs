using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace CompanyPaisa.Archive.Sec;

/// <summary>One filing as the SEC's submissions index lists it.</summary>
public sealed record SecFilingRef(string Accession, string Form, DateOnly Filed, DateOnly? ReportDate, string PrimaryDocument);

/// <summary>A company's submissions index: its filings, and the older pages to fetch when the recent list doesn't reach back far enough.</summary>
public sealed record SecSubmissions(string Cik, string Name, IReadOnlyList<SecFilingRef> Filings, IReadOnlyList<SecOlderPage> OlderPages);

public sealed record SecOlderPage(string Name, DateOnly From, DateOnly To);

/// <summary>A statement page in a filing's FilingSummary.xml.</summary>
public sealed record SecReport(string HtmlFileName, string ShortName, string MenuCategory);

/// <summary>
/// Pure readers of the SEC's index formats, and the choices made from them (which filings, which files). No I/O, so each
/// is unit-tested on real index files kept in the tests.
/// </summary>
public static partial class SecIndexes
{
    public static string Cik10(string cik) => long.Parse(cik, CultureInfo.InvariantCulture).ToString("D10", CultureInfo.InvariantCulture);
    public static string CikPlain(string cik) => long.Parse(cik, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

    public static Uri SubmissionsUrl(string cik) => new($"https://data.sec.gov/submissions/CIK{Cik10(cik)}.json");
    public static Uri OlderSubmissionsUrl(string pageName) => new($"https://data.sec.gov/submissions/{pageName}");
    public static Uri CompanyFactsUrl(string cik) => new($"https://data.sec.gov/api/xbrl/companyfacts/CIK{Cik10(cik)}.json");
    public static Uri FilingFolderUrl(string cik, string accession) =>
        new($"https://www.sec.gov/Archives/edgar/data/{CikPlain(cik)}/{accession.Replace("-", "")}/");
    public static Uri FilingIndexUrl(string cik, string accession) => new(FilingFolderUrl(cik, accession), "index.json");
    public static Uri FilingFileUrl(string cik, string accession, string name) => new(FilingFolderUrl(cik, accession), Uri.EscapeDataString(name));

    /// <summary>Reads data.sec.gov/submissions/CIK##########.json (the main file: "filings.recent" plus "filings.files").</summary>
    public static SecSubmissions ParseSubmissions(byte[] json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var cik = root.TryGetProperty("cik", out var c) ? c.ToString() : "";
        var name = root.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
        var filings = root.GetProperty("filings");
        var older = new List<SecOlderPage>();
        if (filings.TryGetProperty("files", out var files))
            foreach (var f in files.EnumerateArray())
                older.Add(new SecOlderPage(f.GetProperty("name").GetString()!,
                    ParseDate(f.GetProperty("filingFrom").GetString())!.Value, ParseDate(f.GetProperty("filingTo").GetString())!.Value));
        return new SecSubmissions(cik, name, ParseFilingColumns(filings.GetProperty("recent")), older);
    }

    /// <summary>Reads an older page (CIK##########-submissions-001.json): the same columns as "recent", at the top level.</summary>
    public static IReadOnlyList<SecFilingRef> ParseOlderPage(byte[] json)
    {
        using var doc = JsonDocument.Parse(json);
        return ParseFilingColumns(doc.RootElement);
    }

    /// <summary>The older pages that hold filings on or after <paramref name="since"/>.</summary>
    public static IEnumerable<SecOlderPage> PagesReaching(SecSubmissions submissions, DateOnly since) =>
        submissions.OlderPages.Where(p => p.To >= since);

    /// <summary>The filings to archive: the listed forms, filed on or after <paramref name="since"/>, newest first, each accession once.</summary>
    public static IReadOnlyList<SecFilingRef> SelectFilings(IEnumerable<SecFilingRef> filings, IReadOnlyCollection<string> forms, DateOnly since) =>
        filings.Where(f => f.Filed >= since && forms.Contains(f.Form, StringComparer.OrdinalIgnoreCase))
            .DistinctBy(f => f.Accession)
            .OrderByDescending(f => f.Filed).ThenBy(f => f.Accession, StringComparer.Ordinal)
            .ToList();

    /// <summary>The file names in a filing folder's index.json.</summary>
    public static IReadOnlyList<string> ParseFolderIndex(byte[] json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("directory").GetProperty("item").EnumerateArray()
            .Select(i => i.GetProperty("name").GetString()!)
            .Where(name => !string.IsNullOrEmpty(name))
            .ToList();
    }

    /// <summary>
    /// The XBRL instance in a filing folder. Inline XBRL filings (2019 on) carry an extracted instance "…_htm.xml";
    /// older ones an "…-yyyymmdd.xml" beside the schema and its linkbases (_cal, _def, _lab, _pre), which aren't instances.
    /// </summary>
    public static string? FindXbrlInstance(IReadOnlyList<string> names)
    {
        var extracted = names.FirstOrDefault(n => n.EndsWith("_htm.xml", StringComparison.OrdinalIgnoreCase));
        if (extracted is not null) return extracted;
        return names.Where(n => n.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
                                && !n.Equals("FilingSummary.xml", StringComparison.OrdinalIgnoreCase)
                                && !LinkbaseName().IsMatch(n)
                                && XbrlInstanceName().IsMatch(n))
            .OrderBy(n => n.Length)
            .FirstOrDefault();
    }

    /// <summary>
    /// The XBRL schema and the linkbases a statement is built from (presentation: which lines in which order; label: the
    /// printed names; calculation: which lines add up to which). Small files, but without them a reader sees only loose
    /// facts, not the statement. The definition linkbase isn't needed.
    /// </summary>
    public static IReadOnlyList<string> XbrlStatementFiles(IReadOnlyList<string> names) =>
        names.Where(n => n.EndsWith(".xsd", StringComparison.OrdinalIgnoreCase) || StatementLinkbase().IsMatch(n))
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>The statement pages a FilingSummary.xml lists.</summary>
    public static IReadOnlyList<SecReport> ParseFilingSummary(byte[] xml)
    {
        var doc = XDocument.Parse(System.Text.Encoding.UTF8.GetString(xml));
        return doc.Descendants().Where(e => e.Name.LocalName == "Report")
            .Select(r => new SecReport(
                Value(r, "HtmlFileName") ?? "",
                Value(r, "ShortName") ?? "",
                Value(r, "MenuCategory") ?? ""))
            .Where(r => r.HtmlFileName.Length > 0)
            .ToList();
    }

    /// <summary>
    /// The income statement pages: in the "Statements" menu, named for operations, income, earnings or loss, and not a
    /// balance sheet, cash flow, equity or parenthetical page. Comprehensive income only when nothing else matches
    /// (some companies combine the two). The SEC's renderer files some statements under "Uncategorized" (Coca-Cola's
    /// 2021 income statement, beside a comprehensive income page under "Statements"); one named as a statement counts,
    /// after the "Statements" menu's own.
    /// </summary>
    public static IReadOnlyList<SecReport> IncomeStatementPages(IReadOnlyList<SecReport> reports, int max)
    {
        var income = reports.Where(r => IncomeName().IsMatch(r.ShortName) && !NotIncome().IsMatch(r.ShortName)).ToList();
        var statements = income.Where(r => r.MenuCategory.Equals("Statements", StringComparison.OrdinalIgnoreCase)).ToList();
        var uncategorized = income.Where(r => r.MenuCategory.Equals("Uncategorized", StringComparison.OrdinalIgnoreCase)
                                              && r.ShortName.Contains("statement", StringComparison.OrdinalIgnoreCase)).ToList();
        static bool Plain(SecReport r) => !r.ShortName.Contains("comprehensive", StringComparison.OrdinalIgnoreCase);
        var plain = statements.Where(Plain).Concat(uncategorized.Where(Plain)).ToList();
        return (plain.Count > 0 ? plain : statements.Concat(uncategorized).ToList()).Take(max).ToList();
    }

    private static List<SecFilingRef> ParseFilingColumns(JsonElement columns)
    {
        var accession = Strings(columns, "accessionNumber");
        var form = Strings(columns, "form");
        var filed = Strings(columns, "filingDate");
        var report = Strings(columns, "reportDate");
        var primary = Strings(columns, "primaryDocument");
        var list = new List<SecFilingRef>(accession.Count);
        for (var i = 0; i < accession.Count; i++)
        {
            if (ParseDate(At(filed, i)) is not { } date || string.IsNullOrEmpty(accession[i])) continue;
            list.Add(new SecFilingRef(accession[i]!, At(form, i) ?? "", date, ParseDate(At(report, i)), At(primary, i) ?? ""));
        }
        return list;
    }

    private static List<string?> Strings(JsonElement obj, string name) =>
        obj.TryGetProperty(name, out var arr) && arr.ValueKind == JsonValueKind.Array
            ? arr.EnumerateArray().Select(e => e.ValueKind == JsonValueKind.String ? e.GetString() : null).ToList()
            : [];

    private static string? At(List<string?> list, int i) => i < list.Count ? list[i] : null;

    private static DateOnly? ParseDate(string? s) =>
        DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    private static string? Value(XElement parent, string name) =>
        parent.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value.Trim();

    [GeneratedRegex(@"_(cal|def|lab|pre)\.xml$", RegexOptions.IgnoreCase)]
    private static partial Regex LinkbaseName();

    [GeneratedRegex(@"_(cal|lab|pre)\.xml$", RegexOptions.IgnoreCase)]
    private static partial Regex StatementLinkbase();

    [GeneratedRegex(@"\d{8}\.xml$", RegexOptions.IgnoreCase)]
    private static partial Regex XbrlInstanceName();

    [GeneratedRegex(@"\b(operations?|income|earnings|loss(es)?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex IncomeName();

    [GeneratedRegex(@"parenthetical|balance sheet|cash flow|equity|financial condition|financial position|net assets|changes in", RegexOptions.IgnoreCase)]
    private static partial Regex NotIncome();
}
