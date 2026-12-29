using System.Globalization;
using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Core.Messaging;
using CompanyPaisa.Core.Services;

namespace CompanyPaisa.Core.Features.PayMix;

/// <param name="Near">A country, state, city or ZIP code; the United States when nothing is asked for.</param>
/// <param name="RadiusMiles">Around a city or ZIP code. A city without it means companies based in the city itself; a ZIP code's is 25.</param>
/// <param name="Company">A ticker, instead of a place.</param>
/// <param name="Person">A person's id, instead of a place.</param>
/// <param name="Page">Of the highest paid.</param>
public sealed record GetPayMixQuery(string? Near = null, double? RadiusMiles = null, string? Company = null, string? Person = null,
    string? Sector = null, ExecutiveRole? Role = null, int? Page = null, int? PageSize = null) : IRequest<PayMixResponse>, ICacheableRequest
{
    public const int DefaultPageSize = 8;
    public const int MaxPageSize = 100;
    public const int MaxPage = 10_000;
    public const double DefaultRadius = 25;
    public const double MaxRadius = 100;
    /// <summary>A city with one company doesn't stand for the city.</summary>
    public const int MinCompanies = 5;
    public const int PlacesShown = 8;
    public const int NearbyShown = 20;
    public const int MostReceivedShown = 5;
    /// <summary>US dollars.</summary>
    public const decimal LargestAbove = 100_000_000;

    public string CacheKey => string.Create(CultureInfo.InvariantCulture,
        $"paymix|{Near?.Trim().ToUpperInvariant()}|{RadiusMiles}|{Company?.Trim().ToUpperInvariant()}|{Person?.Trim().ToUpperInvariant()}|{Sector?.Trim().ToUpperInvariant()}|{Role}|{Page ?? 1}|{PageSize ?? DefaultPageSize}");
    public string CacheProfile => "Search";
}

public sealed class GetPayMixValidator : IRequestValidator<GetPayMixQuery>
{
    public IEnumerable<ValidationError> Validate(GetPayMixQuery q)
    {
        if (new[] { q.Near, q.Company, q.Person }.Count(s => !string.IsNullOrWhiteSpace(s)) > 1) yield return new("near", "Ask for a place, a company or a person, not several.");
        if (q.Near is { Length: > 100 }) yield return new("near", "Enter a country, state, city or ZIP code.");
        if (q.RadiusMiles is not null and not (>= 1 and <= GetPayMixQuery.MaxRadius)) yield return new("radiusMiles", $"Distance must be between 1 and {GetPayMixQuery.MaxRadius} miles.");
        if (q.Page is < 1 or > GetPayMixQuery.MaxPage) yield return new("page", $"Page must be between 1 and {GetPayMixQuery.MaxPage}.");
        if (q.PageSize is < 1 or > GetPayMixQuery.MaxPageSize) yield return new("pageSize", $"Page size must be between 1 and {GetPayMixQuery.MaxPageSize}.");
    }
}

public sealed class GetPayMixHandler(PayMixIndex index, IGeoLocator geo, IDistanceCalculator distance) : IRequestHandler<GetPayMixQuery, PayMixResponse>
{
    /// <param name="Includes">Whether a company's head office is in it.</param>
    private sealed record Area(PayMixScopeDto Scope, Func<PaidCompany, bool> Includes, GeoPoint? Centre = null, string? Country = null, string? State = null);

    public async Task<PayMixResponse> HandleAsync(GetPayMixQuery q, CancellationToken ct)
    {
        var data = await index.GetAsync(ct);
        if (!string.IsNullOrWhiteSpace(q.Person)) return OfPerson(data, q.Person.Trim());
        if (!string.IsNullOrWhiteSpace(q.Company)) return OfCompany(data, q.Company.Trim());

        var area = await FindAsync(q, ct);
        bool Wanted(PaidPerson p) => p.Counts && (string.IsNullOrWhiteSpace(q.Sector) || p.At.Company.Sector.Equals(q.Sector.Trim(), StringComparison.OrdinalIgnoreCase)) &&
                                     (q.Role is not { } role || ExecutiveRoles.Holds(p.Title, role));
        var wanted = data.People.Where(Wanted).ToList();
        var here = wanted.Where(p => area.Includes(p.At)).ToList();
        var known = here.Where(p => p.Pay is not null).OrderByDescending(p => p.Pay!.Total).ThenBy(p => p.PersonId, StringComparer.Ordinal).ToList();

        var cities = area.Scope is { Kind: PayMixScopeKind.City, RadiusMiles: null };
        var places = area.Centre is not null && !cities ? [] : Places(wanted, area, cities);
        var nearby = area.Centre is not { } centre || cities ? []
            : known.GroupBy(p => p.At).Select(g => new PayMixNearbyDto(g.Key.ToDto(), Math.Round(distance.DistanceMiles(centre, g.Key.HeadOffice.Point), 1), Add(g)))
                .OrderBy(n => n.DistanceMiles).ThenBy(n => n.Company.Name, StringComparer.OrdinalIgnoreCase).Take(GetPayMixQuery.NearbyShown).ToList();
        return Answer(data, area.Scope, known, here.Count - known.Count, q.Page ?? 1, q.PageSize ?? GetPayMixQuery.DefaultPageSize,
            cities ? PayMixScopeKind.City : PayMixScopeKind.Region, places, nearby);
    }

