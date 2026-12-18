using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Messaging;
using CompanyPaisa.Core.Options;
using CompanyPaisa.Core.Services;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Core.Features.Reports;

public sealed record GetReportsOverviewQuery : IRequest<ReportsOverviewResponse>, ICacheableRequest
{
    public string CacheKey => "reports:overview";
    public string CacheProfile => "Reference";
}

/// <summary>
/// Computes the Money Flows &amp; Fun Facts overview from the in-memory company stats index and a curated static
/// World Bank nominal GDP table (zero runtime third-party lookups).
/// </summary>
public sealed class GetReportsOverviewHandler(
    ICompanyStatsIndex statsIndex,
    ICompanyRepository repository,
    ICurrencyConverter fx,
    IOptionsMonitor<BenchmarkOptions> benchmarks) : IRequestHandler<GetReportsOverviewQuery, ReportsOverviewResponse>
{
    private const string GdpSource = "World Bank nominal GDP (2024 estimates, USD)";

    /// <summary>Curated static World Bank nominal GDP reference figures (whole USD, ~2024).</summary>
    private static readonly (string Country, decimal GdpUsd)[] CountryGdps =
    [
        ("Germany", 4_659_000_000_000m),
        ("Japan", 4_026_000_000_000m),
        ("India", 3_889_000_000_000m),
        ("United Kingdom", 3_587_000_000_000m),
        ("France", 3_174_000_000_000m),
        ("Italy", 2_376_000_000_000m),
        ("Canada", 2_214_000_000_000m),
        ("Brazil", 2_188_000_000_000m),
        ("South Korea", 1_869_000_000_000m),
        ("Mexico", 1_848_000_000_000m),
        ("Australia", 1_796_000_000_000m),
        ("Spain", 1_731_000_000_000m),
        ("Indonesia", 1_402_000_000_000m),
        ("Turkey", 1_344_000_000_000m),
        ("Netherlands", 1_218_000_000_000m),
        ("Saudi Arabia", 1_100_000_000_000m),
        ("Switzerland", 942_000_000_000m),
        ("Poland", 862_000_000_000m),
        ("Belgium", 662_000_000_000m),
        ("Sweden", 609_000_000_000m),
        ("Argentina", 604_000_000_000m),
        ("Ireland", 560_000_000_000m),
        ("United Arab Emirates", 545_000_000_000m),
        ("Singapore", 530_000_000_000m),
        ("Austria", 535_000_000_000m),
        ("Thailand", 528_000_000_000m),
        ("Norway", 503_000_000_000m),
        ("Philippines", 470_000_000_000m),
        ("Vietnam", 468_000_000_000m),
        ("Malaysia", 439_000_000_000m),
        ("Denmark", 412_000_000_000m),
        ("Colombia", 417_000_000_000m),
        ("South Africa", 403_000_000_000m),
        ("Romania", 380_000_000_000m),
        ("Pakistan", 374_000_000_000m),
        ("Czechia", 342_000_000_000m),
        ("Chile", 328_000_000_000m),
        ("Portugal", 303_000_000_000m),
        ("Finland", 306_000_000_000m),
        ("Peru", 283_000_000_000m),
        ("New Zealand", 252_000_000_000m),
        ("Greece", 252_000_000_000m),
        ("Hungary", 228_000_000_000m),
        ("Morocco", 157_000_000_000m),
        ("Slovakia", 142_000_000_000m),
        ("Ecuador", 121_000_000_000m),
        ("Kenya", 116_000_000_000m),
        ("Luxembourg", 91_000_000_000m),
        ("Croatia", 89_000_000_000m),
        ("Uruguay", 82_000_000_000m),
        ("Lithuania", 82_000_000_000m),
        ("Slovenia", 73_000_000_000m),
        ("Costa Rica", 95_000_000_000m),
        ("Iceland", 33_000_000_000m),
        ("Estonia", 43_000_000_000m),
        ("Cyprus", 34_000_000_000m),
        ("Malta", 24_000_000_000m),
    ];

    private static readonly Dictionary<string, string> UsStateNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AL"] = "Alabama", ["AK"] = "Alaska", ["AZ"] = "Arizona", ["AR"] = "Arkansas", ["CA"] = "California",
        ["CO"] = "Colorado", ["CT"] = "Connecticut", ["DE"] = "Delaware", ["DC"] = "District of Columbia", ["FL"] = "Florida",
        ["GA"] = "Georgia", ["HI"] = "Hawaii", ["ID"] = "Idaho", ["IL"] = "Illinois", ["IN"] = "Indiana",
        ["IA"] = "Iowa", ["KS"] = "Kansas", ["KY"] = "Kentucky", ["LA"] = "Louisiana", ["ME"] = "Maine",
        ["MD"] = "Maryland", ["MA"] = "Massachusetts", ["MI"] = "Michigan", ["MN"] = "Minnesota", ["MS"] = "Mississippi",
        ["MO"] = "Missouri", ["MT"] = "Montana", ["NE"] = "Nebraska", ["NV"] = "Nevada", ["NH"] = "New Hampshire",
        ["NJ"] = "New Jersey", ["NM"] = "New Mexico", ["NY"] = "New York", ["NC"] = "North Carolina", ["ND"] = "North Dakota",
        ["OH"] = "Ohio", ["OK"] = "Oklahoma", ["OR"] = "Oregon", ["PA"] = "Pennsylvania", ["RI"] = "Rhode Island",
        ["SC"] = "South Carolina", ["SD"] = "South Dakota", ["TN"] = "Tennessee", ["TX"] = "Texas", ["UT"] = "Utah",
        ["VT"] = "Vermont", ["VA"] = "Virginia", ["WA"] = "Washington", ["WV"] = "West Virginia", ["WI"] = "Wisconsin", ["WY"] = "Wyoming"
    };

    public async Task<ReportsOverviewResponse> HandleAsync(GetReportsOverviewQuery q, CancellationToken ct)
    {
        var set = await statsIndex.GetAsync(ct);
        var valid = set.All
            .Where(s => s.Indicators.HasTotals && s.TtmRevenueUsd > 0)
            .Select(s => (
                Stats: s,
                RevUsd: s.TtmRevenueUsd,
                NetUsd: fx.ToUsd(s.Indicators.TtmNetIncome, s.Company.Currency)))
            .ToList();

        var totalRev = valid.Sum(v => v.RevUsd);
        var totalNet = valid.Sum(v => v.NetUsd);
        var totalSpent = Math.Max(0m, totalRev - totalNet);

        // 1. Sectors (top 6 + Other)
        var sectorGroups = valid
            .GroupBy(v => string.IsNullOrWhiteSpace(v.Stats.Company.Sector) ? "Other" : v.Stats.Company.Sector, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var r = g.Sum(x => x.RevUsd);
                var n = g.Sum(x => x.NetUsd);
                return new SectorFlowDto(g.First().Stats.Company.Sector, g.Count(), Math.Round(r, 0), Math.Round(n, 0), Math.Round(Math.Max(0m, r - n), 0));
            })
            .OrderByDescending(s => s.RevenueUsd)
            .ToList();

        var sectors = sectorGroups.Take(6).ToList();
        if (sectorGroups.Count > 6)
        {
            var rest = sectorGroups.Skip(6).ToList();
            sectors.Add(new SectorFlowDto(
                "Other sectors",
                rest.Sum(x => x.CompanyCount),
                rest.Sum(x => x.RevenueUsd),
                rest.Sum(x => x.NetIncomeUsd),
                rest.Sum(x => x.SpentUsd)));
        }

        // 2. Top companies by revenue
        var topCompanies = valid
            .OrderByDescending(v => v.RevUsd)
            .Take(10)
            .Select(v => new CompanyFlowDto(
                v.Stats.Company.Ticker,
                v.Stats.Company.Name,
                v.Stats.Company.Sector,
                v.Stats.Headquarters?.City,
                v.Stats.Headquarters?.State,
                Math.Round(v.RevUsd, 0),
                Math.Round(v.NetUsd, 0),
                Math.Round(Math.Max(0m, v.RevUsd - v.NetUsd), 0),
                v.Stats.Company.Employees))
            .ToList();

        // 3. Macro comparisons: US States vs Countries
        var usCompanies = valid.Where(v =>
            v.Stats.Headquarters is { State.Length: 2 } hq &&
            UsStateNames.ContainsKey(hq.State) &&
            string.Equals(v.Stats.Company.Currency, "USD", StringComparison.OrdinalIgnoreCase)).ToList();

        var stateGroups = usCompanies
            .GroupBy(v => v.Stats.Headquarters!.State.ToUpperInvariant())
            .Select(g => (State: g.Key, Name: UsStateNames[g.Key], Count: g.Count(), Rev: g.Sum(x => x.RevUsd)))
            .OrderByDescending(x => x.Rev)
            .ToList();

        var stateVsCountry = stateGroups
            .Take(8)
            .Select(s =>
            {
                var match = MatchClosestCountry(s.Rev);
                return new MacroComparisonDto("State", s.Name, $"{s.Count:N0} public companies headquartered here",
                    Math.Round(s.Rev, 0), match.Country, match.GdpUsd, PlaceSlug: s.Name.ToLowerInvariant().Replace(' ', '-'));
            })
            .ToList();

        // 4. Cities vs Countries
        var cityVsCountry = valid
            .Where(v => v.Stats.Headquarters is { City.Length: > 0, State.Length: > 0 })
            .GroupBy(v => $"{v.Stats.Headquarters!.City.Trim()}, {v.Stats.Headquarters.State.Trim()}", StringComparer.OrdinalIgnoreCase)
            .Select(g => (City: g.First().Stats.Headquarters!.City.Trim(), State: g.First().Stats.Headquarters!.State.Trim(), Count: g.Count(), Rev: g.Sum(x => x.RevUsd)))
            .Where(x => x.Rev >= 20_000_000_000m)
            .OrderByDescending(x => x.Rev)
            .Take(8)
            .Select(c =>
            {
                var match = MatchClosestCountry(c.Rev);
                return new MacroComparisonDto("City", $"{c.City}, {c.State}", $"{c.Count:N0} public {(c.Count == 1 ? "company" : "companies")}",
                    Math.Round(c.Rev, 0), match.Country, match.GdpUsd);
            })
            .ToList();

        // 5. Single Company vs Country
        var companyVsCountry = topCompanies
            .Take(8)
            .Select(c =>
            {
                var match = MatchClosestCountry(c.RevenueUsd);
                var sub = c.Employees is > 0 ? $"{c.Ticker} · {c.Employees.Value:N0} employees" : $"{c.Ticker} · {c.Sector}";
                return new MacroComparisonDto("Company", c.Name, sub, c.RevenueUsd, match.Country, match.GdpUsd, Ticker: c.Ticker);
            })
            .ToList();

        // 6. Top executives (recent year across top US/global companies)
        var topExecCompanies = valid.OrderByDescending(v => v.RevUsd).Take(120).Select(v => v.Stats.Company).ToDictionary(c => c.CompanyId, StringComparer.OrdinalIgnoreCase);
        var execRows = await repository.GetExecutiveCompensationAsync(topExecCompanies.Keys, ct);
        var maxYear = execRows.Count > 0 ? Math.Min(execRows.Max(r => r.Year), DateTime.UtcNow.Year) : DateTime.UtcNow.Year;
        var topExecutives = execRows
            .Where(r => r.Year >= maxYear - 1 && r.Total > 0 && topExecCompanies.ContainsKey(r.CompanyId))
            .GroupBy(r => r.PersonId, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(x => x.Year).First())
            .Select(r =>
            {
                var co = topExecCompanies[r.CompanyId];
                var usd = fx.ToUsd(r.Total, co.PayCurrency ?? co.Currency);
                return new ExecutiveBenchmarkDto(r.PersonId, r.ExecutiveName, r.Title, co.Ticker, co.Name, r.Year, Math.Round(usd, 0));
            })
            .OrderByDescending(e => e.TotalPayUsd)
            .Take(8)
            .ToList();

        // 7. US Median Worker Benchmark
        var usBench = benchmarks.CurrentValue.MedianPay.TryGetValue("US", out var m) && m.AnnualPay > 0
            ? new MedianWorkerBenchmarkDto(m.Description, m.AnnualPay, m.Period, m.Source, m.SourceUrl)
            : new MedianWorkerBenchmarkDto("US full-time worker", 62_000m, "2024", "US Bureau of Labor Statistics", "https://www.bls.gov/cps/cpsaat39.htm");

        // 8. Bite-sized auto-computed Fun Facts
        var funFacts = new List<FunFactDto>();
        const decimal secondsPerYear = 31_557_600m;

        var topProfitCo = valid.OrderByDescending(v => v.NetUsd).FirstOrDefault();
        if (topProfitCo.NetUsd > 0)
        {
            var perSec = Math.Round(topProfitCo.NetUsd / secondsPerYear, 0);
            funFacts.Add(new FunFactDto(
                "Profit per second",
                $"${perSec:N0} / sec",
                $"{topProfitCo.Stats.Company.Name} keeps roughly ${perSec:N0} in pure net profit every second, 24/7.",
                topProfitCo.Stats.Company.Ticker));
        }

        var topRevPerEmp = valid
            .Where(v => v.Stats.Company.Employees is >= 5_000 && v.RevUsd >= 10_000_000_000m)
            .OrderByDescending(v => v.RevUsd / v.Stats.Company.Employees!.Value)
            .FirstOrDefault();
        if (topRevPerEmp.Stats is not null)
        {
            var perEmp = topRevPerEmp.RevUsd / topRevPerEmp.Stats.Company.Employees!.Value;
            funFacts.Add(new FunFactDto(
                "Revenue per worker",
                $"${perEmp / 1_000_000m:F1}M / employee",
                $"{topRevPerEmp.Stats.Company.Name} generates ${perEmp / 1_000_000m:F1}M in annual revenue per employee across {topRevPerEmp.Stats.Company.Employees.Value:N0} workers.",
                topRevPerEmp.Stats.Company.Ticker));
        }

        var topMarginMega = valid
            .Where(v => v.RevUsd >= 50_000_000_000m && v.NetUsd > 0)
            .OrderByDescending(v => v.NetUsd / v.RevUsd)
            .FirstOrDefault();
        if (topMarginMega.Stats is not null)
        {
            var pct = (topMarginMega.NetUsd / topMarginMega.RevUsd) * 100m;
            funFacts.Add(new FunFactDto(
                "Highest mega-cap margin",
                $"{pct:F1}% kept as profit",
                $"Among $50B+ giants, {topMarginMega.Stats.Company.Name} keeps {pct:F1} cents of every revenue dollar as net profit.",
                topMarginMega.Stats.Company.Ticker));
        }

        if (stateGroups.Count >= 5)
        {
            var usTotal = stateGroups.Sum(s => s.Rev);
            var top5 = stateGroups.Take(5).ToList();
            var share = usTotal > 0 ? (top5.Sum(s => s.Rev) / usTotal) * 100m : 0m;
            funFacts.Add(new FunFactDto(
                "Geographic concentration",
                $"Top 5 states = {share:F0}%",
                $"{string.Join(", ", top5.Select(s => s.State))} account for {share:F0}% of all US public-company revenue in the database."));
        }

        return new ReportsOverviewResponse(
            valid.Count,
            Math.Round(totalRev, 0),
            Math.Round(totalNet, 0),
            Math.Round(totalSpent, 0),
            sectors,
            topCompanies,
            stateVsCountry,
            cityVsCountry,
            companyVsCountry,
            topExecutives,
            usBench,
            funFacts,
            GdpSource);
    }

    public static (string Country, decimal GdpUsd) MatchClosestCountry(decimal revenueUsd) =>
        CountryGdps.MinBy(c => Math.Abs(c.GdpUsd - revenueUsd));
}
