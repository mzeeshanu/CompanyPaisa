using CompanyPaisa.Core.Domain;
using CompanyPaisa.Extraction;

namespace CompanyPaisa.Audit;

/// <summary>A company's readings, sorted into the fiscal years the site labels them with, and the years the archive covers.</summary>
public sealed class YearEvidence
{
    private readonly Dictionary<(Measure, int), List<Evidence>> _byYear;

    /// <summary>The first and last fiscal year some archived filing reports as its own (not as a comparative); null without one.</summary>
    public (int First, int Last)? Covered { get; }

    private YearEvidence(Dictionary<(Measure, int), List<Evidence>> byYear, (int, int)? covered)
    {
        _byYear = byYear;
        Covered = covered;
    }

    public IReadOnlyList<Evidence> For(Measure measure, int fiscalYear) =>
        _byYear.TryGetValue((measure, fiscalYear), out var list) ? list : [];

    public IEnumerable<(Measure Measure, int FiscalYear)> Years => _byYear.Keys;

    public bool IsCovered(int fiscalYear) => Covered is { } c && fiscalYear >= c.First && fiscalYear <= c.Last;

    /// <summary>
    /// Full-year readings only (330–395 days, or no start given), in the company's own currency. A reading belongs to the
    /// fiscal year <see cref="FinancialPeriod.FiscalYearOf"/> gives its end, as the site labels years. A filing's own year is
    /// its latest period (within a week: the SEC data sets round ends to the month end).
    /// </summary>
    public static YearEvidence Build(IEnumerable<Reading> readings, string currency)
    {
        var usable = readings.Where(r => string.Equals(r.Unit, currency, StringComparison.OrdinalIgnoreCase)
                                         && (r.Start is not { } s || (r.End.DayNumber - s.DayNumber) is >= 330 and <= 395)).ToList();
        var latest = usable.GroupBy(r => (r.Reader, r.Cik, r.Accession)).ToDictionary(g => g.Key, g => g.Max(r => r.End));
        var byYear = new Dictionary<(Measure, int), List<Evidence>>();
        var own = new HashSet<int>();
        foreach (var r in usable)
        {
            var year = FinancialPeriod.FiscalYearOf(r.End);
            var isOwn = latest[(r.Reader, r.Cik, r.Accession)].DayNumber - r.End.DayNumber <= 7;
            if (isOwn) own.Add(year);
            if (!byYear.TryGetValue((r.Measure, year), out var list)) byYear[(r.Measure, year)] = list = [];
            list.Add(new Evidence(r.Reader, r.Cik, r.Accession, r.Form, r.Filed, r.End, r.Value, r.Unit, r.Concept, r.Label, r.Headline, isOwn));
        }
        return new YearEvidence(byYear, own.Count == 0 ? null : (own.Min(), own.Max()));
    }
}
