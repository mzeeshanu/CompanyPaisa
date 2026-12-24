namespace CompanyPaisa.Contracts;

/// <summary>People who left a listed company after a short stay and joined another, newest move first.</summary>
/// <param name="MaxYears">The longest stay that counts as short.</param>
/// <param name="FirstYear">Where a timeline of these careers starts.</param>
public sealed record ShortStaysResponse(IReadOnlyList<ShortStayPersonDto> People, int Total, int Page, int PageSize, int MaxYears, int FirstYear);

/// <param name="PersonId">Set when the person has a page.</param>
/// <param name="Stays">Every listed company they are on record at, oldest first.</param>
/// <param name="Shortest">Their shortest short stay.</param>
public sealed record ShortStayPersonDto(string? PersonId, string Name, string Title, IReadOnlyList<StayDto> Stays, StayDto Shortest);

/// <summary>
/// One person's time at one listed company. Exact dates come from announcements; otherwise only years are known (those
/// the company reported paying them), and the length is right to within about a year.
/// </summary>
/// <param name="StartKnown">False when no filing we have shows when they joined; <paramref name="FromYear"/> is then the first year they were listed.</param>
/// <param name="StartsOn">The announced first day (or the day it was announced), when there is one.</param>
/// <param name="EndsOn">When their next job started, when that date is known; null for the latest job.</param>
/// <param name="ToYear">The last year of the stay; null for the latest job.</param>
/// <param name="Months">Length, when both dates are known.</param>
/// <param name="Years">Length in calendar years touched; null for the latest job or an unknown start.</param>
/// <param name="SourceFiling">The filing the start (or first year) was read from.</param>
public sealed record StayDto(
    CompanyRefDto Company, string Title, int FromYear, bool StartKnown, DateOnly? StartsOn, DateOnly? EndsOn, int? ToYear,
    int? Months, int? Years, bool IsShort, string? SourceFiling);

/// <summary>Companies that announced several leaders hired from outside close together, most first.</summary>
public sealed record NewTeamsResponse(IReadOnlyList<NewTeamDto> Companies, int Total, int Page, int PageSize, int WithinMonths, DateOnly? Since);

/// <param name="Hired">Leaders hired from outside in the period.</param>
/// <param name="Months">Months from the first announcement to the last, rounded up.</param>
public sealed record NewTeamDto(CompanyRefDto Company, int Hired, int Months, IReadOnlyList<NewLeaderDto> Leaders);

/// <param name="Promoted">Promoted from inside: shown for context, not counted.</param>
/// <param name="Previous">The employer the announcement names.</param>
/// <param name="PreviousTicker">Set when they were last on record at a listed company with that name.</param>
public sealed record NewLeaderDto(
    string? PersonId, string Name, string Title, DateOnly AnnouncedOn, bool Promoted, string? Previous, string? PreviousTicker, string? SourceFiling);
