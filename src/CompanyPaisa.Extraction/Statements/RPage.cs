using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace CompanyPaisa.Extraction.Statements;

/// <summary>One column of a statement page: the period it covers.</summary>
/// <param name="Months">The period's length as the header gives it ("12 Months Ended" = 12; "52 Weeks Ended" = 12).</param>
/// <param name="End">The period's last day.</param>
public sealed record RColumn(int Months, DateOnly End);

/// <summary>One line of a statement page.</summary>
/// <param name="Label">The line's label as printed.</param>
/// <param name="Concept">The line's XBRL concept as prefix:Name (e.g. us-gaap:Revenues), or "" when the page doesn't say.</param>
/// <param name="Values">One per column, already multiplied by the page's scale; null where the cell is empty.</param>
public sealed record RRow(string Label, string Concept, IReadOnlyList<decimal?> Values);

/// <summary>
/// A rendered statement page (R3.htm and the like) as the SEC's viewer shows it: the title, the currency and scale from
/// the header ("USD ($) … $ in Millions"), the period columns, and the lines in order. Rows after the first
/// "[Member]" heading are a breakdown by segment or class, not the consolidated statement, and are left out.
/// </summary>
public sealed partial record RPage(string Title, string? Currency, decimal Scale, IReadOnlyList<RColumn> Columns, IReadOnlyList<RRow> Rows)
{
    public static RPage Parse(string html)
    {
        var tableStart = html.IndexOf("<table", StringComparison.OrdinalIgnoreCase);
        var body = tableStart >= 0 ? html[tableStart..] : html;
        var rows = RowTag().Matches(body).Select(m => m.Groups[1].Value).ToList();

        // Header: the title cell, then period groups ("12 Months Ended", colspan n), then a row of dates.
        string title = "";
        var groups = new List<(string Text, int Span)>();
        var dates = new List<string>();
        var firstDataRow = 0;
        for (var i = 0; i < rows.Count; i++)
        {
            var heads = HeadCell().Matches(rows[i]).ToList();
            if (heads.Count == 0) { firstDataRow = i; break; }
            foreach (var h in heads)
            {
                var cls = h.Groups["cls"].Value;
                var text = Text(h.Groups["body"].Value);
                var span = int.TryParse(h.Groups["span"].Value, out var n) ? n : 1;
                if (cls == "tl") title = text;
                else if (PeriodText().IsMatch(text) && DateText().IsMatch(text))
                {
                    groups.Add((text, 1));   // "12 Months Ended Dec. 31, 2024" in one cell
                    dates.Add(DateText().Match(text).Value);
                }
                else if (DateText().IsMatch(text)) dates.Add(DateText().Match(text).Value);
                else groups.Add((text, span));
            }
            firstDataRow = i + 1;
        }

        var columns = new List<RColumn>();
        var groupOfColumn = groups.SelectMany(g => Enumerable.Repeat(g.Text, g.Span)).ToList();
        for (var c = 0; c < dates.Count; c++)
        {
            var group = c < groupOfColumn.Count ? groupOfColumn[c] : "";
            if (ParseDate(dates[c]) is { } end) columns.Add(new RColumn(MonthsOf(group), end));
        }

        var (currency, scale) = Units(title);
        var lines = new List<RRow>();
        foreach (var row in rows.Skip(firstDataRow))
        {
            var cells = DataCell().Matches(row).ToList();
            if (cells.Count == 0) continue;
            var label = Text(cells[0].Groups["body"].Value);
            // A breakdown heading: "Products [Member]", or a row whose reference names an axis member ("…Axis=…Member").
            if (label.Contains("[Member]", StringComparison.Ordinal) || cells[0].Groups["body"].Value.Contains("Axis=", StringComparison.Ordinal)) break;
            var concept = Defref().Match(cells[0].Groups["body"].Value) is { Success: true } d ? Concept(d.Groups[1].Value) : "";
            // Value cells only ("num", "nump", "text"): pages put footnote cells ("th", "fn") beside and between them.
            var values = cells.Skip(1).Where(c => ValueCell().IsMatch(c.Groups["attrs"].Value))
                .Take(columns.Count).Select(c => Number(Text(c.Groups["body"].Value), scale)).ToList();
            lines.Add(new RRow(label, concept, values));
        }
        return new RPage(title, currency, scale, columns, lines);
    }

