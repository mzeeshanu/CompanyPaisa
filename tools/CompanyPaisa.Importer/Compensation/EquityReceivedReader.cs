using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CompanyPaisa.Importer.Compensation;

/// <summary>What one person got from equity in a year. Zero = the table says nothing; null = it couldn't be told.</summary>
/// <param name="OptionsExercised">The gain on the options they used, before tax.</param>
/// <param name="StockVested">The value of the shares that became theirs, on that day.</param>
public sealed record EquityReceived(string Name, decimal? OptionsExercised, decimal? StockVested);

/// <summary>
/// Reads a proxy's "Option Exercises and Stock Vested" table (Reg S-K Item 402(g), CP-199): what executives received in the last
/// fiscal year from equity promised in any year. Only rows of people in the same proxy's Summary Compensation Table are taken,
/// which keeps directors' and other tables out. Smaller reporting companies may leave the table out.
/// </summary>
public static partial class EquityReceivedReader
{
    private enum Kind { Options, Stock, Count }
    private sealed record Column(int Start, int End, Kind Kind, bool Total);
    private sealed record Person(string Name, string First, string Last);
    private sealed record Table(bool SaysRealized, bool HasOptions, bool HasStock, Dictionary<string, (decimal? Options, decimal? Stock)> People);

    /// <param name="people">The names in the pay table's newest year.</param>
    public static IReadOnlyList<EquityReceived> Read(string html, IReadOnlyCollection<string> people)
    {
        var known = people.Distinct(StringComparer.Ordinal).Select(ToPerson).OfType<Person>().ToList();
        if (known.Count == 0) return [];
        var tables = SummaryCompensationTableParser.Tables(html).Where(MayBe).Select(t => ReadTable(t, known)).OfType<Table>().OrderByDescending(t => t.SaysRealized)
            .ThenByDescending(t => t.HasOptions && t.HasStock).ThenByDescending(t => t.People.Count).ToList();   // RadNet also lists each sale in a table of its own
        if (tables.Count == 0) return [];
        var best = tables[0];
        // Continued on the next page, under the same headings (Lululemon).
        foreach (var more in tables.Skip(1).Where(t => t.SaysRealized == best.SaysRealized && t.HasOptions == best.HasOptions && t.HasStock == best.HasStock))
            foreach (var (name, values) in more.People) best.People.TryAdd(name, values);
        // A few print the options and the shares as two tables.
        if (best.HasOptions != best.HasStock && tables.Find(t => t.HasOptions == best.HasStock && t.HasStock == best.HasOptions) is { } half)
        {
            var (options, stock) = best.HasOptions ? (best, half) : (half, best);
            best = new(best.SaysRealized, true, true, options.People.Keys.Union(stock.People.Keys).ToDictionary(k => k,
                k => (options.People.GetValueOrDefault(k).Options, stock.People.GetValueOrDefault(k).Stock)));
        }
        // A column nobody had anything in may be left out of the table.
        return [.. best.People.Select(p => new EquityReceived(p.Key, best.HasOptions ? p.Value.Options : 0, best.HasStock ? p.Value.Stock : 0))];
    }

    private static bool MayBe(string table) => Realized().IsMatch(table) && VestOrExercise().IsMatch(table);

