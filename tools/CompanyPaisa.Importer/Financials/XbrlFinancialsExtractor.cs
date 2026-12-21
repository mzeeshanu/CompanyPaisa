using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;

namespace CompanyPaisa.Importer.Financials;

/// <summary>Turns SEC XBRL "company facts" into annual and quarterly revenue / net income.</summary>
public interface IFinancialsExtractor
{
    /// <param name="statement">The newest annual report's own top line (EdgarTools), used where it can be proved right.</param>
    FinancialsResult Extract(string companyId, long cik, string companyFactsJson, int years, StatementReading? statement = null);
}

public sealed record FinancialsResult(IReadOnlyList<FinancialPeriod> Periods, string? RevenueConcept, IReadOnlyList<string> Notes)
{
    public decimal? LatestAnnualRevenue => Periods.Where(p => p.PeriodType == PeriodType.Annual).OrderBy(p => p.FiscalYear).LastOrDefault()?.Revenue;
    public DateOnly? LatestPeriodEnd { get; init; }
    /// <summary>The end of the newest year the annual reports state: the company's real year end (EDGAR's own record has
    /// 31 December for many June, May or April year ends, e.g. CACI and Aehr).</summary>
    public DateOnly? LatestYearEnd { get; init; }
    /// <summary>Currency the figures are in (ISO code) — Canadian companies often report in CAD.</summary>
    public string Currency { get; init; } = "USD";
}

/// <summary>
/// Company facts give the history; the annual report's income statement (<see cref="StatementReading"/>) settles which
/// of several tagged lines is the revenue. See docs/edgartools-plan.md for why neither source is trusted alone.
/// </summary>
public sealed partial class XbrlFinancialsExtractor : IFinancialsExtractor
{
    // Revenue candidates; per period the largest one tagged wins (companies switch concepts over the years, ASC 606 etc.).
    private static readonly string[] RevenueConcepts =
    [
        "Revenues", "RevenueFromContractWithCustomerExcludingAssessedTax", "RevenueFromContractWithCustomerIncludingAssessedTax",
        "SalesRevenueNet", "SalesRevenueGoodsNet", "SalesRevenueServicesNet", "RevenuesNetOfInterestExpense",
        "RealEstateRevenueNet", "OperatingLeasesIncomeStatementLeaseRevenue", "RevenueMineralSales", "ElectricUtilityRevenue",
        "RegulatedAndUnregulatedOperatingRevenue",   // a utility's total operating revenues (Duke 2017)
        "RevenuesExcludingInterestAndDividends"      // an asset manager's total revenues (WisdomTree 2019–20)
    ];
    private static readonly string[] NetIncomeConcepts =
    [
        "NetIncomeLoss", "ProfitLoss", "NetIncomeLossAvailableToCommonStockholdersBasic", "IncomeLossFromContinuingOperations"
    ];
    // IFRS (Canadian 40-F filers and other foreign companies that file XBRL with the SEC).
    private static readonly string[] IfrsRevenueConcepts =
    [
        "Revenue", "RevenueFromContractsWithCustomers", "RevenueFromSaleOfGoods", "RevenueFromRenderingOfServices", "RevenueAndOperatingIncome"
    ];
    private static readonly string[] IfrsNetIncomeConcepts = ["ProfitLoss", "ProfitLossAttributableToOwnersOfParent"];

    internal sealed record Fact(DateOnly? Start, DateOnly End, decimal Value, string? Frame, string Accession, string Filed = "");

