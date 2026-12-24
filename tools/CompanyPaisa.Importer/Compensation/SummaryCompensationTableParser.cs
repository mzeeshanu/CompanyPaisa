using System.Globalization;
using System.Text.RegularExpressions;
using CompanyPaisa.Core.Services;

namespace CompanyPaisa.Importer.Compensation;

/// <summary>One row of a proxy statement's Summary Compensation Table.</summary>
public sealed record CompRow(string Name, string Title, int Year, decimal Salary, decimal Bonus, decimal StockAwards, decimal Other, decimal Total, bool ComponentsVerified);

public interface ICompensationParser
{
    /// <summary>Finds the Summary Compensation Table in a DEF 14A (HTML) and returns its rows.</summary>
    CompParseResult Parse(string html);
}

public sealed record CompParseResult(IReadOnlyList<CompRow> Rows, IReadOnlyList<string> Warnings);

/// <summary>
/// Best-effort parser for the SEC-mandated Summary Compensation Table (Reg S-K Item 402(c)).
/// The table is laid out on a column grid (<see cref="HtmlTableGrid"/>), headers are merged across rows,
/// and each amount is taken from the cells under its header. Names and titles come from the cells left of
/// the Year column and may span several rows. Rows whose components don't add up to the total are kept but flagged.
/// </summary>
public sealed partial class SummaryCompensationTableParser : ICompensationParser
{
    [GeneratedRegex(@"SUMMARY COMPENSATION TABLE(?: FOR (?:FISCAL )?(?:YEAR )?20\d\d)?\s+(?:<[^>]+>\s*)*Change in", RegexOptions.IgnoreCase)]
    private static partial Regex TextHeading();
    // "D.W. Woods", "J.P. Williams, Jr.", "Darren W. Woods" at the end of the text before a person's first row.
    [GeneratedRegex(@"((?:[A-Z]\.\s?)+[A-Z][A-Za-z'\-]+(?:,? (?:Jr|Sr)\.| I{2,3})?|[A-Z][a-z]+(?: [A-Z]\.)? [A-Z][A-Za-z'\-]+(?:,? (?:Jr|Sr)\.| I{2,3})?)$")]
    private static partial Regex TextName();

    private enum Col { Name, Year, Salary, Bonus, Stock, StockSubtotal, Option, NonEquity, Pension, Other, Total, Ignore, Extra }

    private sealed record Span(int Start, int End, Col Kind);

    public CompParseResult Parse(string html)
    {
        var surnames = ExtractNamedExecutivesBySurname(html);
        CompParseResult? best = null;
        var bestScore = 0m;
        foreach (Match t in TablePattern().Matches(html))
        {
            // Cheap pre-check before building the grid.
            if (!t.Value.Contains("alary", StringComparison.OrdinalIgnoreCase) || !t.Value.Contains("otal", StringComparison.OrdinalIgnoreCase)) continue;
            var (result, standard) = ParseTable(HtmlTableGrid.Build(t.Value), surnames);
            if (result is null) continue;
            // The larger table wins, with a head start for one that has the Summary Compensation Table's own "All Other
            // Compensation" column: JPMorgan's proxy first prints its own "performance year" table (salary, cash, RSUs,
            // PSUs) with 16 rows to the real table's 14. Only a head start: a real table whose long header hides that
            // column (Republic Bancorp's, 9 header rows) still beats a 2-row pay-ratio table that has it.
            var score = result.Rows.Count * (standard ? 1.5m : 1m);
            if (best is null || score > bestScore) (best, bestScore) = (result, score);
        }
        return best ?? FromText(html) ?? new CompParseResult([], ["No Summary Compensation Table found."]);
    }