    private static Table? ReadTable(string html, List<Person> known)
    {
        var grid = HtmlTableGrid.Build(html);
        var first = grid.FindIndex(r => !r.Exists(c => HeadingWord().IsMatch(c.Text)) && Find(Label(r), known) is not null);   // Liberty's Michael Stock isn't "Stock Awards"
        if (first <= 0) return null;
        // This table's own words. Without them it is one of new grants (Veracyte, CNX), whose value is an estimate.
        var headings = string.Join(" ", grid.Take(first).SelectMany(r => r).Select(c => c.Text));
        if (!Realized().IsMatch(headings)) return null;
        // Payments on leaving, options still held: other tables, whatever their other columns say (Winmark, Seven Hills).
        if (grid.Take(first).Any(r => r.Exists(c => OtherTable().IsMatch(c.Text)))) return null;
        var columns = Columns(grid.Take(first).ToList(), grid.Skip(first).ToList());
        // The value always stands beside the number of shares; a table of perks has no such column (InterDigital).
        if (!columns.Exists(c => c.Kind != Kind.Count) || !columns.Exists(c => c.Kind == Kind.Count)) return null;

        var found = new Dictionary<string, List<(bool Total, decimal?[] Values)>>(StringComparer.Ordinal);
        string? current = null;
        foreach (var row in grid.Skip(first))
        {
            var label = Label(row);
            if (Find(label, known) is { } person) current = person.Name;
            else if (IsSomeoneElse(label)) current = null;
            if (current is null) continue;
            var cells = row.Where(c => c.Start >= columns[0].Start && c.Text.Length > 0).Select(c => (Cell: c, Amounts: Amounts(c.Text))).Where(c => c.Amounts is not null).ToList();
            if (cells.Count == 0) continue;
            // As many amounts as columns: read in order, whatever the grid says; otherwise by what is under each heading.
            var inOrder = cells.Count == columns.Count;
            decimal? At(int i)
            {
                var here = inOrder ? [cells[i]] : cells.Where(c => c.Cell.Overlaps(columns[i].Start, columns[i].End)).ToList();
                if (here.Count == 1) return Sum(here[0].Amounts!);
                // Left blank beside other amounts: nothing. Words we can't read there: not known.
                return here.Count == 0 && !row.Exists(c => c.Overlaps(columns[i].Start, columns[i].End) && c.Text.Any(char.IsLetterOrDigit)) ? 0 : null;
            }
            var values = Enumerable.Range(0, columns.Count).Select(At).ToArray();
            if (!found.TryGetValue(current, out var rows)) found[current] = rows = [];
            rows.Add((TotalWord().IsMatch(label), values));
        }

        var scale = Thousands().IsMatch(headings) ? 1000 : 1;
        var people = new Dictionary<string, (decimal?, decimal?)>(StringComparer.Ordinal);
        foreach (var (name, rows) in found)
        {
            var (options, stock) = (Received(rows, columns, Kind.Options) * scale, Received(rows, columns, Kind.Stock) * scale);
            // Essential Properties prints thousands without saying so: 285,206 shares for "$8,637". The unit isn't clear, so neither is the value.
            var shares = Received(rows, columns, Kind.Count) ?? 0;
            if ((options ?? 0) + (stock ?? 0) is > 0 and var value && shares >= 1000 && value < shares * 0.05m) continue;
            if (options is not null || stock is not null) people[name] = (options, stock);
        }
        return people.Count == 0 ? null : new(headings.Contains("reali", StringComparison.OrdinalIgnoreCase), columns.Exists(c => c.Kind == Kind.Options), columns.Exists(c => c.Kind == Kind.Stock), people);
    }

    /// <summary>"John Doe, Former President", who isn't in the pay table: not a second award of the person above. "President and CEO" on its own is.</summary>
    private static bool IsSomeoneElse(string label) => label.Length > 0 && !AwardWord().IsMatch(label) &&
        (HonorificStart().IsMatch(label) || SummaryCompensationTableParser.IsPlausibleName(SummaryCompensationTableParser.SplitNameAndTitle(label).Name));

    /// <summary>One kind's value for a person: over its columns, then over the person's rows, using a printed total where there is one.</summary>
    private static decimal? Received(List<(bool Total, decimal?[] Values)> rows, List<Column> columns, Kind kind)
    {
        var at = columns.Select((c, i) => (c, i)).Where(x => x.c.Kind == kind).ToList();
        if (at.Exists(x => x.c.Total)) at = at.Where(x => x.c.Total).Take(1).ToList();
        var perRow = rows.Select(r => (r.Total, Value: at.Select(x => r.Values[x.i]).Aggregate((decimal?)null, (a, v) => v is null ? a : (a ?? 0) + v))).Where(r => r.Value is not null).ToList();
        if (perRow.Count == 0 || perRow.Exists(r => r.Value < 0)) return null;
        var total = perRow.Where(r => r.Total).ToList();
        return total.Count == 1 ? total[0].Value : Sum(perRow.Select(r => r.Value!.Value).ToList());
    }

    /// <summary>The last of three or more is their total when it equals the ones before it.</summary>
    private static decimal Sum(List<decimal> parts) =>
        parts.Count > 2 && parts[^1] > 0 && Math.Abs(parts.Take(parts.Count - 1).Sum() - parts[^1]) <= 2 ? parts[^1] : parts.Sum();

