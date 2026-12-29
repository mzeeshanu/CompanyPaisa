using System.Globalization;
using System.Text.RegularExpressions;
using CompanyPaisa.Core.Services;

namespace CompanyPaisa.Importer.Compensation;

/// <summary>One row of a proxy statement's Summary Compensation Table.</summary>
public sealed record CompRow(string Name, string Title, int Year, decimal Salary, decimal Bonus, decimal StockAwards, decimal Other, decimal Total, bool ComponentsVerified,
    // Null when the table doesn't say, or its parts don't add up to its total.
    decimal? CashIncentive = null, decimal? PensionGrowth = null, decimal? OptionAwards = null);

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

    [GeneratedRegex(@"^(incentive|(incentive )?plan) compensation\b(?! earnings)")]
    private static partial Regex EndOfIncentiveHeading();
    [GeneratedRegex(@"\b(share|equity)[- ]+based (compensation )?award")]
    private static partial Regex ShareBased();
    [GeneratedRegex(@"^(compensation )?earnings\b")]
    private static partial Regex EndOfPensionHeading();

    /// <summary>Stands in for a person whose full name isn't known.</summary>
    private const string Unknown = "?";

    /// <summary>The proxy prints a Summary Compensation Table, or at least speaks of one, and it couldn't be read.</summary>
    internal const string NotReadable = "the Summary Compensation Table couldn't be read";
    /// <summary>A proxy for a merger or a special meeting has no pay table.</summary>
    internal const string NoTable = "no Summary Compensation Table in this proxy";

    private enum Col { Name, Year, Salary, Bonus, Stock, StockSubtotal, Option, StockAndOption, NonEquity, Pension, Other, Total, Ignore, Extra }

    private sealed record Span(int Start, int End, Col Kind);

    public CompParseResult Parse(string html)
    {
        var surnames = ExtractNamedExecutivesBySurname(html);
        CompParseResult? best = null;
        var bestScore = 0m;
        List<List<GridCell>>? headings = null;
        var problems = new List<string>();
        foreach (var t in Tables(html))
        {
            // Cheap pre-check before building the grid.
            var hasHeadings = t.Contains("alary", StringComparison.OrdinalIgnoreCase) && t.Contains("otal", StringComparison.OrdinalIgnoreCase);
            var above = headings;
            headings = null;
            if (!hasHeadings && above is null) continue;
            var grid = Unstack(HtmlTableGrid.Build(t));
            if (!grid.Any(IsDataRow))
            {
                if (hasHeadings) headings = grid;
                continue;
            }
            // BJ's prints the headings as one table and the people as the next, on the same columns.
            if (!hasHeadings) grid = [.. above!, .. grid];
            var (result, standard) = ParseTable(grid, surnames);
            if (result is null) continue;
            // A table that gives no one's pay is no answer: the page's text may still hold it, and if not, the reason is told.
            if (result.Rows.Count == 0) { problems.AddRange(result.Warnings); continue; }
            // The larger table wins, with a head start for one that has the Summary Compensation Table's own "All Other
            // Compensation" column: JPMorgan's proxy first prints its own "performance year" table (salary, cash, RSUs,
            // PSUs) with 16 rows to the real table's 14. Only a head start: a real table whose long header hides that
            // column (Republic Bancorp's, 9 header rows) still beats a 2-row pay-ratio table that has it.
            var score = result.Rows.Count * (standard ? 1.5m : 1m);
            if (best is null || score > bestScore) (best, bestScore) = (result, score);
        }
        return best ?? FromText(html) ?? FromNamedText(html) ?? new CompParseResult([], [TableHeading().IsMatch(html) ? NotReadable : NoTable, .. problems]);
    }

    /// <summary>Every table, and the innermost one where a table only lays out the page around it (CubeSmart).</summary>
    internal static IEnumerable<string> Tables(string html)
    {
        foreach (Match t in TablePattern().Matches(html))
        {
            yield return t.Value;
            var inner = t.Value.LastIndexOf("<table", StringComparison.OrdinalIgnoreCase);
            if (inner > 0) yield return t.Value[inner..];
        }
    }

    /// <summary>
    /// The other kind of picture's hidden text, with each person's title before their first year (Expand Energy: "Joshua J. Viets
    /// Executive Vice President and Chief Operating Officer 2025 599,004 – 3,854,150 …"). Only rows that add up are taken.
    /// </summary>
    internal static CompParseResult? FromNamedText(string html)
    {
        var heading = NamedTextHeading().Match(html);
        if (!heading.Success) return null;
        var end = heading.Index + heading.Length;
        var text = Spaces().Replace(System.Net.WebUtility.HtmlDecode(Regex.Replace(html.Substring(end, Math.Min(12_000, html.Length - end)), "<[^>]+>", " ")), " ");
        List<Col> columns = [Col.Salary];
        foreach (var (word, kind) in new[] { ("Bonus", Col.Bonus), ("Stock", Col.Stock), ("Option", Col.Option), ("Non-Equity", Col.NonEquity), ("Pension", Col.Pension) })
            if (heading.Value.Contains(word, StringComparison.OrdinalIgnoreCase)) columns.Add(kind);
        columns.AddRange([Col.Other, Col.Total]);

        var row = new Regex($@"\b(20\d\d)((?:\s(?:\(?[\d,]+\)?|—|–|-)){{{columns.Count}}})(?=\s|$)");
        var rows = new List<CompRow>();
        var warnings = new List<string>();
        string? name = null;
        var title = "";
        var position = 0;
        foreach (Match m in row.Matches(text))
        {
            var between = text[position..m.Index].Trim();
            if (between.Length > 200) break;   // the notes under the table
            position = m.Index + m.Length;
            if (between.Length > 0)
            {
                var (candidate, rest) = SplitNameAndTitle(between);
                name = IsPlausibleName(candidate) ? candidate : null;
                title = CleanTitle(rest);
            }
            if (name is null) continue;
            var values = m.Groups[2].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(v => ParseAmount(v) ?? 0);
            var read = ToRow(name, title, int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), columns.Zip(values).ToDictionary(x => x.First, x => x.Second), warnings);
            if (read is { ComponentsVerified: true }) rows.Add(read);
        }
        return rows.Count == 0 ? null : new CompParseResult(rows, []);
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
            rows.Add(WithParts(new CompRow(name, title, year, salary, bonus, stock, other, total, true), v));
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
        // Small capitals: Wendy's "S ALARY", Vishay's "T OTAL".
        grid = grid.Select((r, i) => i >= firstData ? r : r.Select(c => c with { Text = SmallCapital().Replace(c.Text, "") }).ToList()).ToList();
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
        // Many large filers print no heading over the names (RTX, Exelon, Otis, WM): then "All Other Compensation" must be there.
        if (!SalaryWord().IsMatch(all) || !TotalWord().IsMatch(all) || !NameWord().IsMatch(all) && !OtherCompWord().IsMatch(all)) return (null, false);

        var spans = new List<Span>();
        for (var i = 0; i < width;)
        {
            var j = i;
            while (j + 1 < width && colText[j + 1] == colText[i]) j++;
            if (colText[i].Length > 0) spans.Add(new Span(i, j, Classify(colText[i])));
            i = j + 1;
        }
        var year = spans.FirstOrDefault(s => s.Kind == Col.Year);
        // "Period", "Years Covered", "Fiscal" or no heading at all (Evercore, Kirby): then the years themselves show the column.
        if (year is null && OtherCompWord().IsMatch(all) && spans.FirstOrDefault(s => s.Kind == Col.Salary) is { } salary &&
            grid[firstData].First(c => YearOf(c.Text) is not null) is var first && first.End < salary.Start)
            year = new Span(first.Start, first.End, Col.Year);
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
            amounts = amounts.Where(s => s.Kind is not (Col.Stock or Col.StockAndOption)).Select(s => s.Kind == Col.StockSubtotal ? s with { Kind = Col.Stock } : s).ToList();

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
        // Nearly every table lists a person's years newest first; a few (Oak Valley, Retractable) run oldest first.
        var order = rows.Select(r => r.Select(c => YearOf(c.Text)).FirstOrDefault(v => v is not null)).OfType<int>().ToList();
        var steps = order.Zip(order.Skip(1), (a, b) => b - a).ToList();
        var oldestFirst = steps.Count(d => d == 1) > steps.Count(d => d == -1);
        var lastYear = oldestFirst ? int.MinValue : int.MaxValue;
        var seen = new HashSet<int>();   // years read for this person, blank rows included

        void Flush()
        {
            // "Charles E." on one row and "McLaughlin Senior Vice President" on the next (Fortive, O'Reilly).
            if (name is not null && FirstNames().IsMatch(name) && title.Trim().Split(' ')[0].TrimEnd(',') is { Length: > 1 } last &&
                char.IsUpper(last[0]) && last.Any(char.IsLower) && IsPlausibleName(name + " " + last))
                (name, title) = (name + " " + last, title.Trim()[last.Length..]);
            if (name == Unknown) warnings.Add($"{personRows.Count} row(s) left out: can't tell the name in \"{title}\".");
            else if (name is not null)
                foreach (var (y, values) in OnePerson(personRows, name, warnings))
                {
                    var row = ToRow(name, CleanTitle(title), y, values, warnings);
                    if (row is not null) output.Add(row);
                }
            name = null; title = ""; personRows.Clear(); seen.Clear(); justStarted = false;
        }

        foreach (var row in rows)
        {
            var yearCell = row.FirstOrDefault(c => c.Overlaps(year.Start, year.End) && YearOf(c.Text) is not null)
                           ?? row.FirstOrDefault(c => YearOf(c.Text) is not null);
            // A transition period ("TP 2025", when the fiscal year moved) is a few months' pay: only its name is used.
            var stop = yearCell ?? row.FirstOrDefault(c => TransitionPeriod().IsMatch(c.Text));
            var textCells = stop is null ? row : row.Where(c => c.End < stop.Start);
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

            var y = YearOf(yearCell.Text)!.Value;
            var values = ReadAmounts(row, yearCell, amounts);
            var nextBlock = (oldestFirst ? y <= lastYear : y >= lastYear) || seen.Contains(y);

            // Some filers put the name on the 2nd row of a person's block: a year row with no text that isn't
            // older than the previous one starts a nameless block that the next name will claim.
            if (text.Length == 0 && name is not null && nextBlock && !justStarted) Flush();

            var rowResolved = text.Length > 0 ? ResolveHonorificSurname(text, surnames) : "";
            // CoreCivic's "Hininger", alone in the cell. Only where someone new starts: lower down it's a word of the title.
            if ((name is null || nextBlock) && !justStarted && surnames.TryGetValue(text.Trim(), out var alone)) rowResolved = alone;
            var (rowCandidate, rowRest) = text.Length > 0 ? SplitNameAndTitle(rowResolved) : ("", "");
            // Mid-block, only "Mr. Harris" resolved to a named executive is someone new. Any other text there continues the
            // title over the next year's row, and "Counsel and" or "Global Operations" looks like a name too.
            var isDifferentPerson = name is not null && rowResolved != text && IsPlausibleName(rowCandidate) &&
                                    !rowCandidate.Equals(name, StringComparison.OrdinalIgnoreCase);
            var startsNewPerson = text.Length > 0 && !justStarted && (name is null || nextBlock || isDifferentPerson);
            if (text.Length > 0 && !justStarted && rowResolved == text && SurnameOnly().Match(text) is { Success: true } stranger)
            {
                // "Mr. Vann" whose full name the proxy never gives: leave the pay out rather than file it under the person above.
                Flush();
                name = Unknown; title = stranger.Value;
            }
            else if (startsNewPerson)
            {
                if (IsPlausibleName(rowCandidate))
                {
                    // Rows collected just before without a name are this person's, unless they already have this year: then
                    // they belong to someone whose name wasn't recognised (Hecla's ". Phillips S. Baker, Jr.").
                    if (name is not null || seen.Contains(y)) Flush();
                    name = rowCandidate; title = rowRest;
                }
                else if (y != lastYear && seen.Contains(y))
                {
                    // A year already read, next to words that aren't a name we can read: someone new all the same.
                    Flush();
                    name = Unknown; title = text;
                }
                else if (name is not null) title += " " + text;
            }
            else if (text.Length > 0) title += " " + text;

            if (values.Values.Any(v => v != 0)) personRows.Add((y, values));
            justStarted = false;
            lastYear = y;
            seen.Add(y);
        }
        Flush();
        return new CompParseResult(output, warnings);
    }

    /// <summary>
    /// A person has one row per year. When a year comes back further down, someone whose name wasn't recognised started there:
    /// those rows are left out. The same year twice running is a short period next to a full year, and the full year stays.
    /// </summary>
    private static List<(int Year, Dictionary<Col, decimal> Values)> OnePerson(List<(int Year, Dictionary<Col, decimal> Values)> rows, string name, List<string> warnings)
    {
        var kept = new List<(int Year, Dictionary<Col, decimal> Values)>();
        foreach (var row in rows)
        {
            var seen = kept.FindIndex(r => r.Year == row.Year);
            if (seen < 0) { kept.Add(row); continue; }
            if (seen == kept.Count - 1 && rows.Count > 2 && rows.Count(r => r.Year == row.Year) == 2 && rows.Select(r => r.Year).Distinct().Count() == rows.Count - 1)
            {
                if (row.Values.GetValueOrDefault(Col.Total) > kept[seen].Values.GetValueOrDefault(Col.Total)) kept[seen] = row;
                continue;
            }
            warnings.Add($"{rows.Count - kept.Count} row(s) left out after {name}: {row.Year} appears again, so they are someone else's.");
            break;
        }
        return kept;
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
        var together = v.GetValueOrDefault(Col.StockAndOption);
        var stock = v.GetValueOrDefault(Col.Stock) + v.GetValueOrDefault(Col.Option) + together;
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
        return WithParts(new CompRow(name, title, year, salary, bonus, stock, other, total, verified), v);
    }

    /// <summary>
    /// The parts, where they can be trusted one by one: not when the row doesn't add up to its total, or when a part is more
    /// than the column that holds it (awards taken back when someone leaves are printed as negative amounts).
    /// </summary>
    private static CompRow WithParts(CompRow row, Dictionary<Col, decimal> v)
    {
        var (incentive, pension, options) = (v.GetValueOrDefault(Col.NonEquity), v.GetValueOrDefault(Col.Pension), v.GetValueOrDefault(Col.Option));
        var rounding = Math.Max(2, row.Total * 0.01m);
        if (!row.ComponentsVerified || incentive < 0 || options < 0 || incentive + pension > row.Other + rounding || options > row.StockAwards + rounding) return row;
        return row with { CashIncentive = incentive, PensionGrowth = pension, OptionAwards = v.GetValueOrDefault(Col.StockAndOption) == 0 ? options : null };
    }

    internal static (string Name, string Title) SplitNameAndTitle(string raw)
    {
        // "Greg Lehmkuhl ........", "H. C. Schippers (retired 6/2/25)", "Karen L. Sedgwick (A)", "Melissa Kapity (formerly Aquino)".
        raw = NameNote().Replace(raw, " ").TrimStart(' ', '.', ',');
        // "Todd King 5 Chief Legal Officer": a bare footnote number after the name.
        var text = InlineBareFootnote().Replace(FootnoteInline().Replace(raw, " "), " ");
        text = TrailingNumber().Replace(HonorificPrefix().Replace(Spaces().Replace(text, " ").Trim(), ""), "").Trim();
        // "Pearson, Mark Chief Executive Officer" (Equitable), "Choi, Brian J. CEO" (Avis): the surname first.
        text = SurnameFirst().Replace(text, m => TitleKeyword().IsMatch(m.Groups["last"].Value + " " + m.Groups["first"].Value) || SuffixStart().IsMatch(m.Groups["first"].Value)
            ? m.Value : $"{m.Groups["first"].Value} {m.Groups["last"].Value}, ");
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
        return (text[..at].Trim(' ', ',', '-', '–', ';', '('), text[at..].Trim());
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
               !TitleKeyword().IsMatch(name) && !TotalWord().IsMatch(name) &&
               !YearWord().IsMatch(name) && !name.Any(char.IsDigit);
    }

    /// <summary>
    /// The fiscal year in a Year cell: "2025", "2025 (1)", "Fiscal 2025", "FY25" (Chewy) and "2025-26" (Procter &amp; Gamble),
    /// which is the year it ends in; null for anything else.
    /// </summary>
    internal static int? YearOf(string cell)
    {
        var m = YearCell().Match(cell);
        if (!m.Success) return null;
        if (m.Groups["short"].Success) return 2000 + int.Parse(m.Groups["short"].Value, CultureInfo.InvariantCulture);
        var year = int.Parse(m.Groups["year"].Value, CultureInfo.InvariantCulture);
        if (!m.Groups["to"].Success) return year;
        return int.Parse(m.Groups["to"].Value, CultureInfo.InvariantCulture) % 100 == (year + 1) % 100 ? year + 1 : null;
    }

    /// <summary>
    /// Some filers put a person's years in one cell, one under the other, and each column's amounts likewise (Amgen, Applied
    /// Materials: "2025 2024 2023 | 1,925,409 1,869,242 1,786,977 | …"). Gives each year a row of its own. A column without
    /// one amount per year is left out (no telling which year a missing one belongs to), and shows up as the difference from the
    /// total. A row whose total can't be split is dropped with its name, or the next person's pay would be filed under it.
    /// </summary>
    private static List<List<GridCell>> Unstack(List<List<GridCell>> grid)
    {
        if (!grid.Any(r => r.Any(c => StackedYears().IsMatch(c.Text)))) return grid;
        var rows = new List<List<GridCell>>();
        foreach (var row in grid)
        {
            var years = row.FirstOrDefault(c => StackedYears().IsMatch(c.Text));
            var split = years is null ? null : Split(row, years);
            if (years is null) rows.Add(row); else rows.AddRange(split ?? []);
        }
        return rows;

        static List<List<GridCell>>? Split(List<GridCell> row, GridCell years)
        {
            var all = Pieces(years.Text);
            var result = all.Select(y => new List<GridCell> { years with { Text = y } }).ToList();
            var last = false;
            foreach (var cell in row.Where(c => c != years))
            {
                // The name and title go with the first year; so does a lone "$" or footnote.
                if (cell.End < years.Start) { result[0].Insert(result[0].Count - 1, cell); continue; }
                var pieces = Pieces(cell.Text);
                if (pieces.Count == 0) continue;
                // Henry Schein: "$371,141 5 $341,742 $391,203", with a footnote number between the amounts.
                if (pieces.Count > all.Count && pieces.Where(p => p.Length > 2 || p is "0" or "--" or "—" or "–" or "-").ToList() is var real && real.Count == all.Count) pieces = real;
                var splits = pieces.Count == all.Count && pieces.All(p => ParseAmount(p) is not null);
                if (splits) for (var i = 0; i < pieces.Count; i++) result[i].Add(cell with { Text = pieces[i] });
                last = splits;
            }
            return last ? result : null;   // the last column is the total
        }

        static List<string> Pieces(string text) =>
            GluedAmounts().Replace(FootnoteInline().Replace(LetterFootnote().Replace(text, " "), " "), "$1 ").Replace("($", "(").Replace("$", " ")
                .Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    private static bool IsDataRow(List<GridCell> row)
    {
        var y = row.FindIndex(c => YearOf(c.Text) is not null);
        return y >= 0 && row.Skip(y + 1).Any(c => ParseAmount(c.Text) is > 1000);
    }

    /// <summary>"Stock option awards" are options; "Stock and option awards" may be either.</summary>
    private static bool OnlyOptions(string h)
    {
        var rest = h.Replace("stock option", "option");
        return !new[] { "stock", "share award", "equity award", "unit award", "rsu", "restricted", "psu" }.Any(rest.Contains);
    }

    private static Col Classify(string header)
    {
        var h = LetterFootnote().Replace(header, " ").ToLowerInvariant().Trim();   // IBM's "Name and principal position (a) Year (b)"
        if (YearHeader().IsMatch(h.Trim()) || h.EndsWith(" year", StringComparison.Ordinal) && !h.Contains("salary")) return Col.Year;
        if (h.Contains("name") || h.Contains("principal position")) return Col.Name;
        if (h.Contains("total target")) return Col.Ignore;   // Ruger's own table of targets, not what was paid
        // PepsiCo prints its incentive plan's yearly and long-term payouts with their own total, before the real one.
        if (h.Contains("payout")) return h.Contains("total") && !h.Contains("subtotal") ? Col.NonEquity : Col.Ignore;
        if (h.StartsWith("total", StringComparison.Ordinal)) return Col.Total;   // "Total ($)", "Total With All Cancelled Stock Awards"
        var isStock = h.Contains("stock") || h.Contains("share award") || h.Contains("equity award") || h.Contains("unit award") || h.Contains("rsu") || h.Contains("restricted") || h.Contains("psu");
        var isTotal = h.Contains(" total");
        if (isStock && !h.Contains("non-equity") && !h.Contains("nonequity")) return isTotal ? Col.StockSubtotal : !h.Contains("option") ? Col.Stock : OnlyOptions(h) ? Col.Option : Col.StockAndOption;
        if (isTotal) return h.Contains("salary") ? Col.Salary : Col.Total;
        if (h.Contains("salary")) return Col.Salary;
        if (h.Contains("non-equity") || h.Contains("nonequity") || h.Contains("non equity") || h.Contains("incentive plan")) return Col.NonEquity;
        if (h.Contains("option")) return Col.Option;
        if (h.Contains("bonus")) return Col.Bonus;
        if (h.Contains("pension") || h.Contains("deferred")) return Col.Pension;
        if (h.Contains("other")) return Col.Other;
        if (ShareBased().IsMatch(h)) return Col.Stock;   // COPT, UniFirst, Waste Connections
        if (h.StartsWith("awards", StringComparison.Ordinal)) return Col.StockAndOption;   // JBG Smith's "Share" is on a line of its own
        if (h.Contains("sar award") || h.Contains("appreciation right")) return Col.Option;   // Marriott
        // The end of a heading printed over more lines than are read: "(Non-Equity) (Incentive) Plan Compensation",
        // "(Change in Pension Value and Nonqualified Deferred) Compensation Earnings" (Coca-Cola, Deere, AbbVie).
        if (EndOfIncentiveHeading().IsMatch(h)) return Col.NonEquity;
        if (EndOfPensionHeading().IsMatch(h)) return Col.Pension;
        return Col.Ignore;
    }

    internal static decimal? ParseAmount(string cell)
    {
        if (Footnote().IsMatch(cell.Trim())) return null;
        // "16,200,061 (d)" / "1,000,000(1)" / "250,000*" — drop footnote markers glued to the number.
        var c = FootnoteInline().Replace(LetterFootnote().Replace(cell, ""), "");
        c = TrailingSpacedFootnote().Replace(c, "");   // "1,118,829 5" is $1,118,829 with footnote 5, not $11,188,295
        c = c.Replace("$", "").Replace(",", "").Replace(" ", "").Trim();
        if (c.Length == 0) return null;
        if (c is "-" or "\uFFFD" or "—" or "–" or "--" or "0") return 0;
        var negative = c.StartsWith('(') && c.EndsWith(')');
        c = c.Trim('(', ')');
        return decimal.TryParse(c, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? (negative ? -v : v) : null;
    }

    [GeneratedRegex(@"<table[\s\S]*?</table>", RegexOptions.IgnoreCase)] private static partial Regex TablePattern();
    [GeneratedRegex(@"salary", RegexOptions.IgnoreCase)] private static partial Regex SalaryWord();
    [GeneratedRegex(@"\btotal", RegexOptions.IgnoreCase)] private static partial Regex TotalWord();
    [GeneratedRegex(@"\byears?\b", RegexOptions.IgnoreCase)] private static partial Regex YearWord();
    [GeneratedRegex(@"name|principal position", RegexOptions.IgnoreCase)] private static partial Regex NameWord();
    [GeneratedRegex(@"^(fiscal\s+)?(year|yr)\b", RegexOptions.IgnoreCase)] private static partial Regex YearHeader();
    [GeneratedRegex(@"^(?:(?:FYE?\s*|Fiscal\s+(?:Year\s+)?)?(?:(?:January|February|March|April|May|June|July|August|September|October|November|December)\s+\d{1,2},?\s+|\d{1,2}/\d{1,2}/)?(?<year>(?:19|20)\d{2})(?:\s?[-–/]\s?(?<to>(?:20)?\d{2}))?|FY\s?['’]?(?<short>[12]\d))(?:\s*\(\s*\d{1,2}\s*\))*\s*\*?$", RegexOptions.IgnoreCase)] private static partial Regex YearCell();
    [GeneratedRegex(@"^(?:20\d\d(?:\s*\(\s*\d{1,2}\s*\))?\s+){1,4}20\d\d(?:\s*\(\s*\d{1,2}\s*\))?$")] private static partial Regex StackedYears();
    [GeneratedRegex(@"^(?:TP\b|Transition\s+Period)", RegexOptions.IgnoreCase)] private static partial Regex TransitionPeriod();
    [GeneratedRegex(@"(,\d{3})(?=\d)")] private static partial Regex GluedAmounts();
    [GeneratedRegex(@"(?<=(?:^|[^A-Za-z'’.])[A-Z]) (?=[A-Z]{2,})")] private static partial Regex SmallCapital();
    [GeneratedRegex(@"Name and Principal Position\s+(?:Fiscal\s+)?Year\s+Salary[^<]{5,500}?Total(?:\s*\(\$\))?", RegexOptions.IgnoreCase)] private static partial Regex NamedTextHeading();
    [GeneratedRegex(@"summary(?:\s|&#160;|&nbsp;|<[^>]{0,300}>){1,12}compensation(?:\s|&#160;|&nbsp;|<[^>]{0,300}>){1,12}table", RegexOptions.IgnoreCase)] private static partial Regex TableHeading();
    [GeneratedRegex(@"^\p{Lu}[\p{L}\-]+ \p{Lu}\.$")] private static partial Regex FirstNames();
    [GeneratedRegex(@"all\s+other", RegexOptions.IgnoreCase)] private static partial Regex OtherCompWord();
    [GeneratedRegex(@"^\(\s*(?:\d{1,2}|[a-z])\s*\)$|^\*+$", RegexOptions.IgnoreCase)] private static partial Regex Footnote();
    [GeneratedRegex(@"\(\s*\d{1,2}(?:\s*[,&]\s*\d{1,2})*\s*\)|\*")] private static partial Regex FootnoteInline();
    [GeneratedRegex(@"\s+\d{1,2}$")] private static partial Regex TrailingNumber();
    [GeneratedRegex(@"^[1-9]\d?$")] private static partial Regex BareFootnote();   // 1–99; "0" is a real amount
    [GeneratedRegex(@"(?<=\d,\d{3})\s+\d{1,2}\s*$")] private static partial Regex TrailingSpacedFootnote();
    [GeneratedRegex(@"(?<=[A-Za-z.])\s+\d{1,2}(?=\s+[A-Z])")] private static partial Regex InlineBareFootnote();
    [GeneratedRegex(@"\(\s*[a-z]{1,2}\s*\)", RegexOptions.IgnoreCase)] private static partial Regex LetterFootnote();
    [GeneratedRegex(@"\(\s*[“""][^)]*\)?\s*$")] private static partial Regex DefinedTermSuffix();
    [GeneratedRegex(@"^(?<last>(?:(?:Van|Von|De|Di|La|Le|van|von|de|den|der|del)\s+){0,2}\p{Lu}[\p{L}'\-]+), (?<first>\p{Lu}[\p{Ll}\-]+(?: \p{Lu}\.)?)(?=\s*$|\s+(?:Chief|President|Vice|Executive|Former|Chair|Chairman|CEO|CFO|COO|EVP|SVP|Senior|General|Interim|Co-)\b)\s*")] private static partial Regex SurnameFirst();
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
        if (nextWord.Success && !TitleKeyword().IsMatch(nextWord.Groups[1].Value) || InitialNext().IsMatch(after))   // "Dr. Aart J. de Geus"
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
        if (!Honorific().IsMatch(html)) return result;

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
            // "Darin Harris" and "Darin S. Harris" are one person: the longer form.
            if (names.Select(n => n.Split(' ')[0]).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1) result[surname] = names.MaxBy(n => n.Length)!;
        }

        // Named with their role nowhere in that form ("Dan L. Batrack | Chairman, CEO"): the full name the proxy uses for that
        // surname, when it's used at least twice (or once with a middle initial) and nobody else has the surname.
        var wanted = HonorificMention().Matches(text).Select(m => m.Value.Split(' ')[^1]).Where(n => !result.ContainsKey(n)).ToHashSet(StringComparer.Ordinal);
        if (wanted.Count == 0) return result;
        foreach (var person in FirstNameBefore().Matches(text).Where(m => wanted.Contains(m.Groups["last"].Value) &&
                     !NotFirstName().IsMatch(m.Groups["first"].Value) && !TitleKeyword().IsMatch(m.Groups["first"].Value)).GroupBy(m => m.Groups["last"].Value, StringComparer.Ordinal))
        {
            var first = person.GroupBy(m => m.Groups["first"].Value, StringComparer.Ordinal).OrderByDescending(g => g.Count()).ToList();
            // "Tom" next to "Thomson" is likely one person; "Alan" next to "Mark" isn't.
            var middle = first[0].Select(m => m.Groups["middle"].Value).FirstOrDefault(i => i.Length > 0);
            if (first[0].Count() < 2 && middle is null || first.Skip(1).Any(g => g.Count() * (g.Key[0] == first[0].Key[0] ? 2 : 5) > first[0].Count())) continue;
            var name = middle is null ? $"{first[0].Key} {person.Key}" : $"{first[0].Key} {middle} {person.Key}";
            if (IsPlausibleName(name)) result[person.Key] = name;
        }
        return result;
    }

    [GeneratedRegex(@"^(?:Mr|Mrs|Ms|Dr)\.?\s+(\p{Lu}[\p{L}'’\-]+)\b", RegexOptions.IgnoreCase)] private static partial Regex HonorificSurnameStart();
    [GeneratedRegex(@"\b(?:Mr|Mrs|Ms|Dr)\.\s+\p{Lu}[\p{L}'’\-]+")] private static partial Regex HonorificMention();
    [GeneratedRegex(@"\b([A-Z][a-z]+(?:\s+[A-Z]\.)?\s+[A-Z][A-Za-z'\-]+)\s*(?:,\s*(?:age\s+\d{2}\s*,\s*)?|\(\d{2}\)\s*,?\s*|\s+is\s+(?:our\s+)?|\s*[-–—]\s*)(?:Chief|President|Vice\s+President|Executive\s+Vice|Senior\s+Vice|Former|Interim|Acting|Chairman|CEO|CFO|COO|General\s+Counsel|Treasurer|Secretary|Principal\s+Executive|Principal\s+Financial)\b")]
    private static partial Regex FullNameBeforeRole();
    // Looks ahead for the rest, so "The Dan Batrack" still finds Dan.
    [GeneratedRegex(@"(?<![\p{L}\-])(?<first>\p{Lu}\p{Ll}+(?:-\p{Lu}\p{Ll}+)?)(?= (?:(?<middle>\p{Lu}\.) )?(?<last>\p{Lu}[\p{L}'’\-]+))")] private static partial Regex FirstNameBefore();
    // "Mr. Vann", "Ms. Shoemaker Chief Legal Officer"; not "Mr. Darin Harris" or "Dr. Aart J. de Geus".
    [GeneratedRegex(@"^(?:Mr|Mrs|Ms|Dr)\.\s+\p{Lu}[\p{L}'’\-]+(?=\s*(?:$|[,(]|(?:Jr|Sr|I{2,3}|IV|VP|Chief|President|Vice|Executive|Former|Chair|Chairman|CEO|CFO|COO|EVP|SVP|Senior|General|Interim|Co-|Group|Managing|Corporate|Secretary|Treasurer|Director|Founder)))")] private static partial Regex SurnameOnly();
    [GeneratedRegex(@"[.…]{3,}|\((?:[a-zA-Z]|[ivx]{1,4})\)|\(\d{1,2}[a-z]?(?:,\s*\d{1,2}[a-z]?)*\)|\((?:Note|retired|formerly|resigned|departed|until|through|effective|appointed)\b[^)]*\)|^\s*[""“][^""”]{1,20}[""”](?=\s+\p{Lu}\p{Ll}+\s+\p{Lu}\p{Ll})", RegexOptions.IgnoreCase)] private static partial Regex NameNote();
    // In the page's source, where the space can be "&#160;" or a tag.
    [GeneratedRegex(@"\b(?:Mr|Mrs|Ms|Dr)\.[\s&<]")] private static partial Regex Honorific();
    [GeneratedRegex(@"^\s+[A-Z]\.\s")] private static partial Regex InitialNext();
    [GeneratedRegex(@"^(?:Mr|Mrs|Ms|Dr|Messrs|And|For|With|While|When|If|As|To|By|In|Under|Since|But|The|Our|Each|Both|Name|Although|After|Before|During|Upon|From|Based|Because|Also|Then|Family|Estate|Trust)$")] private static partial Regex NotFirstName();
    [GeneratedRegex(@"^(?:Mr|Mrs|Ms|Dr)\.?\s+", RegexOptions.IgnoreCase)] private static partial Regex HonorificPrefix();
    [GeneratedRegex(@"^(Jr\.|Sr\.|Jr|Sr|II|III|IV)(?=[\s,]|$)(?!\s+(?:Vice|VP|Executive|Director|Manager)\b)", RegexOptions.IgnoreCase)] private static partial Regex SuffixStart();
    [GeneratedRegex(@"salary|bonus|stock|option|total|\byear\b|name|position|\(\s*\$\s*\)|compensation", RegexOptions.IgnoreCase)] private static partial Regex HeaderWord();
    [GeneratedRegex(@"(?<=\S)\s+\p{Lu}[\p{L}-]*\s+of\s+[^,]+?\s+(and|&)$")] private static partial Regex UnknownTitleBeforeAnd();
    [GeneratedRegex(@"\b(Chief|President|Officer|Vice|Executive|Former|Chairman|Chair|CEO|CFO|COO|CTO|General Counsel|Secretary|Treasurer|Director|Senior|EVP|SVP|Interim|Founder|Head|Managing|Principal|Corporate|Group|VP|Global|Strategic|Office|Special|Advisor|Co-\p{L}+)\b", RegexOptions.IgnoreCase)] private static partial Regex TitleKeyword();
}