    public FinancialsResult Extract(string companyId, long cik, string json, int years, StatementReading? statement = null)
    {
        var notes = new List<string>();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("facts", out var facts))
            return new FinancialsResult([], null, ["No XBRL facts."]);
        _payTables = PayTableFilings(facts);
        try
        {
            return Extract(companyId, cik, facts, years, statement, notes);
        }
        finally
        {
            _payTables = null;
        }
    }

    /// <summary>
    /// Filings that carry only a pay-versus-performance table (a 10-K/A adding Part III, as Newmark's of April 2026): the
    /// table tags each year's consolidated net income, which is not the figure the annual report gives (Newmark's 2024
    /// $85.5M against $61.2M for its shareholders). Like proxy statements, they are no source of financials.
    /// </summary>
    [ThreadStatic] private static HashSet<string>? _payTables;

    private static readonly string[] PayTableTags = ["PeoActuallyPaidCompAmt", "NonPeoNeoAvgCompActuallyPaidAmt", "PeoTotalCompAmt", "NonPeoNeoAvgTotalCompAmt"];

    internal static HashSet<string> PayTableFilings(JsonElement facts)
    {
        var concepts = new Dictionary<string, int>();
        var withTable = new HashSet<string>();
        foreach (var taxonomy in facts.EnumerateObject())
            foreach (var concept in taxonomy.Value.EnumerateObject())
            {
                if (!concept.Value.TryGetProperty("units", out var units)) continue;
                var seen = new HashSet<string>();
                foreach (var unit in units.EnumerateObject())
                    foreach (var f in unit.Value.EnumerateArray())
                        if (f.TryGetProperty("accn", out var a) && a.GetString() is { } accn && seen.Add(accn))
                        {
                            concepts[accn] = concepts.GetValueOrDefault(accn) + 1;
                            if (PayTableTags.Contains(concept.Name)) withTable.Add(accn);
                        }
            }
        // An annual report that includes the table has hundreds of other tags; one that is only the table has a handful.
        return withTable.Where(a => concepts[a] < 30).ToHashSet();
    }

    private FinancialsResult Extract(string companyId, long cik, JsonElement facts, int years, StatementReading? statement, List<string> notes)
    {

        // US GAAP or IFRS, whichever has the newest revenue: a company that switched standards (Agnico Eagle, Alcon)
        // keeps its old US GAAP facts forever, and those would freeze its figures in the year it switched.
        JsonElement gaap = default;
        string[] revenueConcepts = RevenueConcepts, netIncomeConcepts = NetIncomeConcepts;
        var hasGaap = facts.TryGetProperty("us-gaap", out var usGaap);
        var hasIfrs = facts.TryGetProperty("ifrs-full", out var ifrs);
        if (hasIfrs && (!hasGaap || LatestEnd(ifrs, IfrsRevenueConcepts) > LatestEnd(usGaap, RevenueConcepts)))
            (gaap, revenueConcepts, netIncomeConcepts) = (ifrs, IfrsRevenueConcepts, IfrsNetIncomeConcepts);
        else if (hasGaap)
            gaap = usGaap;
        else
            return new FinancialsResult([], null, ["No us-gaap or IFRS XBRL facts."]);

        // The reporting currency: US dollars when the company reports in them, else the currency most of its revenue facts use.
        var currency = ReportingCurrency(gaap, revenueConcepts);
        if (currency != "USD") notes.Add($"Reports in {currency}.");

        // Per period, the largest revenue line tagged: a total is never smaller than its own sub-lines, and companies also
        // tag segment or product lines without dimensions (Acadia Healthcare's 2018 "Revenues" was $1.9bn of $3.0bn).
        // Banks: interest & dividend income + non-interest income is a candidate too, but only for periods where the bank
        // doesn't tag its own headline "net revenues" (net of interest expense): Goldman's 2025 total net revenues are
        // $58.3bn, while gross interest income plus non-interest revenues come to $125bn.
        const string BankRevenue = "InterestAndDividendIncomeOperating + NoninterestIncome";
        var netOfInterestFrames = Facts(gaap, "RevenuesNetOfInterestExpense", currency).Select(f => f.Frame).OfType<string>().ToHashSet();
        var candidates = revenueConcepts.Select(c => (c, (IEnumerable<Fact>)Facts(gaap, c, currency)))
            .Append((BankRevenue, SumByFrame(InterestIncome(gaap, currency), NoninterestIncome(gaap, currency))
                .Values.Where(f => !netOfInterestFrames.Contains(f.Frame!))));
        var chosen = LargestByFrame(WithoutThresholds(candidates));
        UseLeaseIncome(gaap, currency, chosen);
        var lenderFrames = UseNetRevenueForBanks(gaap, currency, chosen, BankRevenue, notes);
        var (netIncome, _) = MergeByFrame(gaap, netIncomeConcepts, currency);
        FixProfitSigns(gaap, currency, netIncome);
        if (statement is not null) UseStatementRevenue(gaap, currency, statement, chosen, netIncome, lenderFrames, notes);
        // After the statement check, which matches the report's bottom line: that is the group's profit (FG Communities 2024).
        if (netIncomeConcepts == NetIncomeConcepts) UseShareholdersProfit(gaap, currency, netIncome);
        else UseOwnersShare(gaap, currency, netIncome);
        var revenueConcept = chosen.Values.GroupBy(b => b.Concept).MaxBy(g => g.Count())?.Key;
        var revenue = chosen.ToDictionary(kv => kv.Key, kv => kv.Value.Fact);
        if (revenueConcept == BankRevenue) notes.Add("Revenue = interest & dividend income + non-interest income (bank).");
        if (revenue.Count == 0) return new FinancialsResult([], null, ["No revenue facts in XBRL."]);
        if (YearDatedAsQuarter(revenue, netIncome) is { } misdated) notes.Add($"Year's revenue tagged with the fourth quarter's dates: {misdated}.");

        // ---- annual: frames "CY2023" (≈12-month duration) ----
        var annual = revenue.Where(kv => AnnualFrame().IsMatch(kv.Key))
            .Select(kv => (Rev: kv.Value, Ni: netIncome.GetValueOrDefault(kv.Key)))
            .Where(x => x.Ni is not null)
            .Select(x => new FinancialPeriod
            {
                CompanyId = companyId,
                PeriodType = PeriodType.Annual,
                FiscalYear = FiscalYearLabel(x.Rev.End),
                Revenue = x.Rev.Value,
                NetIncome = x.Ni!.Value,
                SourceFiling = FilingUrl(cik, x.Rev.Accession)
            })
            .GroupBy(p => p.FiscalYear).Select(g => g.Last())
            .OrderBy(p => p.FiscalYear).ToList();

        // ---- quarterly: frames "CY2023Q2"; derive the missing fiscal Q4 = annual − other three ----
        var quarters = new Dictionary<(int Y, int Q), (decimal Rev, decimal Ni, string Acc)>();
        foreach (var (frame, f) in revenue)
        {
            var m = QuarterFrame().Match(frame);
            if (!m.Success || netIncome.GetValueOrDefault(frame) is not { } ni) continue;
            quarters[(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture))] = (f.Value, ni.Value, f.Accession);
        }
        // A quarterly report missing from the SEC's feed (Dow's Q2 2026) leaves the year to date: six or nine months less
        // the quarters around it. Only where the result is the size of the other quarters.
        var fromYearToDate = 0;
        foreach (var (frame, ytd) in revenue)
        {
            var m = YearToDateFrame().Match(frame);
            if (!m.Success || netIncome.GetValueOrDefault(frame) is not { } yni) continue;
            var last = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) * 4 + int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) - 1;
            var count = ytd.End.DayNumber - ytd.Start!.Value.DayNumber > 225 ? 3 : 2;
            var inPeriod = Enumerable.Range(last - count + 1, count).Select(i => (Y: i / 4, Q: i % 4 + 1)).ToList();
            var missing = inPeriod.Where(q => !quarters.ContainsKey(q)).ToList();
            if (missing.Count != 1) continue;
            var others = inPeriod.Where(q => q != missing[0]).Select(q => quarters[q]).ToList();
            var rest = ytd.Value - others.Sum(o => o.Rev);
            var usual = others.Average(o => o.Rev);
            if (rest < 0 || usual <= 0 || rest < usual / 3 || rest > usual * 3) continue;
            quarters[missing[0]] = (rest, yni.Value - others.Sum(o => o.Ni), ytd.Accession);
            fromYearToDate++;
        }
        if (fromYearToDate > 0) notes.Add($"{fromYearToDate} quarter(s) derived from the year to date less the other quarters.");

        var derived = 0;
        foreach (var (frame, a) in revenue.Where(kv => AnnualFrame().IsMatch(kv.Key)))
        {
            if (a.Start is null || netIncome.GetValueOrDefault(frame) is not { } ani) continue;
            var inYear = QuartersOfYear(a.End).ToList();
            var missing = inYear.Where(q => !quarters.ContainsKey(q)).ToList();
            if (inYear.Count != 4 || missing.Count != 1) continue;
            var others = inYear.Where(q => q != missing[0]).Select(q => quarters[q]).ToList();
            // A negative remainder means the year and its quarters were measured differently; leave that quarter out.
            if (a.Value - others.Sum(o => o.Rev) < 0) continue;
            quarters[missing[0]] = (a.Value - others.Sum(o => o.Rev), ani.Value - others.Sum(o => o.Ni), a.Accession);
            derived++;
        }
        if (derived > 0) notes.Add($"{derived} fourth quarter(s) derived as annual minus the other three quarters.");

        // A year restated later (a business sold, an accounting change) no longer matches the quarters as first reported.
        // Keep the restated year and drop those quarters, so a chart never mixes the two bases.
        // Before that, look for one consistent set among every version of the year's quarters (as first reported, as the
        // annual report lists them, as later reports restate them): Honeywell's 2025 quarters were restated in its 10-K and
        // Q3 again after the 2026 spin-off, so the newest version of each mixed bases; the 10-K's four add up to the year.
        var restated = 0;
        var consistent = 0;
        var yearEnds = revenue.Where(kv => AnnualFrame().IsMatch(kv.Key)).Select(kv => kv.Value.End).Distinct().Order().ToList();
        foreach (var (frame, a) in revenue.Where(kv => AnnualFrame().IsMatch(kv.Key)))
        {
            if (a.Start is null) continue;
            var inYear = QuartersOfYear(a.End).ToList();
            var have = inYear.Count(quarters.ContainsKey);
            if (inYear.Count != 4 || have < 3) continue;
            if (have == 4 && Math.Abs(inYear.Sum(q => quarters[q].Rev) - a.Value) <= 0.02m * Math.Abs(a.Value)) continue;
            if (have == 3) continue;   // a fourth quarter that couldn't be derived: nothing was mixed
            var yearConcept = chosen.TryGetValue(frame, out var c) ? c.Concept : revenueConcept;
            if (yearConcept is not null && ConsistentQuarters(gaap, currency, yearConcept, netIncomeConcepts, a, netIncome.GetValueOrDefault(frame), inYear, yearEnds) is { } set)
            {
                foreach (var (q, v) in set) quarters[q] = v;
                consistent++;
                continue;
            }
            foreach (var q in inYear) quarters.Remove(q);
            restated++;
        }
        if (consistent > 0) notes.Add($"{consistent} restated year(s) shown with a consistent set of quarters that adds up to the year.");
        if (restated > 0) notes.Add($"{restated} year(s) restated after their quarters were reported; those quarters left out.");

        if (statement is not null && lenderFrames.Count == 0)
        {
            var fromReport = StatementOnlyYears(companyId, cik, statement, revenue, netIncome, annual);
            if (fromReport > 0) notes.Add($"{fromReport} year(s) whose revenue the SEC's figures lack, taken from the annual report.");
        }
        var preRevenue = PreRevenueYears(companyId, cik, gaap, currency, revenue, netIncome, quarters, statement, annual);
        if (preRevenue > 0) notes.Add($"{preRevenue} year(s) with a net result and no revenue line, shown with no revenue.");

        var latestYear = annual.Count > 0 ? annual[^1].FiscalYear : DateTime.UtcNow.Year;
        var fromYear = latestYear - years + 1;
        var quarterly = quarters
            .Where(kv => kv.Key.Y >= fromYear - 1)
            .OrderBy(kv => kv.Key.Y).ThenBy(kv => kv.Key.Q)
            .Select(kv => new FinancialPeriod
            {
                CompanyId = companyId,
                PeriodType = PeriodType.Quarterly,
                FiscalYear = kv.Key.Y,
                FiscalQuarter = kv.Key.Q,
                Revenue = kv.Value.Rev,
                NetIncome = kv.Value.Ni,
                SourceFiling = FilingUrl(cik, kv.Value.Acc)
            }).ToList();

        var periods = annual.Where(p => p.FiscalYear >= fromYear).Concat(WithoutImpossibleQuarters(quarterly, annual.Where(p => p.FiscalYear >= fromYear).ToList())).ToList();
        var latestEnd = revenue.Values.Max(f => f.End);
        var yearEnd = revenue.Values.Where(f => f.Start is { } s && f.End.DayNumber - s.DayNumber > 300).Select(f => (DateOnly?)f.End).Max();
        return new FinancialsResult(periods, revenueConcept, notes) { LatestPeriodEnd = latestEnd, LatestYearEnd = yearEnd, Currency = currency };
    }

    /// <summary>
    /// Years the SEC's company facts give a net result for but no revenue, while the annual report's income statement
    /// prints both (Geron 2024–25, Asure 2024–25: their revenue lines are tagged in a way the company facts leave out).
    /// Added only where the statement's net income for the same year end agrees with the company facts' within 0.5%,
    /// which shows the column is the same period, currency and units; the line is labelled as the whole of revenue (or,
    /// unlabelled, the same statement's labelled column agrees with a year we have); and no larger revenue total is printed.
    /// </summary>
    private static int StatementOnlyYears(string companyId, long cik, StatementReading statement, Dictionary<string, Fact> revenue,
        Dictionary<string, Fact> netIncome, List<FinancialPeriod> annual)
    {
        // An unlabelled line is trusted only when a labelled column of the same statement matches a year we read ourselves.
        var anchored = statement.Years.Any(y => y.Label is { } l && IsHeadline(l) && y.Revenue is > 0
            && annual.Any(p => p.FiscalYear == FiscalYearLabel(y.End) && Math.Abs(p.Revenue - y.Revenue.Value) <= 0.01m * y.Revenue.Value));
        var added = 0;
        foreach (var (frame, ni) in netIncome.Where(kv => AnnualFrame().IsMatch(kv.Key) && !revenue.ContainsKey(kv.Key)))
        {
            if (ni.Start is not { } start || ni.End.DayNumber - start.DayNumber is < 350 or > 380 || ni.Value == 0) continue;
            var year = FiscalYearLabel(ni.End);
            if (annual.Any(p => p.FiscalYear == year)) continue;
            var column = statement.Years.SingleOrDefault(y => Math.Abs(y.End.DayNumber - ni.End.DayNumber) <= 7);
            if (column is not { Revenue: > 0 and var rev, NetIncome: { } profit }) continue;
            if (Math.Abs(profit - ni.Value) > 0.005m * Math.Abs(ni.Value)) continue;
            if (column.Label is { } label ? !IsHeadline(label) : !anchored) continue;
            if (column.LargestTotal is { } total && total > rev * 1.01m) continue;
            annual.Add(new FinancialPeriod
            {
                CompanyId = companyId,
                PeriodType = PeriodType.Annual,
                FiscalYear = year,
                Revenue = rev,
                NetIncome = ni.Value,
                SourceFiling = FilingUrl(cik, statement.Accession)
            });
            added++;
        }
        if (added > 0) annual.Sort((a, b) => a.FiscalYear.CompareTo(b.FiscalYear));
        return added;
    }

    /// <summary>
    /// Years an annual report gives a net result for but no revenue line: a company before its first sale (Oklo, Vera
    /// Therapeutics, Nautilus), whose income statement starts at operating expenses. Shown with no revenue, as their quarters
    /// already are, rather than left out. Only where nothing revenue-like is tagged anywhere in the year (Milestone's
    /// collaboration revenue, a quarter's sales) and the report's own statement shows none: a revenue line we don't read
    /// stays a gap, never a zero.
    /// </summary>
    private static int PreRevenueYears(string companyId, long cik, JsonElement gaap, string currency, Dictionary<string, Fact> revenue,
        Dictionary<string, Fact> netIncome, Dictionary<(int Y, int Q), (decimal Rev, decimal Ni, string Acc)> quarters,
        StatementReading? statement, List<FinancialPeriod> annual)
    {
        var added = 0;
        List<(DateOnly? Start, DateOnly End)>? revenueLike = null;
        foreach (var (frame, ni) in netIncome.Where(kv => AnnualFrame().IsMatch(kv.Key) && !revenue.ContainsKey(kv.Key)).OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            if (ni.Start is not { } start || ni.End.DayNumber - start.DayNumber is < 350 or > 380) continue;
            var year = FiscalYearLabel(ni.End);
            if (annual.Any(p => p.FiscalYear == year)) continue;
            if (QuartersOfYear(ni.End).Any(q => quarters.TryGetValue(q, out var v) && v.Rev != 0)) continue;
            if (statement?.Years.Any(y => Math.Abs(y.End.DayNumber - ni.End.DayNumber) <= 7 && y.Revenue is not (null or 0)) == true) continue;
            // No revenue tagged is not enough: American Homes 4 Rent's recent income statements are missing from the SEC's
            // figures altogether. The year's own lines must show there was none: an operating loss the size of the
            // operating expenses (Oklo, Vera), or a net loss of most of them (Nautilus, which tags no operating loss).
            // Or every quarter of the year tagged with revenue of zero (Zion Oil & Gas, which tags no expenses total).
            var expenses = YearValue(gaap, "OperatingExpenses", currency, start, ni.End) ?? YearValue(gaap, "CostsAndExpenses", currency, start, ni.End);
            var zeroQuarters = QuartersOfYear(ni.End).All(q => revenue.TryGetValue($"CY{q.Y}Q{q.Q}", out var r) && r.Value == 0);
            if (expenses is not > 0 && !zeroQuarters) continue;
            var operating = YearValue(gaap, "OperatingIncomeLoss", currency, start, ni.End);
            var noSales = expenses is not > 0 ? ni.Value < 0
                : operating is { } op ? Math.Abs(op + expenses.Value) <= 0.005m * expenses.Value : ni.Value <= -0.8m * expenses.Value;
            if (!noSales) continue;
            revenueLike ??= RevenueLikePeriods(gaap, currency);
            if (revenueLike.Any(p => p.End.DayNumber > start.DayNumber && p.End.DayNumber <= ni.End.DayNumber + 7
                                     && (p.Start ?? p.End).DayNumber >= start.DayNumber - 7)) continue;
            annual.Add(new FinancialPeriod
            {
                CompanyId = companyId,
                PeriodType = PeriodType.Annual,
                FiscalYear = year,
                Revenue = 0,
                NetIncome = ni.Value,
                SourceFiling = FilingUrl(cik, ni.Accession)
            });
            added++;
        }
        if (added > 0) annual.Sort((a, b) => a.FiscalYear.CompareTo(b.FiscalYear));
        return added;
    }

    /// <summary>A concept's value for the period from <paramref name="start"/> to <paramref name="end"/> (within a week), newest filing first.</summary>
    private static decimal? YearValue(JsonElement gaap, string concept, string currency, DateOnly start, DateOnly end) =>
        Facts(gaap, concept, currency).Where(f => f.Start is { } s && Math.Abs(s.DayNumber - start.DayNumber) <= 7 && Math.Abs(f.End.DayNumber - end.DayNumber) <= 7)
            .OrderByDescending(f => f.Filed, StringComparer.Ordinal).Select(f => (decimal?)f.Value).FirstOrDefault();

    /// <summary>Periods with a non-zero fact whose concept names revenue or sales (not deferred, receivable, pro forma or costs).</summary>
    private static List<(DateOnly? Start, DateOnly End)> RevenueLikePeriods(JsonElement gaap, string currency)
    {
        var list = new List<(DateOnly?, DateOnly)>();
        foreach (var concept in gaap.EnumerateObject())
        {
            if (!RevenueLikeConcept().IsMatch(concept.Name) || NotRevenueConcept().IsMatch(concept.Name)) continue;
            if (!concept.Value.TryGetProperty("units", out var units) || !units.TryGetProperty(currency, out var facts)) continue;
            foreach (var f in facts.EnumerateArray())
            {
                if (!f.TryGetProperty("val", out var v) || v.ValueKind != JsonValueKind.Number || v.GetDecimal() == 0) continue;
                if (!f.TryGetProperty("end", out var e) || !DateOnly.TryParse(e.GetString(), CultureInfo.InvariantCulture, out var end)) continue;
                DateOnly? start = f.TryGetProperty("start", out var s) && DateOnly.TryParse(s.GetString(), CultureInfo.InvariantCulture, out var sd) ? sd : null;
                if (start is null) continue;   // a balance, not a period's revenue
                list.Add((start, end));
            }
        }
        return list;
    }

    [GeneratedRegex("Revenue|Sales")] private static partial Regex RevenueLikeConcept();
    [GeneratedRegex("ProForma|Deferred|Receivable|Cost|Proceeds|Gain|Loss|Unearned|Remaining|Percent|Tax|Expense|Escrow|Unbilled|Contract(Asset|Liabilit)|Allowance|Discount|Reserve|Return|Share|Stock|Securities|Investments|Property|Assets|Equity|Growth|Rate")]
    private static partial Regex NotRevenueConcept();

    /// <summary>Retail-style years ending in January/February belong to the previous fiscal year (see <see cref="FinancialPeriod.FiscalYearOf"/>).</summary>
    internal static int FiscalYearLabel(DateOnly end) => FinancialPeriod.FiscalYearOf(end);

    /// <summary>The four quarter labels of the year ending on <paramref name="end"/>.</summary>
    private static IEnumerable<(int Y, int Q)> QuartersOfYear(DateOnly end)
    {
        var (y, q) = QuarterLabel(end);
        for (var i = 3; i >= 0; i--)
        {
            var index = y * 4 + q - 1 - i;
            yield return (index / 4, index % 4 + 1);
        }
    }

    /// <summary>
    /// The calendar quarter a period ending on <paramref name="end"/> is labelled with: the one holding the day 35 days
    /// before it ends, which is the quarter a 13-week quarter mostly covers (to 31 January is Q4, to 30 April is Q1).
    /// </summary>
    internal static (int Y, int Q) QuarterLabel(DateOnly end)
    {
        var d = end.AddDays(-35);
        return (d.Year, (d.Month - 1) / 3 + 1);
    }

    /// <summary>
    /// "CY2025" for a year's duration labelled 2025, "CY2025Q3" for a quarter's, null for any other length. A quarter is
    /// numbered by its place in the fiscal year (Kroger's 16-week first quarter and the three 12-week ones are first to
    /// fourth), and the fiscal year's last quarter takes the label of the calendar quarter it ends in (see
    /// <see cref="QuarterLabel"/>), so the four labels always differ and follow on from year to year.
    /// </summary>
    /// <param name="yearEnds">The company's fiscal year-ends, oldest first.</param>
    internal static string? PeriodKey(Fact f, IReadOnlyList<DateOnly>? yearEnds = null)
    {
        if (f.Start is not { } start) return null;
        var days = f.End.DayNumber - start.DayNumber;
        if (days is >= 330 and <= 395) return string.Create(CultureInfo.InvariantCulture, $"CY{FiscalYearLabel(f.End)}");
        // The year-end before this period: a quarter's place is how many quarters of time have passed since then.
        var before = yearEnds?.LastOrDefault(e => e < f.End.AddDays(-20)) ?? default;
        var known = before != default && f.End.DayNumber - before.DayNumber <= 395;
        var place = known ? Math.Clamp((int)Math.Round((f.End.DayNumber - before.DayNumber) / 91.3), 1, 4) : 0;
        int index;
        if (known)
        {
            var (by, bq) = QuarterLabel(before);
            index = by * 4 + bq - 1 + place;
        }
        else
        {
            var (y, q) = QuarterLabel(f.End);
            index = y * 4 + q - 1;
        }
        var key = string.Create(CultureInfo.InvariantCulture, $"CY{index / 4}Q{index % 4 + 1}");
        if (days is >= 60 and <= 125) return key;
        // Six or nine months from the start of the fiscal year: "CY2026Q3T", the year to date through that quarter.
        if (known && place is 2 or 3 && days is >= 150 and <= 300 && Math.Abs(start.DayNumber - before.DayNumber - 1) <= 7) return key + "T";
        return null;
    }

    /// <summary>
    /// The year's four quarters from one consistent set of versions: each quarter's revenue as some report states it, the
    /// four adding up to the year within 0.5% (one may be missing and is then the year less the other three). The newest
    /// versions win among sets that fit. Profit is the same report's figure for that quarter. Null when no set fits.
    /// </summary>
    private static Dictionary<(int Y, int Q), (decimal Rev, decimal Ni, string Acc)>? ConsistentQuarters(JsonElement gaap, string currency,
        string concept, IEnumerable<string> netIncomeConcepts, Fact year, Fact? yearProfit, List<(int Y, int Q)> inYear, IReadOnlyList<DateOnly> yearEnds)
    {
        if (yearProfit is null || year.Value <= 0) return null;
        var labels = inYear.ToHashSet();
        (int Y, int Q)? Label(Fact f) =>
            PeriodKey(f, yearEnds) is { } k && QuarterFrame().Match(k) is { Success: true } m
                ? (int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture)) : null;
        // Every version of each quarter: distinct values, the newest filing of each.
        var versions = new Dictionary<(int Y, int Q), List<Fact>>();
        foreach (var f in Facts(gaap, concept, currency))
        {
            if (f.Start is not { } s || s < year.Start!.Value.AddDays(-7) || f.End > year.End || f.End.DayNumber - s.DayNumber is < 60 or > 125) continue;
            if (Label(f) is not { } q || !labels.Contains(q)) continue;
            if (!versions.TryGetValue(q, out var list)) versions[q] = list = [];
            list.Add(f);
        }
        foreach (var q in versions.Keys.ToList())
            versions[q] = versions[q].GroupBy(f => f.Value).Select(g => g.MaxBy(f => f.Filed, StringComparer.Ordinal)!)
                .OrderByDescending(f => f.Filed, StringComparer.Ordinal).Take(4).ToList();
        if (versions.Count < 3) return null;

        var profit = netIncomeConcepts.SelectMany(c => Facts(gaap, c, currency)).ToList();
        decimal? ProfitOf(Fact rev) => profit.FirstOrDefault(p => p.Accession == rev.Accession && p.Start == rev.Start && p.End == rev.End)?.Value;

        var known = inYear.Where(versions.ContainsKey).ToList();
        var missing = inYear.Where(q => !versions.ContainsKey(q)).ToList();
        List<Fact>? best = null;
        string bestRank = "";
        void Search(int i, List<Fact> picked)
        {
            if (i == known.Count)
            {
                var sum = picked.Sum(f => f.Value);
                if (missing.Count == 0 ? Math.Abs(sum - year.Value) > 0.005m * year.Value : !Plausible(year.Value - sum, picked)) return;
                if (picked.Any(f => ProfitOf(f) is null)) return;
                // The newest set: compare the filing dates, newest first.
                var rank = string.Join("|", picked.Select(f => f.Filed).OrderDescending(StringComparer.Ordinal));
                if (best is null || string.CompareOrdinal(rank, bestRank) > 0) { best = [.. picked]; bestRank = rank; }
                return;
            }
            foreach (var f in versions[known[i]]) { picked.Add(f); Search(i + 1, picked); picked.RemoveAt(picked.Count - 1); }
        }
        static bool Plausible(decimal rest, List<Fact> others)
        {
            var usual = others.Average(o => o.Value);
            return rest >= 0 && usual > 0 && rest >= usual / 3 && rest <= usual * 3;
        }
        Search(0, []);
        if (best is null) return null;

        var set = new Dictionary<(int Y, int Q), (decimal Rev, decimal Ni, string Acc)>();
        for (var i = 0; i < known.Count; i++) set[known[i]] = (best[i].Value, ProfitOf(best[i])!.Value, best[i].Accession);
        if (missing.Count == 1)
            set[missing[0]] = (year.Value - best.Sum(f => f.Value), yearProfit.Value - set.Values.Sum(v => v.Ni), year.Accession);
        return set;
    }

    /// <summary>
    /// A 10-K that tags the year's revenue with the fourth quarter's dates (L3Harris 2025: $21.9bn "from 4 October 2025 to
    /// 2 January 2026"): the year has a profit but no revenue, and that "quarter" comes from the same filing, ends on the
    /// year's last day and is several times the year's other quarters. It is the year's revenue. Returns the year fixed.
    /// </summary>
    private static int? YearDatedAsQuarter(Dictionary<string, Fact> revenue, Dictionary<string, Fact> netIncome)
    {
        int? fixedYear = null;
        foreach (var (frame, profit) in netIncome.Where(kv => AnnualFrame().IsMatch(kv.Key)).ToList())
        {
            if (revenue.ContainsKey(frame) || profit.Start is null) continue;
            var q4 = revenue.FirstOrDefault(kv => QuarterFrame().IsMatch(kv.Key) && kv.Value.Accession == profit.Accession && kv.Value.End == profit.End);
            if (q4.Key is null) continue;
            var others = QuartersOfYear(profit.End).Select(q => $"CY{q.Y}Q{q.Q}").Where(f => f != q4.Key && revenue.ContainsKey(f)).Select(f => revenue[f].Value).ToList();
            // The size of a year: three to five of the year's other quarters, all of them positive (a fund's gains and
            // losses swing too much to tell).
            if (others.Count < 2 || others.Any(v => v <= 0) || q4.Value.Value < 3 * others.Average() || q4.Value.Value > 5 * others.Average()) continue;
            revenue[frame] = q4.Value with { Start = profit.Start, Frame = frame };
            revenue.Remove(q4.Key);
            fixedYear = FiscalYearLabel(profit.End);
        }
        return fixedYear;
    }

    private static (Dictionary<string, Fact> ByFrame, string? Concept) MergeByFrame(JsonElement gaap, IEnumerable<string> concepts, string currency)
    {
        var result = new Dictionary<string, Fact>();
        string? first = null;
        foreach (var concept in concepts)
        {
            var any = false;
            foreach (var f in Facts(gaap, concept, currency).Where(f => f.Frame is not null))
                if (result.TryAdd(f.Frame!, f)) any = true;
            if (any) first ??= concept;
        }
        return (result, first);
    }

    /// <summary>
    /// The profit for the company's own shareholders where a report tags only the group's (ProfitLoss, which includes what
    /// minority holders earn): that less the minority's share for the same year (Invesco 2025: −$174.8M less $106.9M is
    /// −$281.7M; Freeport-McMoRan 2024: $4.40bn less $2.51bn; REX American 2025: $95.1M less $12.1M, tagged as the
    /// minority's share of continuing operations). With no minority figure the group's profit stands: "available to common
    /// shareholders" is no substitute (PNC tags it for continuing operations only: $2.7bn for 2020's $7.6bn).
    /// </summary>
    private static void UseShareholdersProfit(JsonElement gaap, string currency, Dictionary<string, Fact> profit)
    {
        Dictionary<string, Fact> Framed(string concept) =>
            Facts(gaap, concept, currency).Where(f => f.Frame is not null).GroupBy(f => f.Frame!).ToDictionary(g => g.Key, g => g.First());
        var own = Framed("NetIncomeLoss");
        var group = Framed("ProfitLoss");
        var minority = Framed("NetIncomeLossAttributableToNoncontrollingInterest");
        foreach (var (frame, f) in Framed("IncomeLossFromContinuingOperationsAttributableToNoncontrollingEntity")) minority.TryAdd(frame, f);
        foreach (var (frame, chosen) in profit.ToList())
            // Only a share smaller than the whole: before Fluence's listing its whole 2021 loss was the minority's, and the
            // company's own "zero" says nothing.
            if (!own.ContainsKey(frame) && group.TryGetValue(frame, out var whole) && chosen == whole && minority.TryGetValue(frame, out var theirs)
                && Math.Abs(theirs.Value) < 0.95m * Math.Abs(whole.Value))
                profit[frame] = whole with { Value = whole.Value - theirs.Value };
    }

    /// <summary>
    /// IFRS: the profit attributable to the owners of the parent wherever it is tagged, in place of the group's profit
    /// (the shareholders' share, decided 2026-11-28; Canada Goose 2025: C$94.8m, not C$103.6m). The group's profit is
    /// read first only so the statement check above can match the report's bottom line. CP-109 found 191 IFRS years
    /// showing the group's profit.
    /// </summary>
    private static void UseOwnersShare(JsonElement ifrs, string currency, Dictionary<string, Fact> profit)
    {
        foreach (var g in Facts(ifrs, "ProfitLossAttributableToOwnersOfParent", currency).Where(f => f.Frame is not null).GroupBy(f => f.Frame!))
            if (profit.ContainsKey(g.Key)) profit[g.Key] = g.First();
    }

    /// <summary>
    /// A profit tagged with the wrong sign: the same period's consolidated profit is about the same size with the other
    /// sign, and the pre-tax result agrees with that (MBIA's 2025 10-K gave 2024's $447M loss as a $435M profit, beside a
    /// $444M consolidated loss and a $441M pre-tax loss).
    /// </summary>
    private static void FixProfitSigns(JsonElement gaap, string currency, Dictionary<string, Fact> profit)
    {
        Dictionary<string, Fact> Framed(string concept) =>
            Facts(gaap, concept, currency).Where(f => f.Frame is not null).GroupBy(f => f.Frame!).ToDictionary(g => g.Key, g => g.First());
        var pretax = Framed("IncomeLossFromContinuingOperationsBeforeIncomeTaxesExtraordinaryItemsNoncontrollingInterest");
        if (pretax.Count == 0) return;
        var minority = Framed("NetIncomeLossAttributableToNoncontrollingInterest");
        foreach (var (frame, whole) in Framed("ProfitLoss"))
            if (AnnualFrame().IsMatch(frame) && profit.TryGetValue(frame, out var ours) && pretax.TryGetValue(frame, out var before)
                && Math.Sign(ours.Value) == -Math.Sign(whole.Value) && Math.Sign(before.Value) == Math.Sign(whole.Value)
                && Math.Abs(Math.Abs(ours.Value) - Math.Abs(whole.Value)) <= 0.1m * Math.Abs(whole.Value)
                && Math.Abs(Math.Abs(before.Value) - Math.Abs(whole.Value)) <= 0.3m * Math.Abs(whole.Value)
                // A big minority's share really can turn the group's profit into a loss for its own shareholders (Telos 2018).
                && (!minority.TryGetValue(frame, out var theirs) || Math.Abs(theirs.Value) <= 0.25m * Math.Abs(whole.Value)))
                profit[frame] = whole;
    }

    /// <summary>The largest value per frame across all candidates, with the concept it came from.</summary>
    private static Dictionary<string, (Fact Fact, string Concept)> LargestByFrame(IEnumerable<(string Concept, IEnumerable<Fact> Facts)> candidates)
    {
        var best = new Dictionary<string, (Fact Fact, string Concept)>();
        foreach (var (concept, facts) in candidates)
            foreach (var f in facts.Where(f => f.Frame is not null))
                if (!best.TryGetValue(f.Frame!, out var b) || f.Value > b.Fact.Value) best[f.Frame!] = (f, concept);
        return best;
    }

    /// <summary>
    /// A bank's headline revenue is net interest income + non-interest income (Bank of America 2025: $113.1bn, where gross
    /// interest income made it $191.6bn). Applies where the gross formula, or a line equal to it, would have been used.
    /// </summary>
    /// <returns>The periods in which the company reports as a lender.</returns>
    private static HashSet<string> UseNetRevenueForBanks(JsonElement gaap, string currency,
        Dictionary<string, (Fact Fact, string Concept)> chosen, string grossFormula, List<string> notes)
    {
        Dictionary<string, Fact> ByFrame(string concept) =>
            Facts(gaap, concept, currency).Where(f => f.Frame is not null).GroupBy(f => f.Frame!).ToDictionary(g => g.Key, g => g.First());

        var interest = InterestIncome(gaap, currency).Where(f => f.Frame is not null).GroupBy(f => f.Frame!).ToDictionary(g => g.Key, g => g.First());
        var other = NoninterestIncome(gaap, currency).Where(f => f.Frame is not null).GroupBy(f => f.Frame!).ToDictionary(g => g.Key, g => g.First());
        var net = ByFrame("InterestIncomeExpenseNet");
        var expense = ByFrame("InterestExpenseOperating");
        foreach (var (frame, f) in ByFrame("InterestExpense")) expense.TryAdd(frame, f);
        // Some banks tag what they pay on deposits as non-operating interest (NWPP's 2025 10-K: $15.4M).
        foreach (var (frame, f) in ByFrame("InterestExpenseNonoperating")) expense.TryAdd(frame, f);

        var lender = other.Keys.Where(f => net.ContainsKey(f) || interest.ContainsKey(f)).ToHashSet();
        var changed = 0;
        foreach (var frame in lender)
        {
            if (!chosen.TryGetValue(frame, out var current) || !interest.TryGetValue(frame, out var income)) continue;
            var gross = income.Value + other[frame].Value;
            if (current.Concept != grossFormula && Math.Abs(current.Fact.Value - gross) > 0.01m * Math.Abs(gross)) continue;
            decimal netInterest;
            // A negative tag contradicted by income less expense is a mistyped sign (Peoples Bancorp's 2020 10-K gave 2018's
            // $129.6M net interest income as -$129.6M).
            if (net.TryGetValue(frame, out var tagged)
                && !(tagged.Value < 0 && expense.TryGetValue(frame, out var cost) && income.Value - cost.Value > 0))
                netInterest = tagged.Value;
            else if (expense.TryGetValue(frame, out var paid)) netInterest = income.Value - paid.Value;
            else continue;
            chosen[frame] = (income with { Value = netInterest + other[frame].Value }, NetBankRevenue);
            changed++;
        }
        if (changed > 0) notes.Add("Revenue = net interest income + non-interest income (bank).");
        return lender;
    }

    private const string NetBankRevenue = "InterestIncomeExpenseNet + NoninterestIncome";

    /// <summary>
    /// A bank's gross interest income: "InterestAndDividendIncomeOperating", or "InterestIncomeOperating" for periods it
    /// doesn't tag (First Horizon 2020).
    /// </summary>
    private static IEnumerable<Fact> InterestIncome(JsonElement gaap, string currency)
    {
        var main = Facts(gaap, "InterestAndDividendIncomeOperating", currency).ToList();
        var covered = main.Select(f => f.Frame).OfType<string>().ToHashSet();
        var all = main.Concat(Facts(gaap, "InterestIncomeOperating", currency).Where(f => f.Frame is null || !covered.Contains(f.Frame))).ToList();
        return all.Concat(UntaggedFromTwin(all, Facts(gaap, "InterestAndFeeIncomeLoansAndLeases", currency).ToList()));
    }

    /// <summary>
    /// A bank's non-interest income: "NoninterestIncome", or, for periods it doesn't tag that total (United Bancorp since
    /// 2020), what its income statement implies: pre-tax income − net interest income after provisions + non-interest
    /// expenses. Derived only when the same sum gives the tagged total, within 1%, in every period that has both.
    /// </summary>
    private static IEnumerable<Fact> NoninterestIncome(JsonElement gaap, string currency)
    {
        var tagged = Facts(gaap, "NoninterestIncome", currency).ToList();
        Dictionary<string, Fact> ByFrame(params string[] concepts)
        {
            var d = new Dictionary<string, Fact>();
            foreach (var c in concepts) foreach (var f in Facts(gaap, c, currency)) if (f.Frame is not null) d.TryAdd(f.Frame, f);
            return d;
        }
        var pretax = ByFrame("IncomeLossFromContinuingOperationsBeforeIncomeTaxesExtraordinaryItemsNoncontrollingInterest",
            "IncomeLossFromContinuingOperationsBeforeIncomeTaxesMinorityInterestAndIncomeLossFromEquityMethodInvestments");
        var afterProvision = ByFrame("InterestIncomeExpenseAfterProvisionForLoanLoss");
        var expenses = ByFrame("NoninterestExpense");
        var derived = pretax.Where(kv => afterProvision.ContainsKey(kv.Key) && expenses.ContainsKey(kv.Key))
            .Select(kv => kv.Value with { Value = kv.Value.Value - afterProvision[kv.Key].Value + expenses[kv.Key].Value }).ToList();
        return tagged.Concat(UntaggedFromTwin(tagged, derived));
    }

    /// <summary>
    /// The <paramref name="twin"/>'s facts for periods <paramref name="facts"/> has none, when the two agree within 1% in
    /// every period both have (at least one): Blackstone Mortgage Trust, all of whose interest income is from loans, tags
    /// only the loans line from 2024.
    /// </summary>
    private static IEnumerable<Fact> UntaggedFromTwin(IReadOnlyList<Fact> facts, IReadOnlyList<Fact> twin)
    {
        var have = facts.Where(f => f.Frame is not null).GroupBy(f => f.Frame!).ToDictionary(g => g.Key, g => g.First().Value);
        var pairs = twin.Where(f => f.Frame is not null && have.ContainsKey(f.Frame)).ToList();
        if (pairs.Count == 0 || pairs.Any(f => Math.Abs(f.Value - have[f.Frame!]) > 0.01m * Math.Abs(have[f.Frame!]))) return [];
        return twin.Where(f => f.Frame is not null && !have.ContainsKey(f.Frame));
    }
    internal const string CorrectedNote = "Revenue taken from the annual report's income statement";

    /// <summary>
    /// Replaces a year's revenue with the statement's top line only when every check passes: not a lender; the same
    /// column's net income agrees with ours within 1% (so same period, currency and units); the line is labelled as the
    /// whole of revenue and no larger revenue total is printed; the SEC's company facts hold the same amount from the
    /// same report; and our figure isn't a restatement filed after that report.
    /// </summary>
    private static void UseStatementRevenue(JsonElement gaap, string currency, StatementReading statement,
        Dictionary<string, (Fact Fact, string Concept)> chosen, IReadOnlyDictionary<string, Fact> netIncome,
        IReadOnlySet<string> lenderFrames, List<string> notes)
    {
        var corrected = new HashSet<string>();
        var switches = new Dictionary<string, string>();   // rejected concept -> the statement's
        DateOnly? from = null;
        foreach (var year in statement.Years)
        {
            if (year.Revenue is not > 0 || year.NetIncome is not { } profit || profit == 0) continue;
            var revenue = year.Revenue.Value;
            if (year.Label is null || !HeadlineLabel().IsMatch(year.Label.Trim())) continue;
            if (year.LargestTotal is { } total && total > revenue * 1.01m) continue;

            var frame = chosen.FirstOrDefault(kv => AnnualFrame().IsMatch(kv.Key) && kv.Value.Fact.End == year.End).Key;
            if (frame is null || lenderFrames.Contains(frame)) continue;
            var (ours, oldConcept) = chosen[frame];
            if (Math.Abs(ours.Value - revenue) <= 0.01m * revenue) continue;
            if (!netIncome.TryGetValue(frame, out var ourProfit) || Math.Abs(ourProfit.Value - profit) > 0.01m * Math.Abs(profit)) continue;
            // A later filing may have restated the year; one that repeats the report's figure (B. Riley's 10-K/A a day
            // after its 10-K) hasn't.
            if (ours.Accession != statement.Accession && string.CompareOrdinal(ours.Filed, statement.Filed) > 0
                && FindInReport(gaap, currency, ours.Accession, year.End, revenue, year.Concept) is null) continue;
            if (FindInReport(gaap, currency, statement.Accession, year.End, revenue, year.Concept) is not { } found) continue;

            chosen[frame] = (found.Fact with { Frame = frame }, found.Concept);
            corrected.Add(frame);
            if (found.Concept != oldConcept) switches[oldConcept] = found.Concept;
            if (found.Fact.Start is { } start && (from is null || start < from)) from = start;
            notes.Add(string.Create(CultureInfo.InvariantCulture, $"{CorrectedNote}: {year.End:yyyy-MM-dd} {ours.Value:N0} -> {revenue:N0}."));
        }

        // Keep the history on one measure: wherever the rejected line was used and the statement's line is tagged too,
        // use that. A recent quarter with only the rejected line is left out rather than mixed in.
        foreach (var (rejected, headline) in switches)
        {
            var tagged = Facts(gaap, headline, currency).Where(f => f.Frame is not null).GroupBy(f => f.Frame!).ToDictionary(g => g.Key, g => g.First());
            foreach (var (frame, pick) in chosen.ToList())
            {
                // Any other line too, where the report's line is tagged (Americas Gold & Silver's 2022–23 gross sales
                // beside the reported revenue it moved to).
                if (pick.Concept == headline || corrected.Contains(frame)) continue;
                if (pick.Concept != rejected && !tagged.ContainsKey(frame)) continue;
                if (tagged.TryGetValue(frame, out var fact) && fact.Value > 0) chosen[frame] = (fact, headline);
                else if (QuarterFrame().IsMatch(frame) && pick.Fact.End >= from) chosen.Remove(frame);
            }
        }
    }

    /// <summary>The fact in that report with this year-end, a year's duration and this amount; the statement's concept first.</summary>
    private static (Fact Fact, string Concept)? FindInReport(JsonElement gaap, string currency, string accession, DateOnly end, decimal value, string? preferred)
    {
        var concepts = gaap.EnumerateObject().Select(p => p.Name).OrderByDescending(n => n == preferred);
        foreach (var concept in concepts)
            foreach (var f in Facts(gaap, concept, currency))
                if (f.Accession == accession && f.End == end && f.Value == value && f.Start is { } start && end.DayNumber - start.DayNumber is >= 300 and <= 400)
                    return (f, concept);
        return null;
    }

    /// <summary>End date of the newest fact for any of the concepts, in any currency.</summary>
    private static DateOnly LatestEnd(JsonElement taxonomy, IEnumerable<string> concepts)
    {
        var latest = DateOnly.MinValue;
        foreach (var concept in concepts)
            if (taxonomy.TryGetProperty(concept, out var c) && c.TryGetProperty("units", out var units))
                foreach (var unit in units.EnumerateObject())
                    foreach (var f in unit.Value.EnumerateArray())
                        if (f.TryGetProperty("end", out var e) && DateOnly.TryParse(e.GetString(), CultureInfo.InvariantCulture, out var end) && end > latest)
                            latest = end;
        return latest;
    }

    private static Dictionary<string, Fact> SumByFrame(IEnumerable<Fact> a, IEnumerable<Fact> b)
    {
        var bByFrame = b.Where(f => f.Frame is not null).GroupBy(f => f.Frame!).ToDictionary(g => g.Key, g => g.First());
        return a.Where(f => f.Frame is not null && bByFrame.ContainsKey(f.Frame))
            .GroupBy(f => f.Frame!)
            .ToDictionary(g => g.Key, g => g.First() with { Value = g.First().Value + bByFrame[g.Key].Value });
    }

    /// <summary>USD if any revenue fact is in dollars; otherwise the currency unit with the most revenue facts (e.g. CAD).</summary>
    private static string ReportingCurrency(JsonElement gaap, IEnumerable<string> concepts)
    {
        var counts = new Dictionary<string, int>();
        var newest = new Dictionary<string, string>();
        foreach (var concept in concepts)
            if (gaap.TryGetProperty(concept, out var c) && c.TryGetProperty("units", out var units))
                foreach (var unit in units.EnumerateObject().Where(u => u.Name.Length == 3 && u.Name.All(char.IsUpper)))
                {
                    counts[unit.Name] = counts.GetValueOrDefault(unit.Name) + unit.Value.GetArrayLength();
                    foreach (var f in unit.Value.EnumerateArray())
                        if (f.TryGetProperty("end", out var e) && e.GetString() is { } end && string.CompareOrdinal(end, newest.GetValueOrDefault(unit.Name)) > 0)
                            newest[unit.Name] = end;
                }
        if (counts.Count == 0) return "USD";
        var top = counts.MaxBy(kv => kv.Value).Key;
        if (!counts.TryGetValue("USD", out var usd)) return top;
        // A few stray dollar facts in an old report don't make a company a dollar reporter: Draganfly reports in Canadian
        // dollars, but one 6-K of August 2024 tagged its half year in US dollars, which left only those quarters on the site.
        // Dollars tagged beside the home currency in every report (Chinese filers' convenience columns) still win.
        var stale = top != "USD" && usd * 4 < counts[top] &&
                    DateOnly.TryParse(newest.GetValueOrDefault("USD"), CultureInfo.InvariantCulture, out var usdEnd) &&
                    DateOnly.TryParse(newest.GetValueOrDefault(top), CultureInfo.InvariantCulture, out var topEnd) &&
                    topEnd.DayNumber - usdEnd.DayNumber > 365;
        return stale ? top : "USD";
    }

    /// <summary>
    /// A concept's facts in one currency. One fact per period carries its key in <see cref="Fact.Frame"/>: "CY2023" for the
    /// fiscal year labelled 2023, "CY2023Q2" for the quarter labelled so (see <see cref="PeriodKey"/>); the rest have none.
    /// Facts from proxy statements are never used: their pay-versus-performance tables tag the year's net income too, often
    /// without the "in thousands" scale (Con Edison's 2023 proxy gave its $2.5 billion profit as $2,519,000).
    /// </summary>
    internal static IEnumerable<Fact> Facts(JsonElement gaap, string concept, string currency = "USD")
    {
        if (!gaap.TryGetProperty(concept, out var c) || !c.TryGetProperty("units", out var units) || !units.TryGetProperty(currency, out var usd))
            yield break;
        var all = new List<(Fact Fact, string Form, string Filed)>();
        foreach (var f in usd.EnumerateArray())
        {
            if (!f.TryGetProperty("end", out var endEl) || !DateOnly.TryParse(endEl.GetString(), CultureInfo.InvariantCulture, out var end)) continue;
            DateOnly? start = f.TryGetProperty("start", out var s) && DateOnly.TryParse(s.GetString(), CultureInfo.InvariantCulture, out var sd) ? sd : null;
            var frame = f.TryGetProperty("frame", out var fr) ? fr.GetString() : null;
            var form = f.TryGetProperty("form", out var fo) ? fo.GetString() ?? "" : "";
            var filed = f.TryGetProperty("filed", out var fi) ? fi.GetString() ?? "" : "";
            all.Add((new Fact(start, end, f.GetProperty("val").GetDecimal(), frame, f.TryGetProperty("accn", out var acc) ? acc.GetString() ?? "" : "", filed), form, filed));
        }
        // Every period is keyed by its own dates. The SEC's frames are calendar periods, and an off-calendar year loses
        // periods to them: Sysco's year to June 2025 is framed CY2024, so its year to June 2024 has no frame at all, and
        // Costco's 12-week Q2 and Q3 both fall nearest calendar Q1, so one of them has none.
        var reports = all.Where(x => !IsProxy(x.Form) && !AnothersStatements.Contains(x.Fact.Accession) && _payTables?.Contains(x.Fact.Accession) != true).ToList();
        var yearEnds = reports.Where(x => x.Fact.Start is { } s && x.Fact.End.DayNumber - s.DayNumber is >= 330 and <= 395)
            .Select(x => x.Fact.End).Distinct().Order().ToList();
        var usable = reports.Select(x => (x.Fact, x.Form, x.Filed, Key: PeriodKey(x.Fact, yearEnds))).ToList();
        // Where the company's years end now: its newest annual report's year (a 10-Q's trailing twelve months, as Amazon tags
        // to September, are no year-end).
        var currentYearEnd = reports.Where(x => IsAnnualReport(x.Form) && x.Fact.Start is { } s && x.Fact.End.DayNumber - s.DayNumber is >= 330 and <= 395)
            .Select(x => (DateOnly?)x.Fact.End).Max();
        var picked = new HashSet<(DateOnly?, DateOnly, decimal, string, string)>();
        foreach (var group in usable.Where(x => x.Key is not null).GroupBy(x => x.Key!))
        {
            var annual = AnnualFrame().IsMatch(group.Key);
            var target = annual ? 365 : 91;
            // Two different years under one label mean the company changed its year-end: the one ending where its years
            // end now continues its history (Magnera's year to September 2023, not Glatfelter's calendar 2023; ChronoScale's
            // year to May 2025, not its old calendar 2025; Myriad's calendar 2020, not its old year to June 2020). Then the
            // SEC's own pick, where it agrees.
            var period = group.GroupBy(x => (x.Fact.Start, x.Fact.End))
                // A full year first: Jefferies' eleven months to November 2017, its transition, are no year.
                .OrderByDescending(p => !annual || p.Key.End.DayNumber - p.Key.Start!.Value.DayNumber >= 350)
                .ThenByDescending(p => annual && currentYearEnd is { } now && SameTimeOfYear(p.Key.End, now))
                .ThenByDescending(p => p.Any(x => x.Fact.Frame == group.Key))
                .ThenByDescending(p => !annual || p.Any(x => !IsQuarterly(x.Form)))
                .ThenBy(p => Math.Abs(p.Key.End.DayNumber - p.Key.Start!.Value.DayNumber - target))
                .ThenByDescending(p => p.Key.End).First();
            // A whole year stated by mistake in a later 10-Q (Comfort Systems' Q1 2026 report tagged a quarter's $1.8bn as
            // 2025's revenue, over the 10-K's $9.1bn) yields to the annual report; otherwise the newest filing wins.
            var best = period.OrderByDescending(x => !annual || !IsQuarterly(x.Form))
                .ThenByDescending(x => x.Filed, StringComparer.Ordinal)
                .ThenByDescending(x => x.Fact.Frame == group.Key).First();
            picked.Add(Id(best.Fact));
        }
        foreach (var x in usable)
        {
            var frame = x.Key is null ? (x.Fact.Start is null ? x.Fact.Frame : null) : picked.Contains(Id(x.Fact)) ? x.Key : null;
            yield return InReportedUnits(x.Fact) with { Frame = frame };
        }

        static (DateOnly?, DateOnly, decimal, string, string) Id(Fact f) => (f.Start, f.End, f.Value, f.Accession, f.Filed);

        // A filing that added the "in thousands" scale to a full amount is exactly 1,000 or 1,000,000 times another of the
        // company's reports for the same period (INVE's 2023 10-K/A: a $1.62 trillion profit over the 10-K's $1.62 million).
        Fact InReportedUnits(Fact f)
        {
            if (Math.Abs(f.Value) < ScaleSlipFrom) return f;
            var right = reports.Where(x => x.Fact.Start == f.Start && x.Fact.End == f.End && x.Fact.Value != 0
                    && (Math.Abs(x.Fact.Value) * 1_000m == Math.Abs(f.Value) || Math.Abs(x.Fact.Value) * 1_000_000m == Math.Abs(f.Value)))
                .OrderByDescending(x => x.Filed, StringComparer.Ordinal).Select(x => x.Fact).FirstOrDefault();
            return right is null ? f : right with { Frame = f.Frame };
        }

        static bool IsQuarterly(string form) => form is "10-Q" or "10-Q/A";
        static bool IsAnnualReport(string form) => form is "10-K" or "10-K/A" or "10-KT" or "10-KT/A" or "20-F" or "20-F/A" or "40-F" or "40-F/A";
        static bool SameTimeOfYear(DateOnly a, DateOnly b) => Math.Abs(a.DayOfYear - b.DayOfYear) is var d && Math.Min(d, 365 - d) <= 10;
        static bool IsProxy(string form) => form.StartsWith("DEF 14", StringComparison.Ordinal) || form.StartsWith("DEFA14", StringComparison.Ordinal)
                                            || form.StartsWith("PRE 14", StringComparison.Ordinal) || form.StartsWith("DEFM14", StringComparison.Ordinal)
                                            || form.StartsWith("DEFR14", StringComparison.Ordinal) || form.StartsWith("PRER14", StringComparison.Ordinal)   // revised
                                            || form.StartsWith("DEFC14", StringComparison.Ordinal) || form.StartsWith("PREC14", StringComparison.Ordinal);  // contested
    }

    /// <summary>Only figures this large are checked for a scale slip: no small company's real figures get near it.</summary>
    private const decimal ScaleSlipFrom = 10_000_000_000m;

    /// <summary>
    /// Filings that tag another company's statements as the filer's own, found by two companies showing identical years:
    /// Essential Utilities' 8-K of 25 March 2026 carries American Water's 2023–25; Pinnacle Financial's 8-K of 2 March 2026,
    /// filed beside its 10-K, carries Synovus's (Synovus 2024 net income $482.5M; Pinnacle's own 10-K, $475.1M).
    /// </summary>
    private static readonly HashSet<string> AnothersStatements = ["0001193125-26-124163", "0002082866-26-000020"];

    /// <summary>The revenue ceilings of an "emerging growth company", which cover pages and notes get tagged with as revenue.</summary>
    private static readonly decimal[] GrowthCompanyCeilings = [1_070_000_000m, 1_235_000_000m];

    /// <summary>
    /// Leaves out a ceiling tagged as revenue (IonQ's "$1,235,000,000" 2022, beside $11M): exactly that amount, and over
    /// four times every other revenue figure the company gave within about a year of it.
    /// </summary>
    private static List<(string, IEnumerable<Fact>)> WithoutThresholds(IEnumerable<(string Concept, IEnumerable<Fact> Facts)> candidates)
    {
        var lists = candidates.Select(c => (c.Concept, Facts: c.Facts.ToList())).ToList();
        var others = lists.SelectMany(c => c.Facts).Where(f => !GrowthCompanyCeilings.Contains(f.Value)).ToList();
        return lists.Select(c => (c.Concept, (IEnumerable<Fact>)c.Facts.Where(f => !GrowthCompanyCeilings.Contains(f.Value)
            || others.Any(o => Math.Abs(o.End.DayNumber - f.End.DayNumber) <= 400 && o.Value * 4 >= f.Value)).ToList())).ToList();
    }

    /// <summary>
    /// A landlord that tags only its fee income as revenue: rent is the top line (Camden 2025: $1.57bn beside $13M of fees).
    /// Not for a bank.
    /// </summary>
    private static void UseLeaseIncome(JsonElement gaap, string currency, Dictionary<string, (Fact Fact, string Concept)> chosen)
    {
        const string Lease = "OperatingLeaseLeaseIncome";
        // Never a lender's: a bank's rent is a side line (Pathfinder's 2025 $372 thousand, tagged as $372M).
        var lender = new[] { "NoninterestIncome", "InterestIncomeExpenseNet" }
            .SelectMany(c => Facts(gaap, c, currency)).Select(f => f.Frame).OfType<string>().ToHashSet();
        foreach (var rent in Facts(gaap, Lease, currency).Where(f => f.Frame is not null && f.Value >= 10_000_000m && !lender.Contains(f.Frame!)))
            if (chosen.TryGetValue(rent.Frame!, out var pick) && rent.Value > 4 * pick.Fact.Value
                && rent.Value != 1_000m * pick.Fact.Value && rent.Value != 1_000_000m * pick.Fact.Value)   // the same line in the wrong units
                chosen[rent.Frame!] = (rent, Lease);
    }

    /// <summary>A quarter over $1bn and five times the company's biggest year (RPC's Q4 2015: $40.9bn) is a slip of the tag.</summary>
    private static List<FinancialPeriod> WithoutImpossibleQuarters(List<FinancialPeriod> quarters, List<FinancialPeriod> years)
    {
        if (years.Count < 2) return quarters;
        var (biggest, newest) = (years.Max(y => y.Revenue), years.Max(y => y.FiscalYear));
        return quarters.Where(q => q.FiscalYear > newest || q.Revenue <= 1_000_000_000m || q.Revenue <= 5 * biggest).ToList();
    }

    internal static string? FilingUrl(long cik, string accession) =>
        string.IsNullOrEmpty(accession) ? null : $"https://www.sec.gov/Archives/edgar/data/{cik}/{accession.Replace("-", "")}/";

    internal static bool IsHeadline(string label) => HeadlineLabel().IsMatch(label.Trim());

    // Labels that mean the whole of revenue; a sub-line ("License and other revenue", "Resident fees") never matches.
    [GeneratedRegex(@"^((total|net|operating|consolidated|total net|total operating|total consolidated) )?(revenues?|sales)(,? net)?(,? net of (royalties|excise taxes|interest expense))?$|^revenue from tenants$", RegexOptions.IgnoreCase)]
    private static partial Regex HeadlineLabel();
    [GeneratedRegex(@"^CY(\d{4})$")] private static partial Regex AnnualFrame();
    [GeneratedRegex(@"^CY(\d{4})Q([1-4])$")] private static partial Regex QuarterFrame();
    [GeneratedRegex(@"^CY(\d{4})Q([1-4])T$")] private static partial Regex YearToDateFrame();
}