    /// <summary>The columns of numbers. What each holds is read from the lowest heading up, until it is clear.</summary>
    private static List<Column> Columns(List<List<GridCell>> header, List<List<GridCell>> data)
    {
        var width = data.Concat(header).Max(r => r.Max(c => c.End)) + 1;
        var texts = Enumerable.Range(0, width).Select(i => header.AsEnumerable().Reverse().SelectMany(r => r.Where(c => c.Overlaps(i, i) && c.Text.Length > 0).Select(c => c.Text)).ToList()).ToList();
        var columns = new List<Column>();
        Kind? counted = null;
        for (var i = 0; i < width;)
        {
            var j = i;
            while (j + 1 < width && texts[j + 1].SequenceEqual(texts[i])) j++;
            if (Classify(texts[i]) is var (value, act, total) && value is not null)
            {
                // A bare "Value Realized" is about the shares counted just before it (Community Trust).
                act ??= value == true ? counted : null;
                if (value == false) columns.Add(new(i, j, Kind.Count, false));
                else if (act is { } kind) columns.Add(new(i, j, kind, total));
                counted = value == false ? act : null;
            }
            i = j + 1;
        }
        return columns;
    }

    /// <summary>Whether a column is a value or a number of shares (null: neither), and which act it is about.</summary>
    private static (bool? Value, Kind? Act, bool Total) Classify(List<string> bottomUp)
    {
        if (NotReceived().IsMatch(string.Join(" ", bottomUp))) return default;
        var text = "";
        bool? value = null;
        foreach (var part in bottomUp)
        {
            text = ShareName().Replace(part, "shares") + " " + text;
            if (value is null)
            {
                if (ValueWord().IsMatch(text)) value = true;
                else if (CountWord().IsMatch(text)) value = false;
                else continue;
            }
            var options = OptionWord().IsMatch(text);
            var stock = (value == true ? StockWord() : VestWord()).IsMatch(OptionWord().Replace(text, " "));
            // "Value realized on exercise" under "Option awards", or "on vesting": the act decides over the award's name.
            if (options && stock) (options, stock) = (text.Contains("exercise", StringComparison.OrdinalIgnoreCase), text.Contains("vest", StringComparison.OrdinalIgnoreCase));
            if (options != stock) return (value, options ? Kind.Options : Kind.Stock, TotalWord().IsMatch(text));
        }
        return (value, null, false);
    }

    /// <summary>The words left of the first amount.</summary>
    private static string Label(List<GridCell> row)
    {
        var words = row.Where(c => c.Text.Length > 0).TakeWhile(c => Amounts(c.Text) is null && c.Text is not "$").Select(c => c.Text);
        return Spaces().Replace(Note().Replace(string.Join(" ", words), " "), " ").Trim();
    }

    /// <summary>The amounts in a cell, several when a person's awards are printed one under the other; null when it holds something else.</summary>
    private static List<decimal>? Amounts(string text)
    {
        var t = Note().Replace(text, " ").Replace("$", " ").Trim();
        if (t.Length == 0) return null;
        if (Nothing().IsMatch(t)) return [0];
        t = TrailingNote().Replace(t, "");
        if (PointForComma().IsMatch(t)) t = t.Replace('.', ',');   // Great Ajax: "78.940" between "110,102" and "58,020"
        var pieces = t.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var amounts = pieces.Select(p => Number().IsMatch(p) || Nothing().IsMatch(p) ? SummaryCompensationTableParser.ParseAmount(p) ?? 0 : (decimal?)null).ToList();
        return amounts.Contains(null) ? null : [.. amounts.Select(a => a!.Value)];
    }

    private static Person? Find(string label, List<Person> known)
    {
        var words = Words(label).Take(8).ToList();
        if (words.Count == 0) return null;
        var same = known.Where(p => words.Contains(p.Last)).ToList();
        if (same.Count == 0) return null;
        var exact = same.Where(p => words.Contains(p.First) || words[0].Length == 1 && words[0][0] == p.First[0]).ToList();
        if (exact.Count == 1) return exact[0];
        // "Mr. Cook", "Tim Cook" for Timothy: the surname must be in its place, and nobody else's.
        return same.Count == 1 && words.IndexOf(same[0].Last) <= 2 ? same[0] : null;
    }

    private static Person? ToPerson(string name)
    {
        var words = Words(AfterName().Replace(name, "")).ToList();
        return words.Count < 2 ? null : new(name, words[0], words[^1]);
    }

