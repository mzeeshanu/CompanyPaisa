using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Domain;

namespace CompanyPaisa.Core.Services;

/// <summary>One company with its headquarters and headline indicators, for comparisons across the whole data set.</summary>
public sealed record CompanyStats(Company Company, CompanyLocation? Headquarters, CompanyIndicators Indicators, decimal TtmRevenueUsd);

public sealed record CompanyStatsSet(IReadOnlyList<CompanyStats> All, IReadOnlyDictionary<string, CompanyStats> ById);

/// <summary>Every company's headline figures, worked out once per data set (ranks and sector medians need all of them).</summary>
public interface ICompanyStatsIndex
{
    Task<CompanyStatsSet> GetAsync(CancellationToken ct = default);
}

/// <summary>Built on first use and rebuilt when the repository hands out a new company list (a data reload).</summary>
public sealed class CompanyStatsIndex(ICompanyRepository repository, IFinancialMetricsService metrics, ICurrencyConverter fx) : ICompanyStatsIndex
{
    private readonly PerDataSet<CompanyStatsSet> _stats = new(repository, (source, ct) => BuildAsync(repository, metrics, fx, source, ct));

    public Task<CompanyStatsSet> GetAsync(CancellationToken ct = default) => _stats.GetAsync(ct);

    private static async Task<CompanyStatsSet> BuildAsync(ICompanyRepository repository, IFinancialMetricsService metrics, ICurrencyConverter fx,
        IReadOnlyList<Company> source, CancellationToken ct)
    {
        var financials = await repository.GetFinancialsAsync(source.Select(c => c.CompanyId), ct);
        var all = new List<CompanyStats>(source.Count);
        foreach (var c in source)
        {
            var locations = await repository.GetLocationsAsync(c.CompanyId, ct);
            var indicators = metrics.Compute(financials.GetValueOrDefault(c.CompanyId) ?? [], c.FiscalYearEnd);
            all.Add(new CompanyStats(c, locations.FirstOrDefault(l => l.IsHeadquarters) ?? locations.FirstOrDefault(), indicators,
                fx.ToUsd(indicators.TtmRevenue, c.Currency)));
        }
        return new CompanyStatsSet(all, all.GroupBy(s => s.Company.CompanyId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase));
    }
}
