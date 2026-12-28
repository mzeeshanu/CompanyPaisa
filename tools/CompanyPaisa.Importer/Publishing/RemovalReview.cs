using System.Globalization;
using System.Text.RegularExpressions;
using CompanyPaisa.Core.Domain;

namespace CompanyPaisa.Importer.Publishing;

/// <summary>A company the site shows that an import no longer has.</summary>
/// <param name="NowId">The id it is published under now, when only its ticker changed.</param>
/// <param name="Unread">Its source couldn't be read this time, which says nothing about the company.</param>
public sealed record RemovedCompany(string CompanyId, string Name, string Reason, string? NowId, bool Unread);

/// <summary>
/// Compares what a market publishes now with what it's about to publish. The refresh of 27 December 2026 dropped 33
/// companies and added 23, so the count hardly moved while Sysco and Woolworths went (CP-206). Every removal is logged
/// with its reason, and too many of them stop the import before anything is replaced.
/// </summary>
public static partial class RemovalReview
{
    public const string LogPath = "data/removed-companies.csv";
    private const string Header = "date,market,company_id,name,reason";

    /// <summary>A reason that describes our reading, not the company.</summary>
    public static bool IsUnread(string reason) => UnreadReason().IsMatch(reason);

    /// <summary>Reasons by company id, from an import's "ID Name: reason" lines.</summary>
    /// <param name="suffix">What the market adds to a ticker to make its id (".L"), when the lines leave it out.</param>
    public static Dictionary<string, string> Reasons(IEnumerable<string> excluded, string suffix = "")
    {
        var reasons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in excluded)
            if (line.IndexOf(' ') is > 0 and var id && line.IndexOf(": ", StringComparison.Ordinal) is > 0 and var at)
                reasons.TryAdd(line[..id] + suffix, line[(at + 2)..]);
        return reasons;
    }

    public static List<RemovedCompany> Compare(IReadOnlyList<Company> published, IEnumerable<FinancialPeriod> publishedPeriods,
        IReadOnlyList<Company> next, IEnumerable<FinancialPeriod> nextPeriods, IReadOnlyDictionary<string, string> reasons)
    {
        var keep = next.Select(c => c.CompanyId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var gone = published.Where(c => !keep.Contains(c.CompanyId)).ToList();
        if (gone.Count == 0) return [];
        var before = published.Select(c => c.CompanyId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var filersBefore = publishedPeriods.Where(p => p.SourceFiling is not null).ToLookup(p => p.CompanyId, p => Filer(p.SourceFiling!), StringComparer.OrdinalIgnoreCase);
        var idByFiler = nextPeriods.Where(p => p.SourceFiling is not null && !before.Contains(p.CompanyId))
            .Select(p => (Filer: Filer(p.SourceFiling!), p.CompanyId)).Where(p => p.Filer is not null)
            .DistinctBy(p => p.Filer).ToDictionary(p => p.Filer!, p => p.CompanyId);
        return gone.Select(c =>
        {
            var now = filersBefore[c.CompanyId].Where(f => f is not null).Select(f => idByFiler.GetValueOrDefault(f!)).FirstOrDefault(id => id is not null);
            var reason = now is not null ? $"now published as {now}" : reasons.GetValueOrDefault(c.CompanyId) ?? "no longer on the list this market is built from";
            return new RemovedCompany(c.CompanyId, c.Name, reason, now, now is null && IsUnread(reason));
        }).OrderBy(r => r.CompanyId, StringComparer.Ordinal).ToList();
    }

    /// <summary>Why this import must not replace the published market, or null when it may.</summary>
    public static string? Refusal(IReadOnlyList<RemovedCompany> removed, int published, int maxUnread, double maxPercent)
    {
        var unread = removed.Where(r => r.Unread).ToList();
        if (unread.Count > maxUnread)
            return $"{unread.Count} published companies would go only because their source couldn't be read (at most {maxUnread}, Importer:Output:MaxUnreadRemovals): {List(unread)}";
        var gone = removed.Where(r => r.NowId is null).ToList();
        // A small market may lose a few at any time.
        var allowed = Math.Max(10, published * maxPercent / 100);
        return gone.Count <= allowed ? null
            : string.Create(CultureInfo.InvariantCulture, $"{gone.Count} of {published} published companies would go, more than {maxPercent}% (Importer:Output:MaxRemovedPercent): {List(gone)}");
    }

    /// <summary>Adds the removals to the log the monthly refresh publishes with the data.</summary>
    public static void Append(string path, DateOnly day, string market, IReadOnlyList<RemovedCompany> removed)
    {
        if (removed.Count == 0) return;
        if (!File.Exists(path)) File.WriteAllText(path, Header + "\n");
        File.AppendAllLines(path, removed.Select(r => string.Join(',', day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), market,
            Quote(r.CompanyId), Quote(r.Name), Quote(r.Reason))));
    }

    private static string List(IReadOnlyList<RemovedCompany> removed) =>
        string.Join("; ", removed.Take(40).Select(r => $"{r.CompanyId} {r.Name} ({r.Reason})")) + (removed.Count > 40 ? "; …" : "");

    private static string Quote(string s) => s.AsSpan().IndexOfAny(",\"\n") < 0 ? s : $"\"{s.Replace("\"", "\"\"")}\"";

    /// <summary>The SEC CIK or the LEI in a report's address.</summary>
    private static string? Filer(string url) => FilerInAddress().Match(url) is { Success: true } m ? m.Groups[1].Value : null;

    [GeneratedRegex(@"(?:/edgar/data/|filings\.xbrl\.org/)([^/]+)/")] private static partial Regex FilerInAddress();

    [GeneratedRegex("couldn't be read|no company record|unknown post(al )?code|no address found|not placed|layout not recognised|" +
                    "no annual report found|no revenue and profit read|no revenue data in XBRL|no ESEF annual reports|no revenue in its tagged|town not found|no website known",
        RegexOptions.IgnoreCase)]
    private static partial Regex UnreadReason();
}