    /// <summary>
    /// A table printed as a picture, with its words given as hidden text (ExxonMobil's proxies: "D.W. Woods 2025 2,058,000
    /// 4,093,000 25,886,250 0 0 0 961,378 32,998,628 Chairman and CEO 2024 …"). Each row is a year and one amount per
    /// column; only rows whose amounts add up to their total are taken, so a misread row can't get in.
    /// </summary>
    internal static CompParseResult? FromText(string html)
    {
        var heading = TextHeading().Match(html);
        if (!heading.Success) return null;
        var text = System.Net.WebUtility.HtmlDecode(Regex.Replace(html.Substring(heading.Index, Math.Min(12_000, html.Length - heading.Index)), "<[^>]+>", " "));
        text = Regex.Replace(text, @"\s+", " ");
        var start = text.IndexOf("Principal Position", StringComparison.OrdinalIgnoreCase);
        if (start < 0) return null;
        var header = text[..start];
        // Item 402's order; a column the company leaves out is missing from the header.
        var columns = new List<Col> { Col.Salary };
        if (header.Contains("Bonus", StringComparison.OrdinalIgnoreCase)) columns.Add(Col.Bonus);
        if (header.Contains("Stock", StringComparison.OrdinalIgnoreCase)) columns.Add(Col.Stock);
        if (header.Contains("Option", StringComparison.OrdinalIgnoreCase)) columns.Add(Col.Option);
        if (header.Contains("Non-Equity", StringComparison.OrdinalIgnoreCase)) columns.Add(Col.NonEquity);
        if (header.Contains("Pension", StringComparison.OrdinalIgnoreCase)) columns.Add(Col.Pension);
        columns.Add(Col.Other);
        columns.Add(Col.Total);

        var amount = @"(?:\(?[\d,]+\)?|—|–|-)";
        var row = new Regex($@"\b(20\d\d)((?:\s+{amount}){{{columns.Count}}})(?=\s|$)");
        var rows = new List<CompRow>();
        var warnings = new List<string>();
        int? newestYear = null;
        string? name = null, title = "";
        var position = start + "Principal Position".Length;
        foreach (Match m in row.Matches(text, position))
        {
            var between = text[position..m.Index].Trim();
            // A long run of words after the rows is the end of the table; it starts with the last person's title.
            if (rows.Count > 0 && between.Length > 200) { title = (title + " " + TitleBeforeHeading(between)).Trim(); break; }
            position = m.Index + m.Length;
            var year = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            var values = m.Groups[2].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Amount).ToList();
            newestYear ??= year;
            if (year == newestYear)
            {
                // A new person: their name ends the text since the last row; anything before it is the last one's title.
                var found = TextName().Match(between);
                if (!found.Success) { name = null; continue; }
                if (rows.Count > 0 && name is not null) rows = Retitle(rows, name, (title + " " + between[..found.Index]).Trim());
                name = found.Groups[1].Value.Trim();
                title = "";
            }
            else if (name is not null) title = (title + " " + between).Trim();
            if (name is null) continue;

            var v = columns.Zip(values).ToDictionary(x => x.First, x => x.Second);
            var total = v[Col.Total];
            var stock = v.GetValueOrDefault(Col.Stock) + v.GetValueOrDefault(Col.Option);
            var other = v.GetValueOrDefault(Col.NonEquity) + v.GetValueOrDefault(Col.Pension) + v[Col.Other];
            var salary = v[Col.Salary];
            var bonus = v.GetValueOrDefault(Col.Bonus);
            if (total <= 0 || Math.Abs(salary + bonus + stock + other - total) > Math.Max(2, total * 0.001m)) continue;
            rows.Add(new CompRow(name, title, year, salary, bonus, stock, other, total, true));
        }
        if (rows.Count > 0 && name is not null) rows = Retitle(rows, name, title!);
        return rows.Count == 0 ? null : new CompParseResult(rows, warnings);

        static List<CompRow> Retitle(List<CompRow> rows, string person, string title) =>
            rows.Select(r => r.Name == person && r.Title.Length == 0 ? r with { Title = title } : r).ToList();

        // "Senior President, ExxonMobil Global Operations COMPENSATION ADJUSTED FOR …": up to the next heading in capitals.
        static string TitleBeforeHeading(string text)
        {
            var heading = Regex.Match(text, @"\b[A-Z]{3,}\s+[A-Z]{3,}\b");
            var title = heading.Success ? text[..heading.Index] : "";
            return title.Length <= 120 ? title.Trim() : "";
        }

