using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Core.Messaging;

namespace CompanyPaisa.Core.Features.Salaries;

public sealed record GetSalariesNearQuery(
    double? Latitude,
    double? Longitude,
    double? RadiusMiles,
    string? Region,
    string? Query,
    string? Source,
    string? Sector,
    string? Sort,
    int? Page,
    int? PageSize) : IRequest<SalariesNearResponse>, ICacheableRequest
{
    public string CacheProfile => "Search";
    public string CacheKey =>
        $"salaries-near:{Latitude:F3}:{Longitude:F3}:{RadiusMiles:F1}:{Region?.ToUpperInvariant()}:{Query?.Trim().ToLowerInvariant()}:{Source?.ToLowerInvariant()}:{Sector?.ToLowerInvariant()}:{Sort?.ToLowerInvariant()}:{Page ?? 1}:{PageSize ?? 60}";
}

/// <summary>
/// Cross-company job salary search ("software engineer near 84043").
/// Matches H-1B wage filings and pay-transparency job ads by work-place coordinates or state/country,
/// filters by title/occupation/company tokens, and computes area-wide median/range bands.
/// </summary>
public sealed class GetSalariesNearHandler(ICompanyRepository repository)
    : IRequestHandler<GetSalariesNearQuery, SalariesNearResponse>
{
    public async Task<SalariesNearResponse> HandleAsync(GetSalariesNearQuery q, CancellationToken ct)
    {
        var companies = (await repository.GetCompaniesAsync(ct))
            .ToDictionary(c => c.CompanyId, StringComparer.OrdinalIgnoreCase);
        var allRows = await repository.GetAllJobSalariesAsync(ct);

        var region = string.IsNullOrWhiteSpace(q.Region) ? null : q.Region.Trim().ToUpperInvariant();
        string? stateFilter = null;
        var countryWideUs = false;
        if (region is not null)
        {
            if (region.StartsWith("US-", StringComparison.Ordinal) && region.Length == 5)
                stateFilter = region[3..];
            else if (region == "US")
                countryWideUs = true;
            else
                // Job salary filings (H-1B + US job ads) are US-only for v1; return empty cleanly for non-US regions.
                return Empty(q.Page ?? 1, ClampPageSize(q.PageSize));
        }

        var useRadius = region is null && q.Latitude.HasValue && q.Longitude.HasValue;
        var radius = Math.Clamp(q.RadiusMiles ?? 25, 1, 150);
        var sourceFilter = string.IsNullOrWhiteSpace(q.Source) || q.Source.Equals("all", StringComparison.OrdinalIgnoreCase)
            ? null
            : q.Source.Trim().ToLowerInvariant();
        var sectorFilter = string.IsNullOrWhiteSpace(q.Sector) ? null : q.Sector.Trim();
        var tokens = string.IsNullOrWhiteSpace(q.Query)
            ? []
            : q.Query.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var areaMatches = new List<(JobSalary Row, Company Company, double? Distance)>();
        var titleCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in allRows)
        {
            if (!companies.TryGetValue(row.CompanyId, out var company)) continue;
            if (sectorFilter is not null && !string.Equals(company.Sector, sectorFilter, StringComparison.OrdinalIgnoreCase))
                continue;
            if (sourceFilter is not null && !string.Equals(row.Source, sourceFilter, StringComparison.OrdinalIgnoreCase))
                continue;

            double? dist = null;
            if (stateFilter is not null)
            {
                if (!string.Equals(row.State, stateFilter, StringComparison.OrdinalIgnoreCase)) continue;
            }
            else if (countryWideUs)
            {
                // Prefer company-wide rows for whole-US view so each company+title isn't duplicated 20× across cities.
                if (row.City is not null) continue;
            }
            else if (useRadius)
            {
                if (row.City is null || row.Point is not { } pt) continue;
                var d = DistanceMiles(q.Latitude!.Value, q.Longitude!.Value, pt.Latitude, pt.Longitude);
                if (d > radius) continue;
                dist = Math.Round(d, 1);
            }
            else
            {
                if (row.City is not null) continue;
            }

            // Track popular titles in this area before applying the text search filter (for clickable suggestion chips).
            if (titleCounts.TryGetValue(row.Title, out var prev)) titleCounts[row.Title] = prev + row.Filings;
            else titleCounts[row.Title] = row.Filings;

            if (tokens.Length > 0 && !MatchesTokens(row, company, tokens))
                continue;

            areaMatches.Add((row, company, dist));
        }

        var topTitles = titleCounts
            .OrderByDescending(kv => kv.Value)
            .Take(8)
            .Select(kv => kv.Key)
            .ToList();

        var sortMode = (q.Sort ?? (tokens.Length > 0 ? "median" : "filings")).Trim().ToLowerInvariant();
        var ordered = sortMode switch
        {
            "median" or "pay" => areaMatches
                .OrderByDescending(x => x.Row.Median)
                .ThenByDescending(x => x.Row.Filings),
            "distance" => areaMatches
                .OrderBy(x => x.Distance ?? double.MaxValue)
                .ThenByDescending(x => x.Row.Median),
            _ => areaMatches
                .OrderByDescending(x => x.Row.Filings)
                .ThenByDescending(x => x.Row.Median),
        };

        var totalMatches = areaMatches.Count;
        var totalCompanies = areaMatches.Select(x => x.Company.CompanyId).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var totalFilings = areaMatches.Sum(x => x.Row.Filings);

        decimal? overallMedian = null, overallLow = null, overallHigh = null;
        if (totalMatches > 0)
        {
            var medians = areaMatches.Select(x => x.Row.Median).OrderBy(v => v).ToArray();
            overallLow = Percentile(medians, 0.25);
            overallMedian = Percentile(medians, 0.50);
            overallHigh = Percentile(medians, 0.75);
        }

        var page = Math.Max(1, q.Page ?? 1);
        var pageSize = ClampPageSize(q.PageSize);
        var skip = (page - 1) * pageSize;

        var items = ordered
            .Skip(skip)
            .Take(pageSize)
            .Select(x => new SalaryNearItemDto(
                Ticker: x.Company.Ticker,
                CompanyName: x.Company.Name,
                Sector: x.Company.Sector,
                Title: x.Row.Title,
                Occupation: x.Row.Occupation,
                Source: x.Row.Source,
                Url: x.Row.Url,
                City: x.Row.City,
                State: x.Row.State,
                DistanceMiles: x.Distance,
                Filings: x.Row.Filings,
                Low: x.Row.Low,
                Median: x.Row.Median,
                High: x.Row.High,
                Min: x.Row.Min,
                Max: x.Row.Max,
                Currency: "USD"))
            .ToList();

        return new SalariesNearResponse(
            TotalMatches: totalMatches,
            TotalCompanies: totalCompanies,
            TotalFilings: totalFilings,
            OverallMedianUsd: overallMedian,
            OverallLowUsd: overallLow,
            OverallHighUsd: overallHigh,
            Page: page,
            PageSize: pageSize,
            HasMore: skip + items.Count < totalMatches,
            TopTitles: topTitles,
            Items: items);
    }

    private static bool MatchesTokens(JobSalary row, Company company, string[] tokens)
    {
        foreach (var tok in tokens)
        {
            var hit = row.Title.Contains(tok, StringComparison.OrdinalIgnoreCase)
                      || (row.Occupation is not null && row.Occupation.Contains(tok, StringComparison.OrdinalIgnoreCase))
                      || company.Name.Contains(tok, StringComparison.OrdinalIgnoreCase)
                      || company.Ticker.Contains(tok, StringComparison.OrdinalIgnoreCase);
            if (!hit) return false;
        }
        return true;
    }

    private static decimal Percentile(decimal[] sorted, double p)
    {
        if (sorted.Length == 1) return sorted[0];
        var idx = p * (sorted.Length - 1);
        var lo = (int)Math.Floor(idx);
        var hi = (int)Math.Ceiling(idx);
        if (lo == hi) return sorted[lo];
        var frac = (decimal)(idx - lo);
        return Math.Round(sorted[lo] + (sorted[hi] - sorted[lo]) * frac, 0);
    }

    private static int ClampPageSize(int? requested) => Math.Clamp(requested ?? 60, 10, 200);

    private static SalariesNearResponse Empty(int page, int pageSize) =>
        new(0, 0, 0, null, null, null, page, pageSize, false, [], []);

    private static double DistanceMiles(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 3958.7613;
        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        var dLon = (lon2 - lon1) * Math.PI / 180.0;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                + Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0)
                * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