    private async Task<Area> FindAsync(GetPayMixQuery q, CancellationToken ct)
    {
        var text = string.IsNullOrWhiteSpace(q.Near) ? "US" : q.Near.Trim();
        if (Regions.Find(text) is { } region)
            return new(new(PayMixScopeKind.Region, region.Slug, region.Name, $"in {region.InSentence}", null, Country: region.Country, StateCode: UsState(region.Code)),
                c => c.Country == region.Country && (region.State is null || c.StateKey == region.Code), Country: region.Country, State: region.State is null ? null : region.Code);

        var hit = await geo.LookupAsync(text, ct) ?? throw new NotFoundException($"We couldn't find '{text}'. Try a state, a city ('Dallas' or 'Portland, OR') or a ZIP code.");
        var city = $"{hit.City}, {hit.State}";
        var state = UsState("US-" + hit.State);
        var country = state is null ? null : "US";
        if (hit.PostalCode is null && q.RadiusMiles is null)
            return new(new(PayMixScopeKind.City, city, city, $"in {hit.City}", null, Country: country, StateCode: state), c => IsIn(c, hit), hit.Point);
        var miles = q.RadiusMiles ?? GetPayMixQuery.DefaultRadius;
        var (kind, name) = hit.PostalCode is { } code ? (PayMixScopeKind.PostalCode, code) : (PayMixScopeKind.City, city);
        return new(new(kind, hit.PostalCode is null ? city : text, name, string.Create(CultureInfo.InvariantCulture, $"within {miles:0.#} miles of {(hit.PostalCode is null ? hit.City : name)}"), miles, Country: country, StateCode: state),
            c => distance.DistanceMiles(hit.Point, c.HeadOffice.Point) <= miles, hit.Point);
    }

    /// <summary>"US-UT" → "UT"; null for anything that isn't a US state.</summary>
    private static string? UsState(string code) => code.StartsWith("US-", StringComparison.Ordinal) && Regions.FromCode(code) is not null ? code[3..] : null;

    private static bool IsIn(PaidCompany c, GeoLookupResult hit) =>
        c.HeadOffice.City.Equals(hit.City, StringComparison.OrdinalIgnoreCase) && c.HeadOffice.State.Equals(hit.State, StringComparison.OrdinalIgnoreCase);

    /// <summary>The places with the most people, and the one asked for, most equity first.</summary>
    private static List<PayMixPlaceDto> Places(List<PaidPerson> wanted, Area area, bool cities)
    {
        var country = area.Country ?? "US";
        var all = wanted.Where(p => p.Pay is not null && (cities || p.At.Country == country && p.At.StateKey != country))
            .GroupBy(p => cities ? p.At.CityKey : p.At.StateKey, StringComparer.OrdinalIgnoreCase)
            .Select(g => (g.Key, People: g.ToList(), Companies: g.Select(p => p.At).Distinct().Count(), IsThis: cities ? area.Includes(g.First().At) : g.Key == area.State))
            .Where(p => p.IsThis || p.Companies >= GetPayMixQuery.MinCompanies)
            .OrderByDescending(p => p.People.Count).ThenBy(p => p.Key, StringComparer.Ordinal).ToList();
        var shown = all.Take(GetPayMixQuery.PlacesShown).ToList();
        if (shown.Count > 0 && !shown.Any(p => p.IsThis) && all.FirstOrDefault(p => p.IsThis) is { Key: not null } asked) shown[^1] = asked;
        return [.. shown.Select(p =>
            {
                var region = cities ? null : Regions.FromCode(p.Key);
                return new PayMixPlaceDto(region?.Slug ?? p.Key, region?.Name ?? p.Key, p.People.Count, p.Companies, Typical(p.People).Pay!, p.IsThis);
            }).OrderByDescending(p => EquityShare(p.Typical)).ThenBy(p => p.Name, StringComparer.Ordinal)];
    }

    private static PayMixResponse OfPerson(PayMixData data, string id)
    {
        var rows = data.People.Where(p => p.PersonId.Equals(id, StringComparison.OrdinalIgnoreCase)).ToList();
        var person = rows.Find(p => p.Counts) ?? throw new NotFoundException($"No recent pay for an executive with id '{id}'.");
        var colleagues = AtCompany(data, person.At);
        return Answer(data, new(PayMixScopeKind.Person, null, person.Name, $"for {person.Name}", null, person.At.ToDto(), person.Pay is null ? null : person.ToDto(), State(data, person.At), person.At.Country, UsState(person.At.StateKey)),
            person.Pay is null ? [] : [person], person.Pay is null ? 1 : 0, 1, GetPayMixQuery.MaxPageSize, PayMixScopeKind.Region, [], []) with { HighestPaid = [.. colleagues.Select(p => p.ToDto())] };
    }

