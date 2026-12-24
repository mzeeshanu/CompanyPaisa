using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Core.Messaging;
using CompanyPaisa.Core.Services;

namespace CompanyPaisa.Core.Features.ExecutiveMoves;

/// <param name="MaxYears">1, 2 or 3; the longest stay that counts as short.</param>
/// <param name="Role">Only people who held this role in a short stay or hold it now.</param>
/// <param name="Sector">Only people with a short stay, or now, at a company in this sector.</param>
public sealed record GetShortStaysQuery(int? MaxYears = null, ExecutiveRole? Role = null, string? Sector = null, int? Page = null, int? PageSize = null)
    : IRequest<ShortStaysResponse>, ICacheableRequest
{
    public const int DefaultMaxYears = 2;
    public int Years => MaxYears ?? DefaultMaxYears;
    public string CacheKey => $"moves:stays:{Years}:{Role}:{Sector?.Trim().ToLowerInvariant()}:{Page ?? 1}:{PageSize ?? MovesPaging.DefaultPageSize}";
    public string CacheProfile => "Reference";
}

/// <param name="Months">6 or 12; how close together the appointments must be.</param>
public sealed record GetNewTeamsQuery(int? Months = null, string? Sector = null, int? Page = null, int? PageSize = null)
    : IRequest<NewTeamsResponse>, ICacheableRequest
{
    public const int DefaultMonths = 12;
    /// <summary>Fewer leaders than this from outside isn't a new team.</summary>
    public const int MinLeaders = 3;
    public int Within => Months ?? DefaultMonths;
    public string CacheKey => $"moves:teams:{Within}:{Sector?.Trim().ToLowerInvariant()}:{Page ?? 1}:{PageSize ?? MovesPaging.DefaultPageSize}";
    public string CacheProfile => "Reference";
}

public static class MovesPaging
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 200;
    public const int MaxPage = 10_000;

    internal static IEnumerable<ValidationError> Validate(int? page, int? pageSize)
    {
        if (page is < 1 or > MaxPage) yield return new("page", $"Page must be between 1 and {MaxPage}.");
        if (pageSize is < 1 or > MaxPageSize) yield return new("pageSize", $"Page size must be between 1 and {MaxPageSize}.");
    }
}

public sealed class GetShortStaysValidator : IRequestValidator<GetShortStaysQuery>
{
    public IEnumerable<ValidationError> Validate(GetShortStaysQuery q) => q.Years is < 1 or > 3
        ? MovesPaging.Validate(q.Page, q.PageSize).Prepend(new("maxYears", "Length of stay must be 1, 2 or 3 years."))
        : MovesPaging.Validate(q.Page, q.PageSize);
}

public sealed class GetNewTeamsValidator : IRequestValidator<GetNewTeamsQuery>
{
    public IEnumerable<ValidationError> Validate(GetNewTeamsQuery q) => q.Within is not (6 or 12)
        ? MovesPaging.Validate(q.Page, q.PageSize).Prepend(new("months", "The period must be 6 or 12 months."))
        : MovesPaging.Validate(q.Page, q.PageSize);
}

