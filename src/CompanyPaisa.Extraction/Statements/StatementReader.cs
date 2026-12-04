using System.Text;
using System.Text.RegularExpressions;

namespace CompanyPaisa.Extraction.Statements;

/// <summary>
/// Reader B: the income statement as the company presents it. It takes the filing's statement page (the R page the
/// SEC renders from the company's own presentation) and picks the line the company itself prints as total revenue
/// and as net income; the exact value comes from the XBRL instance for that line's concept and period, so the page's
/// rounding to millions doesn't matter. Knows nothing of company facts or the order of concepts reader A prefers.
/// </summary>
public sealed partial class StatementReader : IFactReader
{
    public string Name => "B";

    public IReadOnlyList<Reading> Read(FilingInput filing)
    {
        var pages = filing.Documents.Names.Where(n => RPageName().IsMatch(n))
            .OrderBy(n => int.Parse(RPageName().Match(n).Groups[1].Value)).ToList();
        if (pages.Count == 0) return [];
        var instance = InstanceOf(filing.Documents);

        foreach (var name in pages)
        {
            if (filing.Documents.Read(name) is not { } bytes) continue;
            var page = RPage.Parse(Encoding.UTF8.GetString(bytes));
            var years = page.Columns.Select((c, i) => (c, i)).Where(x => x.c.Months is >= 11 and <= 13 || (x.c.Months > 0 && IsTransition(filing.Form))).ToList();
            if (years.Count == 0) continue;
            var revenue = RevenueLine(page.Rows);
            var netIncome = NetIncomeLine(page.Rows);
            if (revenue is null && netIncome is null) continue;

            var readings = new List<Reading>();
            foreach (var (column, i) in years)
            {
                if (revenue is not null && Read(filing, page, revenue, Measure.Revenue, column, i, instance) is { } r) readings.Add(r);
                if (netIncome is not null && Read(filing, page, netIncome, Measure.NetIncome, column, i, instance) is { } n) readings.Add(n);
            }
            if (readings.Count > 0) return readings;   // the first page that is an income statement
        }
        return [];
    }

    private Reading? Read(FilingInput filing, RPage page, RRow row, Measure measure, RColumn column, int i, XbrlInstance? instance)
    {
        var shown = i < row.Values.Count ? row.Values[i] : null;
        // The page gives the end and the length; the instance gives the start. Without the instance, a year back.
        var exact = row.Concept.Length > 0 ? instance?.Find(row.Concept, null, column.End) : null;
        if (exact is not null && shown is { } s && !Close(exact.Value, s, page.Scale)) exact = null;   // another period or context
        if (exact is null && shown is null) return null;
        var start = exact?.Start ?? column.End.AddMonths(-column.Months).AddDays(1);
        var note = exact is null ? "value as printed on the statement page (not found in the instance)" : null;
        return new Reading(Name, filing.Cik, filing.Accession, filing.Form, filing.Filed, measure, start, column.End,
            exact?.Value ?? shown!.Value, exact?.Unit ?? page.Currency ?? "USD", row.Concept, row.Label, Headline: true, note);
    }

    /// <summary>The instance's value rounds to what the page prints (within one unit of the page's scale).</summary>
    private static bool Close(decimal exact, decimal shown, decimal scale) => Math.Abs(exact - shown) <= Math.Max(scale, 1m);

    /// <summary>
    /// The revenue line: the statement's own total of revenues or sales. Totals cascade down a statement (product
    /// revenues, then total revenues), so the last total wins, and a total of only one kind ("Total non-interest
    /// revenues", "Total other revenues") gives way to an unqualified one. With no total, the first line labelled or
    /// tagged as revenue or sales; with none of those, a bank's total interest and dividend income. Never costs,
    /// expenses, gains, deferred or per-share lines.
    /// </summary>
    internal static RRow? RevenueLine(IReadOnlyList<RRow> rows)
    {
        var candidates = rows.Where(r => r.Values.Any(v => v is not null) && IsRevenueCandidate(r)).ToList();
        var totals = candidates.Where(r => TotalRevenueLabel().IsMatch(r.Label)).ToList();
        if (totals.LastOrDefault(r => !QualifiedTotal().IsMatch(r.Label)) is { } total) return total;
        // Only a partial total ("Total non-interest revenues"): the net revenue line below it, if there is one (a bank's
        // "Net revenues, including net interest income").
        if (totals.LastOrDefault() is { } partial)
            return candidates.Skip(candidates.IndexOf(partial) + 1).LastOrDefault(r => NetRevenueLabel().IsMatch(r.Label)) ?? partial;
        // A bank that prints no revenue line: its top line, total interest and dividend income.
        return candidates.FirstOrDefault()
               ?? rows.FirstOrDefault(r => r.Values.Any(v => v is not null)
                                           && (r.Concept.EndsWith(":InterestAndDividendIncomeOperating", StringComparison.Ordinal) || TotalInterestIncome().IsMatch(r.Label)));
    }

