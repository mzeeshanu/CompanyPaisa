namespace CompanyPaisa.Extraction;

/// <summary>
/// Reader A: the company-facts file, kept to the facts the filing itself reported (its own accession), for full-year
/// periods. Every revenue and net income concept it finds becomes a reading. The headline revenue per year is the
/// largest in the first tier that has one: the general totals, then the specific kinds of revenue (sales, contract
/// revenue, rent: a REIT tags a sliver of "contract revenue" beside its lease income), then a bank's gross interest
/// income as a last resort. The headline net income is the first concept in its order. This reader knows XBRL
/// concepts, not statements: what it sees is what was tagged.
/// </summary>
public sealed class CompanyFactsReader : IFactReader
{
    /// <summary>Revenue concepts by tier (see the class summary); within a tier the largest value is the headline.</summary>
    internal static readonly string[][] RevenueTiers =
    [
        ["us-gaap:Revenues", "us-gaap:RevenuesNetOfInterestExpense", "ifrs-full:Revenue"],
        [
            "us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax",
            "us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax",
            "us-gaap:SalesRevenueNet",
            "us-gaap:SalesRevenueGoodsNet",
            "us-gaap:SalesRevenueServicesNet",
            "us-gaap:RealEstateRevenueNet",
            "us-gaap:OperatingLeasesIncomeStatementLeaseRevenue",
            "us-gaap:OperatingLeaseLeaseIncome",
            "ifrs-full:RevenueFromContractsWithCustomers",
        ],
        ["us-gaap:InterestAndDividendIncomeOperating"],
    ];

    internal static readonly string[] NetIncomeConcepts =
    [
        "us-gaap:NetIncomeLoss",
        "us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic",
        "us-gaap:ProfitLoss",
        "ifrs-full:ProfitLossAttributableToOwnersOfParent",
        "ifrs-full:ProfitLoss",
    ];

    public string Name => "A";

    public IReadOnlyList<Reading> Read(FilingInput filing)
    {
        if (filing.CompanyFacts is null) return [];
        var reported = filing.CompanyFacts.ReportedIn(filing.Accession).Where(f => IsFullYear(f, filing.Form)).ToList();
        return [.. ReadMeasure(filing, reported, Measure.Revenue, RevenueTiers),
                .. ReadMeasure(filing, reported, Measure.NetIncome, NetIncomeConcepts.Select(c => new[] { c }).ToArray())];
    }

    /// <summary>Each tier's concepts rank equal; the headline is the largest value in the first tier with any.</summary>
    private IEnumerable<Reading> ReadMeasure(FilingInput filing, List<CompanyFact> reported, Measure measure, string[][] tiers)
    {
        var tierOf = tiers.SelectMany((concepts, tier) => concepts.Select(c => (c, tier))).ToDictionary(x => x.c, x => x.tier, StringComparer.Ordinal);
        var order = tiers.SelectMany(c => c).Select((c, i) => (c, i)).ToDictionary(x => x.c, x => x.i, StringComparer.Ordinal);
        var candidates = reported.Where(f => tierOf.ContainsKey(f.Concept))
            // A concept reported twice for one period in one filing (rare: a rounding re-tag) counts once, the larger.
            .GroupBy(f => (f.Concept, f.End, f.Unit)).Select(g => g.MaxBy(f => Math.Abs(f.Value))!);
        foreach (var year in candidates.GroupBy(f => f.End))
        {
            var firstTier = year.Min(f => tierOf[f.Concept]);
            var headline = year.Where(f => tierOf[f.Concept] == firstTier).MaxBy(f => f.Value)!;
            foreach (var f in year.OrderBy(f => order[f.Concept]))
                yield return new Reading(Name, filing.Cik, filing.Accession, filing.Form, filing.Filed, measure, f.Start, f.End,
                    f.Value, f.Unit, f.Concept, Label: null, Headline: ReferenceEquals(f, headline));
        }
    }

    /// <summary>A year: 50 to 54 weeks. A transition report (10-KT) covers whatever its odd period is, over a month.</summary>
    internal static bool IsFullYear(CompanyFact f, string form)
    {
        if (f.Start is not { } start) return false;
        var days = f.End.DayNumber - start.DayNumber + 1;
        return days is >= 350 and <= 380 || (form.Contains("KT", StringComparison.OrdinalIgnoreCase) && days >= 28);
    }
}