public sealed class GetShortStaysHandler(MovesIndex index) : IRequestHandler<GetShortStaysQuery, ShortStaysResponse>
{
    public async Task<ShortStaysResponse> HandleAsync(GetShortStaysQuery q, CancellationToken ct)
    {
        var data = await index.GetAsync(ct);
        var found = data.Careers.Where(c => c.Stays.Count > 1)
            .Select(c => (Career: c, Short: c.Stays.Where(s => s.IsShort(q.Years)).ToList()))
            .Where(x => x.Short.Count > 0)
            .Where(x => x.Short.Append(x.Career.Stays[^1]) is var relevant &&
                        (q.Role is not { } role || relevant.Any(s => ExecutiveRoles.Holds(s.Title, role))) &&
                        (string.IsNullOrWhiteSpace(q.Sector) || relevant.Any(s => data.Companies[s.CompanyId].Sector.Equals(q.Sector.Trim(), StringComparison.OrdinalIgnoreCase))))
            .OrderByDescending(x => LastMove(x.Career.Stays)).ThenBy(x => x.Career.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var (page, size) = (q.Page ?? 1, q.PageSize ?? MovesPaging.DefaultPageSize);
        var people = found.Skip((page - 1) * size).Take(size).Select(x => new ShortStayPersonDto(
            x.Career.HasPage ? x.Career.PersonId : null, x.Career.Name, x.Career.Stays[^1].Title,
            [.. x.Career.Stays.Select(s => ToDto(s, data, q.Years))],
            ToDto(x.Short.MinBy(s => s.Months ?? s.Years * 12)!, data, q.Years))).ToList();
        return new(people, found.Count, page, size, q.Years, found.Count == 0 ? 0 : found.Min(x => x.Career.Stays[0].FromYear));
    }

    /// <summary>When they last changed job; a year without a date sorts as its middle.</summary>
    private static DateOnly LastMove(IReadOnlyList<Stay> stays) => stays[^1].StartsOn ?? new DateOnly(stays[^1].FromYear, 7, 1);

    private static StayDto ToDto(Stay s, MovesData data, int maxYears) => new(
        MovesData.Ref(data.Companies[s.CompanyId]), s.Title, s.FromYear, s.StartKnown, s.StartsOn, s.EndsOn, s.ToYear ?? (s.LeftOnRecord || s.LastYear < data.LatestYear - 1 ? s.LastYear : null),
        s.Months, s.Years, s.IsShort(maxYears), s.SourceFiling);
}

public sealed class GetNewTeamsHandler(MovesIndex index) : IRequestHandler<GetNewTeamsQuery, NewTeamsResponse>
{
    public async Task<NewTeamsResponse> HandleAsync(GetNewTeamsQuery q, CancellationToken ct)
    {
        var data = await index.GetAsync(ct);
        var careers = data.Careers.ToDictionary(c => c.PersonId, StringComparer.OrdinalIgnoreCase);
        var found = data.Appointments.GroupBy(a => a.CompanyId, StringComparer.OrdinalIgnoreCase)
            .Where(g => string.IsNullOrWhiteSpace(q.Sector) || data.Companies[g.Key].Sector.Equals(q.Sector.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(g => (All: g, Hires: CareerMoves.BusiestPeriod(g.Where(a => !FromRelated(a, careers, data)), q.Within)))
            .Where(x => x.Hires.Count >= GetNewTeamsQuery.MinLeaders)
            .Select(x =>
            {
                var (first, last) = (x.Hires[0].AnnouncedOn, x.Hires[^1].AnnouncedOn);
                var promoted = x.All.Where(a => a.Origin == HireOrigin.Promoted && a.AnnouncedOn >= first && a.AnnouncedOn <= last);
                return new NewTeamDto(MovesData.Ref(data.Companies[x.All.Key]), x.Hires.Count, Math.Max(1, (int)Math.Ceiling((last.DayNumber - first.DayNumber) / 30.44)),
                    [.. x.Hires.Concat(promoted).OrderBy(a => a.AnnouncedOn).ThenBy(a => a.Name, StringComparer.Ordinal).Select(a => ToDto(a, careers, data))]);
            })
            .OrderByDescending(t => t.Hired).ThenBy(t => t.Months).ThenBy(t => t.Company.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var (page, size) = (q.Page ?? 1, q.PageSize ?? MovesPaging.DefaultPageSize);
        return new([.. found.Skip((page - 1) * size).Take(size)], found.Count, page, size, q.Within,
            data.Appointments.Count == 0 ? null : data.Appointments.Min(a => a.AnnouncedOn));
    }

    /// <summary>Someone who came over from a spin-off's parent, a sister company or the other side of a merger wasn't hired from outside.</summary>
    private static bool FromRelated(NewExecutive a, Dictionary<string, Career> careers, MovesData data) =>
        a.PreviousEmployer is { } named && data.Related.Contains(a.CompanyId, named) ||
        a.PersonId is { } id && careers.TryGetValue(id, out var c) && c.Stays.Any(s => data.Related.Contains(s.CompanyId, a.CompanyId));

    private static NewLeaderDto ToDto(NewExecutive a, Dictionary<string, Career> careers, MovesData data)
    {
        var career = a.PersonId is { } id ? careers.GetValueOrDefault(id) : null;
        var promoted = a.Origin == HireOrigin.Promoted;
        // The company they were at just before, when it's one of ours and the announcement names it (or names nobody).
        var before = promoted ? null : career?.Stays.LastOrDefault(s => s.Moved && s.LastYear <= a.AnnouncedOn.Year && !s.CompanyId.Equals(a.CompanyId, StringComparison.OrdinalIgnoreCase));
        var listed = before is null ? null : data.Companies[before.CompanyId];
        if (listed is not null && a.PreviousEmployer is { } named && !SameName(named, listed.Name)) listed = null;
        return new(career?.HasPage == true ? a.PersonId : null, a.Name, a.Title, a.AnnouncedOn, promoted, promoted ? null : listed?.Name ?? a.PreviousEmployer, listed?.Ticker, a.SourceFiling);
    }

    private static bool SameName(string a, string b)
    {
        static string First(string s) => new([.. s.Replace("The ", "", StringComparison.OrdinalIgnoreCase).TakeWhile(c => c is not (' ' or ',')).Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant)]);
        return First(a) == First(b);
    }
}

internal sealed record Career(string PersonId, string Name, bool HasPage, IReadOnlyList<Stay> Stays);

/// <summary>Everyone's stays and the companies' appointments, worked out from the loaded data. The answers built on it are cached.</summary>
internal sealed record MovesData(IReadOnlyDictionary<string, Company> Companies, IReadOnlyList<Career> Careers, IReadOnlyList<NewExecutive> Appointments,
    RelatedCompanies Related, int LatestYear)
{
    public static async Task<MovesData> LoadAsync(ICompanyRepository repository, CancellationToken ct)
    {
        var companies = (await repository.GetCompaniesAsync(ct)).ToDictionary(c => c.CompanyId, StringComparer.OrdinalIgnoreCase);
        var pay = await repository.GetExecutiveCompensationAsync(companies.Keys, ct);
        var appointments = await repository.GetNewExecutivesAsync(companies.Keys, ct);
        var covered = pay.GroupBy(p => p.CompanyId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => (First: g.Min(p => p.Year), Last: g.Max(p => p.Year)), StringComparer.OrdinalIgnoreCase);
        var joined = (await repository.GetJoiningDatesAsync(ct)).ToLookup(j => j.PersonId, StringComparer.OrdinalIgnoreCase);
        var hires = appointments.Where(a => a.PersonId is not null).ToLookup(a => a.PersonId!, StringComparer.OrdinalIgnoreCase);
        var paid = pay.ToLookup(p => p.PersonId, StringComparer.OrdinalIgnoreCase);
        var people = paid.Select(g => g.Key).Concat(hires.Select(g => g.Key)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var related = new RelatedCompanies(RelatedCompanies.Listed,
            CareerMoves.SharedPeople(people.Select(id => paid[id].Select(p => p.CompanyId).Concat(hires[id].Select(a => a.CompanyId)))));

        var careers = people.Select(id =>
        {
            var (rows, announced) = (paid[id].ToList(), hires[id].ToList());
            var name = rows.MaxBy(r => r.Year)?.ExecutiveName ?? announced[^1].Name;
            return new Career(id, name, rows.Count > 0, CareerMoves.Stays(rows, announced,
                joined[id].ToDictionary(j => j.CompanyId, StringComparer.OrdinalIgnoreCase), covered, related.Contains,
                id => CareerMoves.YearRunsAhead(companies.GetValueOrDefault(id)?.FiscalYearEnd)));
        }).Where(c => c.Stays.Count > 1 || hires.Contains(c.PersonId)).ToList();   // nobody else can be shown
        return new(companies, careers, appointments, related, pay.Count == 0 ? 0 : pay.Max(p => p.Year));
    }

    public static CompanyRefDto Ref(Company c) => new(c.Ticker, c.Name, c.Sector, c.PayCurrency ?? c.Currency);
}
