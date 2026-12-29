namespace CompanyPaisa.Contracts;

public enum PayMixScopeKind { Region, City, PostalCode, Company, Person }

/// <summary>Pay in whole US dollars, by what it is paid in. Shares and options are at their value on the day they were promised.</summary>
/// <param name="CashIncentives">Bonuses and cash paid under yearly incentive plans.</param>
/// <param name="Other">Pension growth, perks and everything else.</param>
public sealed record PayMixDto(decimal Salary, decimal CashIncentives, decimal Shares, decimal Options, decimal Other)
{
    public decimal Cash => Salary + CashIncentives;
    public decimal Equity => Shares + Options;
    public decimal Total => Cash + Equity + Other;
}

/// <summary>What the figures cover: a country, state, city, the area around a place, one company or one person.</summary>
/// <param name="Key">Asks for the same place again (?near=); null for a company or person.</param>
/// <param name="Name">"Utah", "Salt Lake City, UT", "84101", "Apple Inc.", "Tim Cook".</param>
/// <param name="InSentence">"in Utah", "within 25 miles of 84101", "at Apple Inc.".</param>
/// <param name="State">The company's or person's home state or country, with the typical executive's pay there.</param>
/// <param name="Country">"US": the country it lies in.</param>
/// <param name="StateCode">"UT": the one US state it lies in; null for a country.</param>
public sealed record PayMixScopeDto(PayMixScopeKind Kind, string? Key, string Name, string InSentence, double? RadiusMiles,
    PayMixCompanyDto? Company = null, PayMixPersonDto? Person = null, PayMixStateDto? State = null, string? Country = null, string? StateCode = null);

/// <param name="Typical">The typical executive's pay there; null with fewer than 5 companies.</param>
public sealed record PayMixStateDto(string Key, string Name, PayMixDto? Typical);

/// <param name="Place">"Austin, TX": the head office, and the key that asks for that city.</param>
public sealed record PayMixCompanyDto(string Ticker, string Name, string Place);

public sealed record PayMixPersonDto(string PersonId, string Name, string Title, int Year, PayMixCompanyDto Company, PayMixDto Pay, PayReceivedDto? Received = null);

/// <summary>What equity brought in during the year, before tax, whenever it was promised. Not part of the year's pay: those shares were counted when promised.</summary>
/// <param name="Shares">Shares that became theirs, at that day's price.</param>
/// <param name="Options">The gain on options they used.</param>
public sealed record PayReceivedDto(decimal Shares, decimal Options)
{
    public decimal Total => Shares + Options;
}

/// <summary>Equity promised and equity received in the same year, for the executives whose filing gives both.</summary>
/// <param name="Promised">The middle executive's shares and options promised; half were promised more.</param>
/// <param name="Received">The middle executive's shares and options received; half received more.</param>
/// <param name="ReceivedMore">How many received more than they were promised that year.</param>
/// <param name="Most">Who received the most.</param>
public sealed record PayMixReceivedDto(int People, decimal Promised, decimal Received, int ReceivedMore, IReadOnlyList<PayMixPersonDto> Most);

/// <summary>A state or city beside the others: its typical executive.</summary>
public sealed record PayMixPlaceDto(string Key, string Name, int People, int Companies, PayMixDto Typical, bool IsThis);

/// <summary>A company near the place, with its named executives' pay added up.</summary>
public sealed record PayMixNearbyDto(PayMixCompanyDto Company, double DistanceMiles, PayMixDto Pay);

/// <param name="People">Executives counted, each once, in their latest year.</param>
/// <param name="LeftOut">Executives here whose filing doesn't split their pay into cash and shares in a way that adds up.</param>
/// <param name="Typical">The average of the middle fifth by total pay; null when nobody is counted.</param>
/// <param name="TypicalPeople">How many people that is.</param>
/// <param name="Everyone">Everyone added up.</param>
/// <param name="Largest">People paid more than <paramref name="LargestAbove"/>: a few of them can be most of a place's total.</param>
/// <param name="EveryoneElse">Everyone added up without them; null when there are none, or nobody else.</param>
/// <param name="FromYear">The oldest year counted.</param>
/// <param name="Places">States or cities to compare with, by how much of the typical executive's pay is equity. Only places with enough companies.</param>
/// <param name="Received">Null when no filing here says what was received; smaller companies may leave it out.</param>
/// <param name="PlacesAre">Region or City; what <paramref name="Places"/> lists.</param>
public sealed record PayMixResponse(PayMixScopeDto Scope, int People, int Companies, int LeftOut, PayMixDto? Typical, int TypicalPeople, PayMixDto Everyone,
    int Largest, decimal LargestAbove, PayMixDto? EveryoneElse, int FromYear, IReadOnlyList<PayMixPersonDto> HighestPaid, int Page, int PageSize,
    PayMixScopeKind PlacesAre, IReadOnlyList<PayMixPlaceDto> Places, IReadOnlyList<PayMixNearbyDto> Nearby, PayMixReceivedDto? Received = null);