    private static IEnumerable<string> Words(string text) =>
        Word().Matches(string.Concat(text.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)).Replace("'", "").ToLowerInvariant())
            .Select(m => m.Value).Where(w => w is not ("mr" or "ms" or "mrs" or "dr" or "jr" or "sr" or "ii" or "iii" or "iv"));

    [GeneratedRegex(@"reali[sz]ed|received|acquired", RegexOptions.IgnoreCase)] private static partial Regex Realized();
    [GeneratedRegex(@"vest|exercise|(option|stock)\s+awards", RegexOptions.IgnoreCase)] private static partial Regex VestOrExercise();
    [GeneratedRegex(@"\bvalue|\bgain|amount reali[sz]ed|\$\s*\)", RegexOptions.IgnoreCase)] private static partial Regex ValueWord();
    [GeneratedRegex(@"number|\bshares\b|\bunits\b|#", RegexOptions.IgnoreCase)] private static partial Regex CountWord();
    [GeneratedRegex(@"\b(stock |share )?options?\b|exercis\w*|\bSARs?\b|(stock |share )?appreciation", RegexOptions.IgnoreCase)] private static partial Regex OptionWord();
    [GeneratedRegex(@"vest|stock|share|restricted|\bRSU|\bPSU|\bunit", RegexOptions.IgnoreCase)] private static partial Regex StockWord();
    [GeneratedRegex(@"vest", RegexOptions.IgnoreCase)] private static partial Regex VestWord();
    [GeneratedRegex(@"not (yet )?vest|unvested|unexercis|exercisable|exercise price|expiration|accelerat|terminat", RegexOptions.IgnoreCase)] private static partial Regex OtherTable();
    [GeneratedRegex(@"price|change[- ](in|of)[- ]control|market value of|outstanding|contribution|per share|intrinsic", RegexOptions.IgnoreCase)] private static partial Regex NotReceived();
    [GeneratedRegex(@"\btotals?\b|aggregate total", RegexOptions.IgnoreCase)] private static partial Regex TotalWord();
    [GeneratedRegex(@"in thousands|\(\s*\$\s*000|\$000|000['’]?s", RegexOptions.IgnoreCase)] private static partial Regex Thousands();
    [GeneratedRegex(@"award|\bRSU|\bPSU|restricted|performance|stock|share|option|unit|\bplan\b|grant|\bLTIP?\b|class|common|capital|vest|incentive|annual|deferred|equity|retention", RegexOptions.IgnoreCase)] private static partial Regex AwardWord();
    [GeneratedRegex(@"\(\s*(?:\d{1,2}|[a-z]{1,2})(?:\s*[,&]\s*(?:\d{1,2}|[a-z]{1,2}))*\s*\)|\*|†|‡|[¹²³]", RegexOptions.IgnoreCase)] private static partial Regex Note();
    [GeneratedRegex(@"(?<=\d,\d{3}(?:\.\d+)?)\s+\d{1,2}$")] private static partial Regex TrailingNote();
    [GeneratedRegex(@"^(?:[-–—]+|n/?a|none|nil|0(\.0+)?)$", RegexOptions.IgnoreCase)] private static partial Regex Nothing();
    [GeneratedRegex(@"^\(?(?:\d{1,3}(?:,\d{3})+|\d+)(?:\.\d+)?\)?$")] private static partial Regex Number();
    [GeneratedRegex(@"^\d{1,3}\.\d{3}$")] private static partial Regex PointForComma();
    [GeneratedRegex(@"\bawards\b|\bnumber of\b|reali[sz]ed", RegexOptions.IgnoreCase)] private static partial Regex HeadingWord();
    [GeneratedRegex(@",?\s+(?:Ph\.?\s?D|M\.?D|J\.?D|CPA|Esq|PEO|PFO|CEO|CFO)\.?(?=\s|,|$)")] private static partial Regex AfterName();
    [GeneratedRegex(@"[\p{L}]+")] private static partial Regex Word();
    [GeneratedRegex(@"^(?:Mr|Mrs|Ms|Dr)\.\s")] private static partial Regex HonorificStart();
    /// <summary>1st Source's two kinds of share, not what they were worth.</summary>
    [GeneratedRegex(@"\b(?:book|market) value shares?\b", RegexOptions.IgnoreCase)] private static partial Regex ShareName();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
}
