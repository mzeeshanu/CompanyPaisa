using System.Collections.Concurrent;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Data;
using CompanyPaisa.Importer.Sec;

namespace CompanyPaisa.Importer.Compensation;

/// <summary>
/// Reads when people joined, for everyone on record at more than one company (nobody else can appear as having moved), from
/// the proxy statements their pay came from. Those are already in the cache, so this normally downloads nothing.
/// </summary>
public static class JoiningDates
{
    /// <summary>The first proxy naming someone usually explains how they came; the next one often repeats it with a biography.</summary>
    private const int ProxiesPerPerson = 2;

    public static async Task<List<JoiningDate>> ReadAsync(CompanyData data, IEdgarService edgar, CancellationToken ct)
    {
        var names = data.Companies.ToDictionary(c => c.CompanyId, c => c.Name, StringComparer.OrdinalIgnoreCase);
        var hired = data.Appointments.Where(a => a.PersonId is not null).ToLookup(a => a.PersonId!, a => a.CompanyId, StringComparer.OrdinalIgnoreCase);
        var jobs = data.Pay.GroupBy(e => e.PersonId, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Select(e => e.CompanyId).Concat(hired[g.Key]).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)
            .SelectMany(g => g.GroupBy(e => e.CompanyId, StringComparer.OrdinalIgnoreCase))
            .Select(g => (First: g.MinBy(e => e.Year)!, Filings: g.OrderBy(e => e.Year).Select(e => e.SourceFiling).OfType<string>()
                .Where(u => u.Contains("sec.gov/", StringComparison.OrdinalIgnoreCase)).Distinct().Take(ProxiesPerPerson).ToList()))
            .SelectMany(j => j.Filings.Select(f => (j.First, Filing: f)))
            .GroupBy(j => j.Filing).ToList();

        var found = new ConcurrentBag<JoiningDate>();
        // Half the processors: this runs beside other work on the same PC.
        await Parallel.ForEachAsync(jobs, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2), CancellationToken = ct }, async (filing, token) =>
        {
            if (await edgar.GetDocumentAsync(filing.Key, token) is not { } html) return;
            var text = JoiningDateParser.OneLine(html);
            foreach (var (first, _) in filing)
                if (JoiningDateParser.Find(text, first.ExecutiveName, names[first.CompanyId], first.Year) is { } j)
                    found.Add(new JoiningDate { CompanyId = first.CompanyId, PersonId = first.PersonId, Year = j.Year, On = j.On, Evidence = j.Evidence, SourceFiling = filing.Key });
        });
        // The earliest date wins; on the same year, the one that gives a day.
        return [.. found.GroupBy(j => (j.CompanyId, j.PersonId)).Select(g => g.OrderBy(j => j.Year).ThenBy(j => j.On is null).ThenBy(j => j.On).ThenBy(j => j.SourceFiling, StringComparer.Ordinal).First())
            .OrderBy(j => j.CompanyId, StringComparer.Ordinal).ThenBy(j => j.PersonId, StringComparer.Ordinal)];
    }
}