    private static PayMixResponse OfCompany(PayMixData data, string ticker)
    {
        var company = data.Companies.GetValueOrDefault(ticker) ?? data.Companies.Values.FirstOrDefault(c => c.Company.Ticker.Equals(ticker, StringComparison.OrdinalIgnoreCase))
            ?? throw new NotFoundException($"No company with ticker '{ticker}'.");
        var known = AtCompany(data, company);
        return Answer(data, new(PayMixScopeKind.Company, null, company.Company.Name, $"at {company.Company.Name}", null, company.ToDto(), null, State(data, company), company.Country, UsState(company.StateKey)),
            known, data.People.Count(p => p.At == company && p.Pay is null), 1, GetPayMixQuery.MaxPageSize, PayMixScopeKind.Region, [], []);
    }

    /// <summary>Everyone the company reports in their latest year, also those counted at its parent.</summary>
    private static List<PaidPerson> AtCompany(PayMixData data, PaidCompany company) =>
        [.. data.People.Where(p => p.At == company && p.Pay is not null).OrderByDescending(p => p.Pay!.Total).ThenBy(p => p.PersonId, StringComparer.Ordinal)];

    private static PayMixStateDto? State(PayMixData data, PaidCompany company)
    {
        if (Regions.FromCode(company.StateKey) is not { } region) return null;
        var there = data.People.Where(p => p.Counts && p.Pay is not null && p.At.StateKey == company.StateKey).ToList();
        var enough = there.Select(p => p.At).Distinct().Count() >= GetPayMixQuery.MinCompanies;
        return new(region.Slug, region.Name, enough ? Typical(there).Pay : null);
    }

    private static PayMixResponse Answer(PayMixData data, PayMixScopeDto scope, List<PaidPerson> known, int leftOut, int page, int pageSize,
        PayMixScopeKind placesAre, IReadOnlyList<PayMixPlaceDto> places, IReadOnlyList<PayMixNearbyDto> nearby)
    {
        var (typical, count) = Typical(known);
        var rest = known.Where(p => p.Pay!.Total <= GetPayMixQuery.LargestAbove).ToList();
        return new(scope, known.Count, known.Select(p => p.At).Distinct().Count(), leftOut, typical, count, Add(known),
            known.Count - rest.Count, GetPayMixQuery.LargestAbove, rest.Count == known.Count || rest.Count == 0 ? null : Add(rest), data.FromYear,
            [.. known.Skip((page - 1) * pageSize).Take(pageSize).Select(p => p.ToDto())], page, pageSize, placesAre, places, nearby, Received(known));
    }

    /// <summary>Medians: a founder's options from ten years ago would decide any average.</summary>
    private static PayMixReceivedDto? Received(List<PaidPerson> known)
    {
        var both = known.Where(p => p.Received is not null).ToList();
        if (both.Count == 0) return null;
        return new(both.Count, Middle(both.Select(p => p.Pay!.Equity)), Middle(both.Select(p => p.Received!.Total)), both.Count(p => p.Received!.Total > p.Pay!.Equity),
            [.. both.Where(p => p.Received!.Total > 0).OrderByDescending(p => p.Received!.Total).ThenBy(p => p.PersonId, StringComparer.Ordinal).Take(GetPayMixQuery.MostReceivedShown).Select(p => p.ToDto())]);

        static decimal Middle(IEnumerable<decimal> values)
        {
            var sorted = values.Order().ToList();
            return Math.Round((sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2);
        }
    }

    /// <summary>The average of the middle fifth by total pay: one person's odd mix, or a giant award, doesn't decide it.</summary>
    internal static (PayMixDto? Pay, int People) Typical(IReadOnlyCollection<PaidPerson> people)
    {
        if (people.Count == 0) return (null, 0);
        var from = people.Count * 2 / 5;
        var to = Math.Max(from + 1, (people.Count * 3 + 4) / 5);
        var middle = people.OrderBy(p => p.Pay!.Total).ThenBy(p => p.PersonId, StringComparer.Ordinal).Skip(from).Take(to - from).ToList();
        var sum = Add(middle);
        decimal Mean(decimal x) => Math.Round(x / middle.Count);
        return (new(Mean(sum.Salary), Mean(sum.CashIncentives), Mean(sum.Shares), Mean(sum.Options), Mean(sum.Other)), middle.Count);
    }

    private static PayMixDto Add(IEnumerable<PaidPerson> people) => people.Aggregate(new PayMixDto(0, 0, 0, 0, 0), (a, p) =>
        new(a.Salary + p.Pay!.Salary, a.CashIncentives + p.Pay.CashIncentives, a.Shares + p.Pay.Shares, a.Options + p.Pay.Options, a.Other + p.Pay.Other));

    private static decimal EquityShare(PayMixDto pay) => pay.Total == 0 ? 0 : Math.Round(pay.Equity / pay.Total, 4);
}