    /// <summary>"us-gaap_NetIncomeLoss" → "us-gaap:NetIncomeLoss" (the prefix is everything before the first underscore).</summary>
    internal static string Concept(string defref)
    {
        var i = defref.IndexOf('_');
        return i > 0 ? defref[..i] + ":" + defref[(i + 1)..] : defref;
    }

    /// <summary>The title's unit note: "USD ($) … $ in Millions" → (USD, 1,000,000). No note means units as shown.</summary>
    internal static (string? Currency, decimal Scale) Units(string title)
    {
        var currency = CurrencyCode().Match(title) is { Success: true } m ? m.Groups[1].Value : null;
        // The scale note for money is the one after the currency symbol ("$ in Millions"); "shares in Thousands" isn't it.
        decimal scale = 1;
        foreach (Match s in ScaleNote().Matches(title))
        {
            if (s.Groups["what"].Value.Contains("share", StringComparison.OrdinalIgnoreCase)) continue;
            scale = s.Groups["scale"].Value.ToLowerInvariant() switch { "thousands" => 1_000m, "millions" => 1_000_000m, "billions" => 1_000_000_000m, _ => 1m };
        }
        return (currency, scale);
    }

    internal static int MonthsOf(string group)
    {
        if (MonthsText().Match(group) is { Success: true } m) return int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        if (WeeksText().Match(group) is { Success: true } w) return (int)Math.Round(int.Parse(w.Groups[1].Value, CultureInfo.InvariantCulture) / 4.345);
        return 0;
    }

    /// <summary>"$ 416,161" → 416161 × scale; "(321)" → −321 × scale; blank or text → null.</summary>
    internal static decimal? Number(string cell, decimal scale)
    {
        var s = cell.Replace("$", "").Replace(",", "").Replace("€", "").Replace("£", "").Trim();
        var negative = s.StartsWith('(') && s.EndsWith(')');
        s = s.Trim('(', ')').Trim();
        if (!decimal.TryParse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var v)) return null;
        return (negative ? -v : v) * scale;
    }

    private static DateOnly? ParseDate(string s)
    {
        string[] formats = ["MMM. d, yyyy", "MMM d, yyyy", "MMMM d, yyyy", "MMM. dd, yyyy", "MMM dd, yyyy"];
        var t = s.Replace("Sept.", "Sep.");
        return DateOnly.TryParseExact(t, formats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var d) ? d : null;
    }

    private static string Text(string html) =>
        WebUtility.HtmlDecode(Tag().Replace(html.Replace("<br>", " ", StringComparison.OrdinalIgnoreCase), " "))
            .Replace('\u00a0', ' ').Trim() is var t ? Spaces().Replace(t, " ") : "";

    [GeneratedRegex(@"<tr[^>]*>(.*?)</tr>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex RowTag();
    [GeneratedRegex(@"<th\s+class=""(?<cls>t[lh])""(?:[^>]*?colspan=""(?<span>\d+)"")?[^>]*>(?<body>.*?)</th>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex HeadCell();
    [GeneratedRegex(@"<td(?<attrs>[^>]*)>(?<body>.*?)</td>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex DataCell();
    [GeneratedRegex(@"\bclass=""\s*(num\w*|text)\b", RegexOptions.IgnoreCase)]
    private static partial Regex ValueCell();
    [GeneratedRegex(@"defref_([A-Za-z0-9\-]+_[A-Za-z0-9_]+)")]
    private static partial Regex Defref();
    [GeneratedRegex(@"[A-Z][a-z]{2,8}\.? \d{1,2}, \d{4}")]
    private static partial Regex DateText();
    [GeneratedRegex(@"(Months|Weeks) Ended", RegexOptions.IgnoreCase)]
    private static partial Regex PeriodText();
    [GeneratedRegex(@"(\d+) Months? Ended", RegexOptions.IgnoreCase)]
    private static partial Regex MonthsText();
    [GeneratedRegex(@"(\d+) Weeks? Ended", RegexOptions.IgnoreCase)]
    private static partial Regex WeeksText();
    [GeneratedRegex(@"\b([A-Z]{3}) \(")]
    private static partial Regex CurrencyCode();
    [GeneratedRegex(@"(?<what>[^,]*?)\bin (?<scale>Thousands|Millions|Billions)", RegexOptions.IgnoreCase)]
    private static partial Regex ScaleNote();
    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tag();
    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
