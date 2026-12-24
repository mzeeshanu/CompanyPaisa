using System.Globalization;
using System.Text.Json;

namespace CompanyPaisa.Importer.Sec;

/// <summary>One filing row from EDGAR's pipe-delimited daily index (<c>master.YYYYMMDD.idx</c>).</summary>
public sealed record DailyIndexEntry(long Cik, string CompanyName, string Form, DateOnly DateFiled, string Filename);

/// <summary>
/// Parses SEC EDGAR's daily master index (<c>https://www.sec.gov/Archives/edgar/daily-index/{YYYY}/QTR{Q}/master.{YYYYMMDD}.idx</c>).
/// See <c>docs/sec-daily-feed.md</c> (CP-80).
/// </summary>
public static class DailyIndexParser
{
    /// <summary>Forms that can update a company's financials or executive pay.</summary>
    public static readonly HashSet<string> WatchedForms = new(StringComparer.OrdinalIgnoreCase)
    {
        "10-K", "10-K/A", "10-KT", "10-KT/A",
        "10-Q", "10-Q/A",
        "20-F", "20-F/A",
        "40-F", "40-F/A",
        "DEF 14A", "DEFA14A"
    };

    /// <summary>EDGAR daily master index URL for a calendar date.</summary>
    public static string DailyIndexUrl(DateOnly date)
    {
        var qtr = (date.Month - 1) / 3 + 1;
        return string.Create(CultureInfo.InvariantCulture,
            $"https://www.sec.gov/Archives/edgar/daily-index/{date.Year}/QTR{qtr}/master.{date:yyyyMMdd}.idx");
    }

    /// <summary>The SEC's own list of the index files in a date's quarter.</summary>
    public static string ListingUrl(DateOnly date) =>
        string.Create(CultureInfo.InvariantCulture, $"https://www.sec.gov/Archives/edgar/daily-index/{date.Year}/QTR{(date.Month - 1) / 3 + 1}/index.json");

    /// <summary>
    /// The days a listing has a master index for. Asking for a day without one (weekends, holidays, today) gets a 403, which
    /// can't be told apart from being refused, so the listing is read first.
    /// </summary>
    public static HashSet<DateOnly> ListedDays(string listing)
    {
        var days = new HashSet<DateOnly>();
        using var doc = JsonDocument.Parse(listing);
        foreach (var item in doc.RootElement.GetProperty("directory").GetProperty("item").EnumerateArray())
            if (DateOnly.TryParseExact(item.GetProperty("name").GetString(), "'master.'yyyyMMdd'.idx'", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
                days.Add(day);
        return days;
    }

    /// <summary>
    /// Parses a <c>master.YYYYMMDD.idx</c> file, returning only rows matching <see cref="WatchedForms"/> (unless
    /// <paramref name="watchedOnly"/> is false).
    /// </summary>
    public static List<DailyIndexEntry> Parse(string content, bool watchedOnly = true)
    {
        var entries = new List<DailyIndexEntry>();
        if (string.IsNullOrWhiteSpace(content)) return entries;

        var inBody = false;
        using var reader = new StringReader(content);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (!inBody)
            {
                if (line.StartsWith("---", StringComparison.Ordinal)) inBody = true;
                continue;
            }
            if (line.Length == 0) continue;

            // Format: CIK|Company Name|Form Type|Date Filed|Filename
            var parts = line.Split('|');
            if (parts.Length < 5) continue;
            if (!long.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var cik)) continue;
            var form = parts[2].Trim();
            if (watchedOnly && !WatchedForms.Contains(form)) continue;
            var dateStr = parts[3].Trim();
            if (!DateOnly.TryParseExact(dateStr, ["yyyyMMdd", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var filed))
                continue;

            entries.Add(new DailyIndexEntry(cik, parts[1].Trim(), form, filed, parts[4].Trim()));
        }
        return entries;
    }
}
