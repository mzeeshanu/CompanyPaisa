using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Core.Services;

namespace CompanyPaisa.Core.Features.PayMix;

/// <summary>Everyone's latest pay split into cash, equity and the rest, worked out once per data set; every place and filter starts from it.</summary>
public sealed class PayMixIndex(ICompanyRepository repository, ICurrencyConverter fx)
{
    /// <summary>Pay this many years older than the newest on record is too old to stand beside it.</summary>
    internal const int YearsBack = 2;

    private readonly PerDataSet<PayMixData> _data = new(repository, (companies, ct) => PayMixData.LoadAsync(repository, companies, fx, ct));

    internal Task<PayMixData> GetAsync(CancellationToken ct) => _data.GetAsync(ct);
}

internal sealed class PaidCompany(Company company, CompanyLocation headOffice)
{
    public Company Company { get; } = company;
    public CompanyLocation HeadOffice { get; } = headOffice;
    public string Country { get; } = TopPaidCeoService.CountryOf(headOffice, company);
    /// <summary>"US-TX", "CA-ON", or the country where there are no states.</summary>
    public string StateKey => Country is "US" or "CA" ? $"{Country}-{HeadOffice.State.ToUpperInvariant()}" : Country;
    public string CityKey => $"{HeadOffice.City}, {HeadOffice.State}";
    public PayMixCompanyDto ToDto() => new(Company.Ticker, Company.Name, CityKey);
}

/// <param name="Pay">In US dollars; null when the filing's parts aren't known.</param>
/// <param name="Counts">Whether this is the row that stands for the person: someone two companies report is counted once.</param>
internal sealed record PaidPerson(string PersonId, string Name, string Title, int Year, PaidCompany At, PayMixDto? Pay, bool Counts, PayReceivedDto? Received = null)
{
    public PayMixPersonDto ToDto() => new(PersonId, Name, Title, Year, At.ToDto(), Pay!, Received);
}

internal sealed record PayMixData(IReadOnlyList<PaidPerson> People, IReadOnlyDictionary<string, PaidCompany> Companies, int FromYear)
{
    private static readonly GeoBoundingBox World = new(-90, 90, -180, 180);

    public static async Task<PayMixData> LoadAsync(ICompanyRepository repository, IReadOnlyList<Company> all, ICurrencyConverter fx, CancellationToken ct)
    {
        var offices = (await repository.GetLocationsWithinAsync(World, ct)).Where(l => l.IsHeadquarters)
            .GroupBy(l => l.CompanyId, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var companies = all.Where(c => offices.ContainsKey(c.CompanyId))
            .ToDictionary(c => c.CompanyId, c => new PaidCompany(c, offices[c.CompanyId]), StringComparer.OrdinalIgnoreCase);
        // Capped at this year, so one misread year can't make everyone else's pay too old.
        var pay = (await repository.GetExecutiveCompensationAsync(companies.Keys, ct)).Where(p => p.Year <= DateTime.UtcNow.Year).ToList();
        var fromYear = pay.Count == 0 ? 0 : pay.Max(p => p.Year) - PayMixIndex.YearsBack;

        var people = new List<PaidPerson>();
        foreach (var rows in pay.GroupBy(p => p.PersonId, StringComparer.OrdinalIgnoreCase))
        {
            var year = rows.Max(r => r.Year);
            if (year < fromYear) continue;
            // Two companies in one year: a parent and its subsidiary reporting the same pay, or a move. The larger, then the parent.
            var latest = rows.Where(r => r.Year == year).OrderByDescending(r => r.Total).ThenBy(r => r.CompanyId, StringComparer.Ordinal).ToList();
            people.AddRange(latest.Select((r, i) => new PaidPerson(r.PersonId, r.ExecutiveName, r.Title, r.Year, companies[r.CompanyId],
                Split(r, companies[r.CompanyId].Company, fx), i == 0, Received(r, companies[r.CompanyId].Company, fx))));
        }
        return new(people, companies, fromYear);
    }

    /// <summary>Only with both parts known: one alone would look like everything they received.</summary>
    private static PayReceivedDto? Received(ExecutiveCompensation r, Company c, ICurrencyConverter fx) =>
        r is { OptionsExercised: { } options, StockVested: { } shares }
            ? new(Math.Round(fx.ToUsd(shares, c.PayCurrency ?? c.Currency)), Math.Round(fx.ToUsd(options, c.PayCurrency ?? c.Currency))) : null;

    private static PayMixDto? Split(ExecutiveCompensation r, Company c, ICurrencyConverter fx)
    {
        if (r is not { CashIncentive: { } incentive, PensionGrowth: not null, OptionAwards: { } options } || r.Total <= 0) return null;
        decimal Usd(decimal x) => Math.Round(fx.ToUsd(x, c.PayCurrency ?? c.Currency));
        return new(Usd(r.Salary), Usd(r.Bonus + incentive), Usd(r.StockAwards - options), Usd(options), Usd(r.Other - incentive));
    }
}