    /// <summary>
    /// Labelled or tagged as revenue or sales, and not a cost, gain or per-share line ("net of interest expense" is how a
    /// bank's total is named, not an expense line). A sale of assets ("Sales of loans", "Commissions from insurance
    /// sales") is revenue only when it is tagged as revenue.
    /// </summary>
    private static bool IsRevenueCandidate(RRow r)
    {
        var label = NetOfInterestExpense().Replace(r.Label, "");
        if (NotRevenue().IsMatch(label)) return false;
        var concept = RevenueConcept().IsMatch(r.Concept);
        if (!concept && AssetSale().IsMatch(label)) return false;
        return concept || RevenueLabel().IsMatch(label);
    }

    /// <summary>
    /// The net income line: the one tagged NetIncomeLoss (what belongs to the company's shareholders); else a line
    /// labelled net income or profit attributable to the parent or its shareholders; else the bottom line (ProfitLoss,
    /// "Net income", "Profit for the year"). Never per-share or non-controlling lines.
    /// </summary>
    internal static RRow? NetIncomeLine(IReadOnlyList<RRow> rows)
    {
        var lines = rows.Where(r => r.Values.Any(v => v is not null) && !NotNetIncome().IsMatch(r.Label)).ToList();
        return lines.FirstOrDefault(r => r.Concept is "us-gaap:NetIncomeLoss")
               ?? lines.FirstOrDefault(r => r.Concept is "ifrs-full:ProfitLossAttributableToOwnersOfParent")
               ?? lines.FirstOrDefault(r => NetIncomeLabel().IsMatch(r.Label) && AttributableToParent().IsMatch(r.Label))
               ?? lines.FirstOrDefault(r => r.Concept is "us-gaap:ProfitLoss" or "ifrs-full:ProfitLoss")
               ?? lines.FirstOrDefault(r => NetIncomeLabel().IsMatch(r.Label));
    }

    private static XbrlInstance? InstanceOf(IFilingDocuments documents)
    {
        var name = documents.Names.FirstOrDefault(n => n.EndsWith("_htm.xml", StringComparison.OrdinalIgnoreCase))
                   ?? documents.Names.FirstOrDefault(n => InstanceName().IsMatch(n) && !Linkbase().IsMatch(n));
        if (name is null || documents.Read(name) is not { } bytes) return null;
        using var stream = new MemoryStream(bytes);
        return XbrlInstance.Parse(stream);
    }

    private static bool IsTransition(string form) => form.Contains("KT", StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"^R(\d+)\.htm$", RegexOptions.IgnoreCase)]
    private static partial Regex RPageName();
    [GeneratedRegex(@"\d{8}\.xml$", RegexOptions.IgnoreCase)]
    private static partial Regex InstanceName();
    [GeneratedRegex(@"_(cal|def|lab|pre)\.xml$", RegexOptions.IgnoreCase)]
    private static partial Regex Linkbase();
    [GeneratedRegex(@"\b(revenues?|sales)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RevenueLabel();
    [GeneratedRegex(@"^total\b.*\b(revenues?|sales)\b|^(net )?revenues?,? (net|total)$|^total net (revenues?|sales)", RegexOptions.IgnoreCase)]
    private static partial Regex TotalRevenueLabel();
    [GeneratedRegex(@"^(net revenues?|revenues?,? net)\b", RegexOptions.IgnoreCase)]
    private static partial Regex NetRevenueLabel();
    [GeneratedRegex(@"\b(non-?interest|interest|fee|fees|other|product|products|service|services|rental|lease)\b.*\b(revenues?|sales)\b", RegexOptions.IgnoreCase)]
    private static partial Regex QualifiedTotal();
    [GeneratedRegex(@":(Revenues|RevenueFromContractWithCustomer\w*|SalesRevenue\w*|Revenue|RevenuesNetOfInterestExpense)$")]
    private static partial Regex RevenueConcept();
    [GeneratedRegex(@"\b(cost|costs|expenses?|deferred|unearned|per share|marketing|selling|receivable|gains?|losses)\b", RegexOptions.IgnoreCase)]
    private static partial Regex NotRevenue();
    [GeneratedRegex(@",?\s*net of interest expense\b", RegexOptions.IgnoreCase)]
    private static partial Regex NetOfInterestExpense();
    [GeneratedRegex(@"\bsales? of\b|\bfrom\b.*\bsales\b|\bcommissions?\b", RegexOptions.IgnoreCase)]
    private static partial Regex AssetSale();
    [GeneratedRegex(@"^total interest (and dividend )?income$", RegexOptions.IgnoreCase)]
    private static partial Regex TotalInterestIncome();
    [GeneratedRegex(@"^net (income|earnings|loss|\(loss\)|profit)|^(income|earnings|profit|loss)\b.*\bfor the (year|period)$|^net (\(loss\) )?income \(loss\)", RegexOptions.IgnoreCase)]
    private static partial Regex NetIncomeLabel();
    [GeneratedRegex(@"attributable to\b.*\b(parent|company|shareholders|stockholders|owners|common|[A-Z][a-z]+ (Inc|Corp|plc|Ltd))", RegexOptions.IgnoreCase)]
    private static partial Regex AttributableToParent();
    [GeneratedRegex(@"per (share|unit)|noncontrolling|non-controlling|minority|comprehensive|before|continuing operations$|from continuing|discontinued|preferred", RegexOptions.IgnoreCase)]
    private static partial Regex NotNetIncome();
}
