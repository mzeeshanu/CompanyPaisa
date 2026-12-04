using System.Text.RegularExpressions;

namespace CompanyPaisa.Extraction.DataSets;

/// <summary>
/// Reader D: the income statement as the SEC's own Financial Statement Data Sets give it. It shares no parsing with
/// readers A–C (the SEC did the extraction) and picks lines by its own rules: revenue is the statement's top line (a
/// general revenue total when one is printed, else the largest revenue or sales line, else a bank's interest and
/// dividend income); net income is the line tagged as the parent's net income, else the consolidated profit, else
/// what's left for common shareholders. Pure: one filing in, readings out.
/// </summary>
public static partial class DataSetReader
{
    public const string Name = "D";

    private static readonly string[] RevenueTotals = ["us-gaap:Revenues", "us-gaap:RevenuesNetOfInterestExpense", "ifrs-full:Revenue"];

    private static readonly string[] NetIncomeOrder =
    [
        "us-gaap:NetIncomeLoss", "ifrs-full:ProfitLossAttributableToOwnersOfParent", "us-gaap:ProfitLoss", "ifrs-full:ProfitLoss",
        "us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic",
    ];

    public static IReadOnlyList<Reading> Read(DataSetFiling filing)
    {
        // The first income statement in the filing; a combined income and comprehensive income statement is CI.
        var statement = filing.Lines.Where(l => l.Statement == "IS").ToList() is { Count: > 0 } income ? income
            : filing.Lines.Where(l => l.Statement == "CI").ToList();
        if (statement.Count == 0) return [];
        var first = statement.Min(l => l.Report);
        statement = statement.Where(l => l.Report == first).ToList();

        var transition = filing.Form.Contains("KT", StringComparison.OrdinalIgnoreCase);
        var periods = statement.SelectMany(l => l.Values)
            .Where(v => v.Quarters == 4 || (transition && v.Quarters >= 1))
            .Select(v => (v.End, v.Quarters)).Distinct().OrderByDescending(p => p.End).ToList();

        var readings = new List<Reading>();
        foreach (var (end, quarters) in periods)
        {
            var shown = statement.Select(l => (Line: l, Value: l.Values.FirstOrDefault(v => v.End == end && v.Quarters == quarters)))
                .Where(x => x.Value is not null).Select(x => (x.Line, Value: x.Value!)).ToList();
            if (RevenueLine(shown) is { } revenue) readings.Add(ToReading(filing, Measure.Revenue, revenue.Line, revenue.Value));
            if (NetIncomeLine(shown) is { } profit) readings.Add(ToReading(filing, Measure.NetIncome, profit.Line, profit.Value));
        }
        return readings;
    }

    internal static (DataSetLine Line, DataSetValue Value)? RevenueLine(IReadOnlyList<(DataSetLine Line, DataSetValue Value)> shown)
    {
        var revenue = shown.Where(x => !NotRevenue().IsMatch(x.Line.Label)
                                       && (RevenueConcept().IsMatch(Concept(x.Line))
                                           || (RevenueWords().IsMatch(x.Line.Label) && !NotRevenueConcept().IsMatch(x.Line.Tag)))).ToList();
        // Revenue net of excise and sales taxes is the headline when the statement also prints it gross of them.
        if (revenue.Any(x => Concept(x.Line) == "us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax"))
            revenue = revenue.Where(x => Concept(x.Line) != "us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax").ToList();
        var totals = revenue.Where(x => RevenueTotals.Contains(Concept(x.Line))).ToList();
        if (totals.Count > 0) return totals.MaxBy(x => x.Value.Value);
        if (revenue.Count > 0) return revenue.MaxBy(x => x.Value.Value);
        var interest = shown.FirstOrDefault(x => Concept(x.Line) == "us-gaap:InterestAndDividendIncomeOperating");
        return interest.Line is null ? null : interest;
    }

    internal static (DataSetLine Line, DataSetValue Value)? NetIncomeLine(IReadOnlyList<(DataSetLine Line, DataSetValue Value)> shown)
    {
        foreach (var concept in NetIncomeOrder)
        {
            var match = shown.FirstOrDefault(x => Concept(x.Line) == concept);
            if (match.Line is not null) return match;
        }
        return null;
    }

    private static Reading ToReading(DataSetFiling filing, Measure measure, DataSetLine line, DataSetValue value) =>
        new(Name, filing.Cik, filing.Accession, filing.Form, filing.Filed, measure,
            Start: value.End.AddMonths(-3 * value.Quarters).AddDays(1), value.End, value.Value, value.Unit, Concept(line), line.Label,
            Headline: true, Note: $"SEC data set, statement R{line.Report} line {line.Line}");

    /// <summary>prefix:Name. us-gaap/2024 → us-gaap, ifrs/2024 → ifrs-full; a company's own element (versioned by its
    /// accession) gets the prefix "ext".</summary>
    internal static string Concept(DataSetLine line)
    {
        var taxonomy = line.Version.Split('/')[0];
        var prefix = taxonomy switch
        {
            "us-gaap" or "dei" or "srt" => taxonomy,
            "ifrs" => "ifrs-full",
            _ => "ext",
        };
        return $"{prefix}:{line.Tag}";
    }

    [GeneratedRegex(@"\b(revenues?|sales)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RevenueWords();
    [GeneratedRegex(@":(Revenues|Revenue|RevenuesNetOfInterestExpense|RevenueFromContractWithCustomer\w*|SalesRevenue\w*|RealEstateRevenueNet|OperatingLeaseLeaseIncome|RegulatedAndUnregulatedOperatingRevenue|ElectricUtilityRevenue|RevenueFromContractsWithCustomers)$")]
    private static partial Regex RevenueConcept();
    [GeneratedRegex(@"\b(cost|costs|expenses?|gains?|losses|deferred|unearned|per share|receivable|commissions?)\b|\bsales? of\b", RegexOptions.IgnoreCase)]
    private static partial Regex NotRevenue();
    /// <summary>An element named for an expense, cost, gain or loss isn't revenue whatever its label says ("Sales and marketing").</summary>
    [GeneratedRegex(@"Expense|Cost|Gain|Loss")]
    private static partial Regex NotRevenueConcept();
}