        static decimal Amount(string s) => s is "—" or "–" or "-" ? 0
            : decimal.Parse(s.Trim('(', ')').Replace(",", ""), CultureInfo.InvariantCulture);
    }

    /// <summary>Diagnostics: how each candidate table's header was understood (used by --debug-proxy).</summary>
    public static IEnumerable<string> Describe(string html)
    {
        foreach (Match t in TablePattern().Matches(html))
        {
            if (!t.Value.Contains("alary", StringComparison.OrdinalIgnoreCase) || !t.Value.Contains("otal", StringComparison.OrdinalIgnoreCase)) continue;
            var grid = HtmlTableGrid.Build(t.Value);
            var firstData = grid.FindIndex(IsDataRow);
            yield return $"--- table: {grid.Count} rows, first data row {firstData}";
            foreach (var row in grid.Take(Math.Max(0, firstData) + 2))
                yield return "  " + string.Join(" | ", row.Select(c => $"[{c.Start}-{c.End}] {c.Text}"));
        }
    }

    private static (CompParseResult? Result, bool Standard) ParseTable(List<List<GridCell>> grid, IReadOnlyDictionary<string, string> surnames)
    {
        var firstData = grid.FindIndex(IsDataRow);
        if (firstData <= 0) return (null, false);
        // Header rows are the ones with header words; anything after them (e.g. a name on its own line) is data.
        var lastHeader = grid.Take(firstData).ToList().FindLastIndex(r => r.Any(c => HeaderWord().IsMatch(c.Text)));
        if (lastHeader < 0) return (null, false);
        var dataStart = lastHeader + 1;

        // Merge header text per grid column (headers are often split over 2-3 rows).
        var header = grid.Take(dataStart).TakeLast(4).Where(r => r.Any(c => HeaderWord().IsMatch(c.Text))).ToList();
        var width = grid.Max(r => r.Count == 0 ? 0 : r.Max(c => c.End)) + 1;
        // A caption across most of the table ("Summary Compensation Table for 2025 ($)" over NCR Voyix's columns) names no
        // column; read into each, it hid the "Year" heading.
        bool Caption(GridCell c) => c.End - c.Start + 1 > width / 2;
        var colText = Enumerable.Range(0, width)
            .Select(i => string.Join(" ", header.SelectMany(r => r.Where(c => c.Overlaps(i, i) && c.Text.Length > 0 && !Caption(c)).Select(c => c.Text)).Distinct()))
            .ToList();
        var all = string.Join(" ", colText);
        if (!SalaryWord().IsMatch(all) || !TotalWord().IsMatch(all) || !NameWord().IsMatch(all)) return (null, false);

        var spans = new List<Span>();
        for (var i = 0; i < width;)
        {
            var j = i;
            while (j + 1 < width && colText[j + 1] == colText[i]) j++;
            if (colText[i].Length > 0) spans.Add(new Span(i, j, Classify(colText[i])));
            i = j + 1;
        }
        var year = spans.FirstOrDefault(s => s.Kind == Col.Year);
        if (year is null || !spans.Any(s => s.Kind == Col.Total)) return (null, false);
        var amounts = spans.Where(s => s.Start > year.End && s.Kind is not (Col.Ignore or Col.Name or Col.Year)).ToList();
        if (!amounts.Any(s => s.Kind == Col.Total)) return (null, false);
        // Columns after the first total are the filer's own extra totals (with / without cancelled awards, Cisco's "Total as
        // Adjusted for Alternative Stock Award Values", Figma's "2024 Total Excluding Amounts Relating to May 2024 RSU
        // Release"): never part of the reported total. Kept, marked, so a row can still be read in column order.
        var firstTotal = amounts.IndexOf(amounts.First(s => s.Kind == Col.Total));
        amounts = amounts.Select((s, i) => i > firstTotal ? s with { Kind = Col.Extra } : s).ToList();
        // Stock awards split into sub-columns with their own subtotal: use the subtotal only.
        if (amounts.Any(s => s.Kind == Col.StockSubtotal))
            amounts = amounts.Where(s => s.Kind != Col.Stock).Select(s => s.Kind == Col.StockSubtotal ? s with { Kind = Col.Stock } : s).ToList();

        // "All Other Compensation": a column only Item 402's table has (JPMorgan's own table and pay-ratio tables don't).
        var standard = amounts.Any(a => a.Kind == Col.Other);
        return (ParseRows(grid.Skip(dataStart).ToList(), year, amounts, surnames), standard);
    }

    private static CompParseResult ParseRows(List<List<GridCell>> rows, Span year, List<Span> amounts, IReadOnlyDictionary<string, string> surnames)
    {
        var warnings = new List<string>();
        var output = new List<CompRow>();
        string? name = null;
        var title = "";
        var justStarted = false;
        var personRows = new List<(int Year, Dictionary<Col, decimal> Values)>();
        var lastYear = int.MaxValue;

        void Flush()
        {
            if (name is not null)
                foreach (var (y, values) in personRows)
                {
                    var row = ToRow(name, CleanTitle(title), y, values, warnings);
                    if (row is not null) output.Add(row);
                }
            name = null; title = ""; personRows.Clear(); justStarted = false;
        }

        foreach (var row in rows)
        {
            var yearCell = row.FirstOrDefault(c => c.Overlaps(year.Start, year.End) && YearCell().IsMatch(c.Text))
                           ?? row.FirstOrDefault(c => YearCell().IsMatch(c.Text));
            var textCells = yearCell is null ? row : row.Where(c => c.End < yearCell.Start);
            var text = string.Join(" ", textCells.Select(c => c.Text).Where(s => s.Length > 0 && !Footnote().IsMatch(s) && ParseAmount(s) is null && s != "$"));

            if (yearCell is null)
            {
                if (text.Length == 0) continue;
                var resolved = ResolveHonorificSurname(text, surnames);
                // A name on its own line starts a new person; anything else continues the current title.
                var (candidate, rest) = SplitNameAndTitle(resolved);
                if (IsPlausibleName(candidate) && (name is null || personRows.Count > 0))
                {
                    var claimsPending = name is null && personRows.Count > 0;   // name printed below its first row
                    if (name is not null) Flush();
                    name = candidate; title = rest; justStarted = !claimsPending;
                }
                else if (name is not null) title += " " + text;
                continue;
            }

            var y = int.Parse(YearCell().Match(yearCell.Text).Groups[1].Value, CultureInfo.InvariantCulture);
            var values = ReadAmounts(row, yearCell, amounts);

            // Some filers put the name on the 2nd row of a person's block: a year row with no text that isn't
            // older than the previous one starts a nameless block that the next name will claim.
            if (text.Length == 0 && name is not null && y >= lastYear && !justStarted) Flush();

            var rowResolved = text.Length > 0 ? ResolveHonorificSurname(text, surnames) : "";
            var (rowCandidate, rowRest) = text.Length > 0 ? SplitNameAndTitle(rowResolved) : ("", "");
            // Mid-block, only "Mr. Harris" resolved to a named executive is someone new. Any other text there continues the
            // title over the next year's row, and "Counsel and" or "Global Operations" looks like a name too.
            var isDifferentPerson = name is not null && rowResolved != text && IsPlausibleName(rowCandidate) &&
                                    !rowCandidate.Equals(name, StringComparison.OrdinalIgnoreCase);
            var startsNewPerson = text.Length > 0 && !justStarted && (name is null || y >= lastYear || isDifferentPerson);
            if (startsNewPerson)
            {
                if (IsPlausibleName(rowCandidate))
                {
                    if (name is not null) Flush();
                    name = rowCandidate; title = rowRest;      // keeps any nameless rows collected just before
                }
                else if (name is not null) title += " " + text;
            }
            else if (text.Length > 0) title += " " + text;

            if (values.Values.Any(v => v != 0)) personRows.Add((y, values));
            justStarted = false;
            lastYear = y;
        }
        Flush();
        return new CompParseResult(output, warnings);
    }

    /// <summary>
    /// Two ways to read a row's amounts: by grid position under each header, or in order (ignoring "$",
    /// footnotes and blanks) when the row has extra cells the header doesn't. Prefer whichever adds up to the total.
    /// </summary>
    private static Dictionary<Col, decimal> ReadAmounts(List<GridCell> row, GridCell yearCell, List<Span> amounts)
    {
        var byPosition = new Dictionary<Col, decimal>();
        foreach (var span in amounts.Where(a => a.Kind != Col.Extra))
        {
            var v = row.Where(c => c.Overlaps(span.Start, span.End)).Select(c => ParseAmount(c.Text)).FirstOrDefault(a => a is not null) ?? 0;
            byPosition[span.Kind] = byPosition.GetValueOrDefault(span.Kind) + v;
        }
        if (AddsUp(byPosition)) return byPosition;

        var sequence = row.Where(c => c.Start > yearCell.End)
            .Select(c => c.Text.Trim())
            // A bare "6" in its own cell is a footnote marker, not six dollars (PROG's 2026 proxy shifted every column that way).
            .Where(s => s.Length > 0 && s != "$" && !Footnote().IsMatch(s) && !BareFootnote().IsMatch(s))
            .Select(ParseAmount).Where(a => a is not null).Select(a => a!.Value).ToList();
        // The extra columns at the end can be blank or "N/A" in a row, so the row may stop at the reported total.
        var reported = amounts.Count(a => a.Kind != Col.Extra);
        if (sequence.Count == amounts.Count || sequence.Count == reported)
        {
            var inOrder = new Dictionary<Col, decimal>();
            for (var i = 0; i < reported; i++) inOrder[amounts[i].Kind] = inOrder.GetValueOrDefault(amounts[i].Kind) + sequence[i];
            if (AddsUp(inOrder) || byPosition.GetValueOrDefault(Col.Total) <= 0) return inOrder;
        }
        if (byPosition.GetValueOrDefault(Col.Total) <= 0 && sequence.Count > 0)
            // At least keep the total: the last reported column (the extra totals come after it).
            byPosition[Col.Total] = sequence.Count >= reported ? sequence[reported - 1] : sequence[^1];
        return byPosition;
    }

    private static bool AddsUp(Dictionary<Col, decimal> v)
    {
        var total = v.GetValueOrDefault(Col.Total);
        var sum = v.Where(kv => kv.Key != Col.Total).Sum(kv => kv.Value);
        return total > 0 && Math.Abs(sum - total) <= Math.Max(2, total * 0.01m);
    }

    private static CompRow? ToRow(string name, string title, int year, Dictionary<Col, decimal> v, List<string> warnings)
    {
        var total = v.GetValueOrDefault(Col.Total);
        if (total <= 0) return null;
        var salary = v.GetValueOrDefault(Col.Salary);
        var bonus = v.GetValueOrDefault(Col.Bonus);
        var stock = v.GetValueOrDefault(Col.Stock) + v.GetValueOrDefault(Col.Option);
        var other = v.GetValueOrDefault(Col.NonEquity) + v.GetValueOrDefault(Col.Pension) + v.GetValueOrDefault(Col.Other);
        var sum = salary + bonus + stock + other;
        var verified = Math.Abs(sum - total) <= Math.Max(2, total * 0.01m);
        if (!verified)
        {
            warnings.Add($"{name} {year}: components {sum:N0} ≠ total {total:N0}; difference shown as Other.");
            // The Total column is authoritative. Keep the pieces we trust and make the rest add up to it.
            if (sum > total) { stock = Math.Max(0, Math.Min(stock, total - salary - bonus)); if (salary + bonus > total) { salary = Math.Min(salary, total); bonus = 0; stock = 0; } }
            other = Math.Max(0, total - salary - bonus - stock);
        }
        return new CompRow(name, title, year, salary, bonus, stock, other, total, verified);
    }

    internal static (string Name, string Title) SplitNameAndTitle(string raw)
    {
        // "Todd King 5 Chief Legal Officer": a bare footnote number after the name.
        var text = InlineBareFootnote().Replace(FootnoteInline().Replace(raw, " "), " ");
        text = TrailingNumber().Replace(HonorificPrefix().Replace(Spaces().Replace(text, " ").Trim(), ""), "").Trim();
        var comma = text.IndexOf(',');
        if (comma > 0)
        {
            var candidate = text[..comma].Trim();
            var rest = text[(comma + 1)..].Trim();
            var suffix = SuffixStart().Match(rest);
            if (suffix.Success) { candidate += ", " + suffix.Groups[1].Value; rest = rest[suffix.Length..].TrimStart(',', ' '); }
            var inName = TitleKeyword().Match(candidate);
            if (!inName.Success)
            {
                // Strip trailing age attached to the name ("Dwight O. Seegmiller 72, President..." → "Dwight O. Seegmiller", "President...").
                var cleanCand = TrailingNumber().Replace(candidate, "").Trim();
                return (cleanCand, rest);
            }
        }
        var m = TitleKeyword().Match(text);
        if (!m.Success || m.Index == 0) return (text, "");
        var at = m.Index;
        if (at >= 3 && text.Substring(at - 3, 3).Equals("Co-", StringComparison.OrdinalIgnoreCase)) at -= 3;   // "Co-Founder"
        if (at == 0) return (text, "");
        // "Elon Musk Technoking of Tesla and Chief Executive Officer": a title we don't know ran into the name, which
        // then ends in "and"; give the whole "… of … and" phrase to the title.
        if (UnknownTitleBeforeAnd().Match(text[..at].TrimEnd()) is { Success: true } spill && spill.Index > 0)
            at = spill.Index;
        return (text[..at].Trim(' ', ',', '-', '–', ';'), text[at..].Trim());
    }

    private static string CleanTitle(string title)
    {
        var t = FootnoteInline().Replace(title, " ");
        t = DefinedTermSuffix().Replace(t, "");                        // `(“PEO”)`, `("CEO")` and cut-off `(“`
        t = Spaces().Replace(t, " ").Trim(' ', ',', '-', ';', '–', '(');
        if (!t.Any(char.IsLower)) t = Geo.Text.TitleCase(t)              // "CHAIR OF THE BOARD AND CEO" → "Chair Of The Board And CEO"
            .Replace(" Of ", " of ").Replace(" And ", " and ").Replace(" The ", " the ");
        // Footnote sentences that ran into the title cell, and a next person's "Name , 57" (shared with the data store).
        return ExecutiveTitles.Clean(t);
    }

    internal static bool IsPlausibleName(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length is >= 2 and <= 6 && name.Length <= 60 && char.IsLetter(name[0]) && char.IsUpper(name[0]) &&
               !TitleKeyword().IsMatch(name) && !name.Contains("Total", StringComparison.OrdinalIgnoreCase) &&
               !name.Contains("Year", StringComparison.OrdinalIgnoreCase) && !name.Any(char.IsDigit);
    }

    private static bool IsDataRow(List<GridCell> row)
    {
        var y = row.FindIndex(c => YearCell().IsMatch(c.Text));
        return y >= 0 && row.Skip(y + 1).Any(c => ParseAmount(c.Text) is > 1000);
    }

    private static Col Classify(string header)
    {
        var h = header.ToLowerInvariant();
        if (YearHeader().IsMatch(h.Trim()) || h.EndsWith(" year", StringComparison.Ordinal) && !h.Contains("salary")) return Col.Year;
        if (h.Contains("name") || h.Contains("principal position")) return Col.Name;
        if (h.StartsWith("total", StringComparison.Ordinal)) return Col.Total;   // "Total ($)", "Total With All Cancelled Stock Awards"
        var isStock = h.Contains("stock") || h.Contains("share award") || h.Contains("equity award") || h.Contains("rsu") || h.Contains("restricted") || h.Contains("psu");
        var isTotal = h.Contains(" total");
        if (isStock && !h.Contains("non-equity") && !h.Contains("nonequity")) return isTotal ? Col.StockSubtotal : Col.Stock;
        if (isTotal) return h.Contains("salary") ? Col.Salary : Col.Total;
        if (h.Contains("salary")) return Col.Salary;
        if (h.Contains("non-equity") || h.Contains("nonequity") || h.Contains("non equity") || h.Contains("incentive plan")) return Col.NonEquity;
        if (h.Contains("option")) return Col.Option;
        if (h.Contains("bonus")) return Col.Bonus;
        if (h.Contains("pension") || h.Contains("deferred")) return Col.Pension;
        if (h.Contains("other")) return Col.Other;
        return Col.Ignore;
    }

    private static decimal? ParseAmount(string cell)
    {
        if (Footnote().IsMatch(cell.Trim())) return null;
        // "16,200,061 (d)" / "1,000,000(1)" / "250,000*" — drop footnote markers glued to the number.
        var c = FootnoteInline().Replace(LetterFootnote().Replace(cell, ""), "");
        c = TrailingSpacedFootnote().Replace(c, "");   // "1,118,829 5" is $1,118,829 with footnote 5, not $11,188,295
        c = c.Replace("$", "").Replace(",", "").Replace(" ", "").Trim();
        if (c.Length == 0) return null;
        if (c is "-" or "—" or "–" or "--" or "0") return 0;
        var negative = c.StartsWith('(') && c.EndsWith(')');
        c = c.Trim('(', ')');
        return decimal.TryParse(c, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? (negative ? -v : v) : null;
    }

    [GeneratedRegex(@"<table[\s\S]*?</table>", RegexOptions.IgnoreCase)] private static partial Regex TablePattern();
    [GeneratedRegex(@"salary", RegexOptions.IgnoreCase)] private static partial Regex SalaryWord();
    [GeneratedRegex(@"\btotal", RegexOptions.IgnoreCase)] private static partial Regex TotalWord();
    [GeneratedRegex(@"name|principal position", RegexOptions.IgnoreCase)] private static partial Regex NameWord();
    [GeneratedRegex(@"^(fiscal\s+)?year\b", RegexOptions.IgnoreCase)] private static partial Regex YearHeader();
    [GeneratedRegex(@"^(?:FY\s*|Fiscal\s+(?:Year\s+)?)?((?:19|20)\d{2})(?:\s*\(\s*\d{1,2}\s*\))*\s*\*?$", RegexOptions.IgnoreCase)] private static partial Regex YearCell();
    [GeneratedRegex(@"^\(\s*(?:\d{1,2}|[a-z])\s*\)$|^\*+$", RegexOptions.IgnoreCase)] private static partial Regex Footnote();
    [GeneratedRegex(@"\(\s*\d{1,2}\s*\)|\*")] private static partial Regex FootnoteInline();
    [GeneratedRegex(@"\s+\d{1,2}$")] private static partial Regex TrailingNumber();
    [GeneratedRegex(@"^[1-9]\d?$")] private static partial Regex BareFootnote();   // 1–99; "0" is a real amount
    [GeneratedRegex(@"(?<=\d,\d{3})\s+\d{1,2}\s*$")] private static partial Regex TrailingSpacedFootnote();
    [GeneratedRegex(@"(?<=[A-Za-z.])\s+\d{1,2}(?=\s+[A-Z])")] private static partial Regex InlineBareFootnote();
    [GeneratedRegex(@"\(\s*[a-z]{1,2}\s*\)", RegexOptions.IgnoreCase)] private static partial Regex LetterFootnote();
    [GeneratedRegex(@"\(\s*[“""][^)]*\)?\s*$")] private static partial Regex DefinedTermSuffix();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    /// <summary>
    /// Resolves proxy tables that name rows "Mr. Harris" / "Ms. Hooper" (CP-51, Jack in the Box)
    /// against unambiguous full executive names extracted from the same proxy statement.
    /// </summary>
    internal static string ResolveHonorificSurname(string raw, IReadOnlyDictionary<string, string> surnames)
    {
        if (surnames.Count == 0) return raw;
        var m = HonorificSurnameStart().Match(raw.Trim());
        if (!m.Success) return raw;
        var surname = m.Groups[1].Value;
        var after = raw.Trim()[m.Length..];
        // Only treat as surname-only when the token after the honorific is NOT already followed by a second name word
        // (i.e. "Mr. Darin Harris" is already a full name; "Mr. Harris, CEO" or "Mr. Harris Chief Executive Officer" is surname-only).
        var nextWord = Regex.Match(after, @"^\s+([A-Z][a-z'\-]+)\b");
        if (nextWord.Success && !TitleKeyword().IsMatch(nextWord.Groups[1].Value))
            return raw;
        return surnames.TryGetValue(surname, out var fullName) ? fullName + after : raw;
    }

    /// <summary>
    /// Scans the proxy HTML for full executive names (e.g. "Darin Harris, Chief Executive Officer" or
    /// "Named Executive Officers: Darin Harris, Lenny Comma...") and returns an unambiguous Surname → Full Name map.
    /// </summary>
    internal static Dictionary<string, string> ExtractNamedExecutivesBySurname(string html)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!HonorificMention().IsMatch(html)) return result;

        var text = System.Net.WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " "));
        text = Spaces().Replace(text, " ");

        var candidatesBySurname = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in FullNameBeforeRole().Matches(text))
        {
            var full = Spaces().Replace(m.Groups[1].Value, " ").Trim();
            if (!IsPlausibleName(full)) continue;
            var parts = full.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var surname = parts[^1].TrimEnd(',');
            if (surname.Length < 2) continue;
            if (!candidatesBySurname.TryGetValue(surname, out var set))
                candidatesBySurname[surname] = set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            set.Add(full);
        }

        foreach (var (surname, names) in candidatesBySurname)
        {
            // Only resolve when unambiguous (a single person with that surname in the proxy's executive roles).
            if (names.Count == 1) result[surname] = names.First();
        }
        return result;
    }

    [GeneratedRegex(@"^(?:Mr|Mrs|Ms|Dr)\.?\s+([A-Z][A-Za-z'\-]+)\b", RegexOptions.IgnoreCase)] private static partial Regex HonorificSurnameStart();
    [GeneratedRegex(@"\b(?:Mr|Mrs|Ms|Dr)\.\s+[A-Z][a-z'\-]+")] private static partial Regex HonorificMention();
    [GeneratedRegex(@"\b([A-Z][a-z]+(?:\s+[A-Z]\.)?\s+[A-Z][A-Za-z'\-]+)\s*(?:,\s*(?:age\s+\d{2}\s*,\s*)?|\(\d{2}\)\s*,?\s*|\s+is\s+(?:our\s+)?|\s*[-–—]\s*)(?:Chief|President|Vice\s+President|Executive\s+Vice|Senior\s+Vice|Former|Interim|Acting|Chairman|CEO|CFO|COO|General\s+Counsel|Treasurer|Secretary|Principal\s+Executive|Principal\s+Financial)\b")]
    private static partial Regex FullNameBeforeRole();
    [GeneratedRegex(@"^(?:Mr|Mrs|Ms|Dr)\.?\s+", RegexOptions.IgnoreCase)] private static partial Regex HonorificPrefix();
    [GeneratedRegex(@"^(Jr\.|Sr\.|Jr|Sr|II|III|IV)(?=[\s,]|$)", RegexOptions.IgnoreCase)] private static partial Regex SuffixStart();
    [GeneratedRegex(@"salary|bonus|stock|option|total|\byear\b|name|position|\(\s*\$\s*\)|compensation", RegexOptions.IgnoreCase)] private static partial Regex HeaderWord();
    [GeneratedRegex(@"(?<=\S)\s+\p{Lu}[\p{L}-]*\s+of\s+[^,]+?\s+(and|&)$")] private static partial Regex UnknownTitleBeforeAnd();
    [GeneratedRegex(@"\b(Chief|President|Officer|Vice|Executive|Former|Chairman|Chair|CEO|CFO|COO|CTO|General Counsel|Secretary|Treasurer|Director|Senior|EVP|SVP|Interim|Founder|Head|Managing|Principal|Corporate|Group)\b", RegexOptions.IgnoreCase)] private static partial Regex TitleKeyword();
}
