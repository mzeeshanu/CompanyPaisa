namespace CompanyPaisa.Importer.Sec;

/// <summary>
/// Finds companies that now file under a new SEC filer ID: the ticker is published with one filer's figures while the
/// SEC's ticker file gives it to another, and that one filed the notice a successor must file (8-K12B, 8-K12G3 or
/// 8-K15D5). In December 2026 Sysco and Brookfield did this in one month and fell off the site (CP-206). A ticker that
/// simply went to an unrelated company has no such notice.
/// </summary>
internal static class SuccessorLinks
{
    private static readonly HashSet<string> Notices = new(["8-K12B", "8-K12G3", "8-K15D5"], StringComparer.OrdinalIgnoreCase);

    internal static bool IsSuccessor(SecCompany company) =>
        company.Filings.Any(f => Notices.Contains(f.Form.EndsWith("/A", StringComparison.OrdinalIgnoreCase) ? f.Form[..^2] : f.Form));

    /// <summary>New filer ID → the one it replaced. Links set by hand come first.</summary>
    /// <param name="published">Each published filer ID and its company (SqliteDataStore.ReadMarketCiks).</param>
    public static async Task<Dictionary<long, long>> FindAsync(IEdgarService edgar, IReadOnlyDictionary<long, long> byHand,
        IReadOnlyDictionary<long, string> published, DateOnly filingsSince, CancellationToken ct)
    {
        var links = byHand.ToDictionary(p => p.Key, p => p.Value);
        foreach (var company in published.GroupBy(p => p.Value, p => p.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (await edgar.FindCikByTickerAsync(company.Key, ct) is not { } now || links.ContainsKey(now)) continue;
            var earlier = company.Where(cik => cik != now).ToList();
            if (earlier.Count == 0) continue;
            // Filer IDs are given out in order, so the highest is the latest the company had before this one.
            if (await edgar.GetCompanyAsync(now, filingsSince, ct) is { } sec && IsSuccessor(sec)) links[now] = earlier.Max();
        }
        return links;
    }
}
