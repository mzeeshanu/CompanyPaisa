using System.Text.RegularExpressions;
using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;

namespace CompanyPaisa.Core.Features.ExecutiveMoves;

/// <summary>One person's time at one listed company, worked out by <see cref="CareerMoves"/>.</summary>
public sealed record Stay
{
    public required string CompanyId { get; init; }
    public required string Title { get; init; }
    public required int FromYear { get; init; }
    /// <summary>Whether something on record shows them arriving. The first year a company reported paying them doesn't: many had worked there for years.</summary>
    public bool StartKnown { get; init; }
    public DateOnly? StartsOn { get; init; }
    /// <summary>The last year the company reported paying them (the announcement's year when it hasn't yet).</summary>
    public required int LastYear { get; init; }
    /// <summary>Whether they left for another, unrelated listed company.</summary>
    public bool Moved { get; init; }
    public DateOnly? EndsOn { get; init; }
    public int? ToYear { get; init; }
    public bool Interim { get; init; }
    /// <summary>The company's last pay report already called them "former": they left in or before that year.</summary>
    public bool LeftOnRecord { get; init; }
    public string? SourceFiling { get; init; }

    /// <summary>Whole months, when both ends have a date.</summary>
    public int? Months => StartsOn is { } start && EndsOn is { } end ? Math.Max(1, CareerMoves.MonthsBetween(start, end)) : null;
    public int? Years => StartKnown && ToYear is { } to ? Math.Max(1, to - FromYear + 1) : null;

    /// <summary>
    /// A stay of at most this many years, ended by a move. Interim jobs are short by design and don't count. Without dates
    /// the calendar years touched decide, which can only make a stay look longer than it was.
    /// </summary>
    public bool IsShort(int maxYears) => Moved && StartKnown && !Interim && (Months is { } m ? m <= maxYears * 12 : Years <= maxYears);
}

/// <summary>
/// Works out who worked where, and when they moved, from the years companies reported paying people and the appointments
/// they announced (CP-152). Pure: no data access, no clock.
/// </summary>
public static partial class CareerMoves
{
    /// <summary>The next job must start within this many years of the last year on record, or something unlisted came between.</summary>
    private const int MaxGapYears = 2;

    /// <summary>A pay report lists three years, so someone who left can appear in it for that long.</summary>
    private const int YearsPerReport = 3;

    /// <param name="pay">One person's pay rows.</param>
    /// <param name="appointments">The same person's announced appointments.</param>
    /// <param name="joined">When they joined each company, where a filing says.</param>
    /// <param name="covered">The first and last year each company has any pay on record.</param>
    /// <param name="related">Whether a change between two companies isn't a real move (spin-offs, sister companies).</param>
    /// <param name="yearsRunAhead">Companies whose financial year ends by June (<see cref="YearRunsAhead"/>): their 2026 is mostly 2025.</param>
    /// <returns>Their stays, oldest first.</returns>
    public static IReadOnlyList<Stay> Stays(IReadOnlyCollection<ExecutiveCompensation> pay, IReadOnlyCollection<NewExecutive> appointments,
        IReadOnlyDictionary<string, JoiningDate> joined, IReadOnlyDictionary<string, (int First, int Last)> covered, Func<string, string, bool> related,
        Func<string, bool>? yearsRunAhead = null)
    {
        var stays = pay.GroupBy(p => p.CompanyId, StringComparer.OrdinalIgnoreCase)
            .Select(g => FromPay(g.Key, [.. g.OrderBy(p => p.Year)], appointments, joined.GetValueOrDefault(g.Key)))
            .ToList();
        stays.AddRange(appointments
            .Where(a => !stays.Any(s => Same(s.CompanyId, a.CompanyId)))
            .GroupBy(a => a.CompanyId, StringComparer.OrdinalIgnoreCase)
            .Select(g => FromAppointment(g.OrderBy(Starts).First(), g.OrderBy(Starts).Last())));
        stays = [.. stays.OrderBy(s => s.StartsOn?.Year ?? s.FromYear).ThenBy(s => s.LastYear).ThenBy(s => s.StartsOn)];

        for (var i = 0; i + 1 < stays.Count; i++)
        {
            var (left, joining) = (stays[i], stays[i + 1]);
            if (stays.Take(i + 1).Any(s => related(s.CompanyId, joining.CompanyId)))
            {
                // The same job under another name: how long they'd been there isn't what this company's own filings show.
                stays[i + 1] = joining with { StartKnown = false };
                continue;
            }
            // Still paid as "former" after starting elsewhere is severance or consulting: the new job ended the old one.
            if (left.LeftOnRecord && joining.StartKnown && joining.FromYear >= left.FromYear &&
                joining.FromYear < left.LastYear && joining.FromYear >= left.LastYear - YearsPerReport)
                left = left with { LastYear = joining.FromYear };
            // Paid by both for longer than the year of the change is two jobs at once, not a move.
            if (joining.FromYear < left.LastYear || joining.FromYear > left.LastYear + MaxGapYears) continue;
            // "2026" at a company whose year ended in January 2026 was worked in 2025: they may have been there first, not gone there next.
            if (joining.StartsOn is null && yearsRunAhead?.Invoke(joining.CompanyId) == true &&
                joining.FromYear - 1 <= left.FromYear - (left.StartsOn is null && yearsRunAhead(left.CompanyId) ? 1 : 0)) continue;
            // Leaving one listed company and turning up at the next shows when they arrived there.
            if (!joining.StartKnown && joining.FromYear <= left.LastYear + 1) stays[i + 1] = joining with { StartKnown = true };
            // The new job's first day ends this one, unless filings show they had already left.
            var date = joining.StartsOn is { } d && (left.LastYear >= covered.GetValueOrDefault(left.CompanyId).Last || d.Year <= left.LastYear + 1) ? d : (DateOnly?)null;
            // A move early in the year leaves the year before as the last one worked. Without a date, someone who dropped off
            // the pay tables may have stayed until the next job: count it, so a stay is never made to look shorter than it was.
            var year = date is { } e ? e.Year > left.LastYear && e.Month <= 6 ? e.Year - 1 : Math.Max(left.LastYear, e.Year)
                : left.LeftOnRecord ? left.LastYear : Math.Max(left.LastYear, joining.FromYear - 1);
            stays[i] = left with { Moved = true, EndsOn = date, ToYear = Math.Max(year, left.FromYear) };
        }
        return stays;
    }

    /// <summary>Whether a year end ("MM-dd") falls in the first half of the year; the first days of January are really December's end.</summary>
    public static bool YearRunsAhead(string? fiscalYearEnd) =>
        DateOnly.TryParseExact("2024-" + fiscalYearEnd, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var end) &&
        end.Month <= 6 && end.DayOfYear > 7;

    private static Stay FromPay(string company, List<ExecutiveCompensation> rows, IEnumerable<NewExecutive> appointments, JoiningDate? joined)
    {
        // A report calls someone who has since left "former" in every year it lists, the ones they worked included. So the title
        // comes from the other rows, but not when they left: that is no later than the last year they were paid.
        var held = rows.Where(r => !Former().IsMatch(r.Title)).ToList();
        if (held.Count == 0) held = rows;
        var first = rows[0].Year;
        // Companies whose financial year ends early call the year someone joined by the next one's number.
        var hired = appointments.Where(a => Same(a.CompanyId, company) && Math.Abs(Starts(a).Year - first) <= 1).MinBy(Starts);
        var promoted = hired?.Origin == HireOrigin.Promoted;
        if (promoted) hired = null;
        return new Stay
        {
            CompanyId = company, Title = held[^1].Title, FromYear = hired is not null ? Math.Min(first, Starts(hired).Year) : joined?.Year ?? first,
            LastYear = Math.Max(rows[^1].Year, joined?.Year ?? 0), LeftOnRecord = Former().IsMatch(rows[^1].Title),
            StartsOn = hired is not null ? Starts(hired) : joined?.On,
            StartKnown = hired is not null || joined is not null,
            Interim = held.All(r => InterimTitle().IsMatch(r.Title)),
            SourceFiling = hired?.SourceFiling ?? joined?.SourceFiling ?? rows[0].SourceFiling,
        };
    }

    private static Stay FromAppointment(NewExecutive first, NewExecutive latest) => new()
    {
        CompanyId = first.CompanyId, Title = latest.Title, FromYear = Starts(first).Year, LastYear = Starts(latest).Year,
        StartsOn = first.Origin == HireOrigin.Promoted ? null : Starts(first), StartKnown = first.Origin != HireOrigin.Promoted,
        Interim = InterimTitle().IsMatch(latest.Title), SourceFiling = first.SourceFiling,
    };

    /// <summary>
    /// The period of this many months in which a company announced the most leaders from outside (the latest such period on
    /// a tie), oldest first. Someone announced twice counts once; interim appointments don't count.
    /// </summary>
    public static IReadOnlyList<NewExecutive> BusiestPeriod(IEnumerable<NewExecutive> appointments, int months)
    {
        var hires = appointments.Where(a => a.Origin == HireOrigin.Outside && !InterimTitle().IsMatch(a.Title))
            .GroupBy(a => a.PersonId ?? a.Name, StringComparer.OrdinalIgnoreCase).Select(g => g.MinBy(a => a.AnnouncedOn)!)
            .OrderBy(a => a.AnnouncedOn).ThenBy(a => a.Name, StringComparer.Ordinal).ToList();
        return hires.Select(start => hires.Where(h => h.AnnouncedOn >= start.AnnouncedOn && h.AnnouncedOn < start.AnnouncedOn.AddMonths(months)).ToList())
            .Aggregate(new List<NewExecutive>(), (best, next) => next.Count >= best.Count ? next : best);
    }

    /// <summary>
    /// Pairs of companies that several people are on record at both of: usually a spin-off, a merger or sister companies
    /// rather than separate moves.
    /// </summary>
    public static IReadOnlyDictionary<(string A, string B), int> SharedPeople(IEnumerable<IEnumerable<string>> companiesPerPerson)
    {
        var pairs = new Dictionary<(string, string), int>();
        foreach (var companies in companiesPerPerson)
        {
            var ids = companies.Select(c => c.ToUpperInvariant()).Distinct().Order(StringComparer.Ordinal).ToList();
            for (var i = 0; i < ids.Count; i++)
                for (var j = i + 1; j < ids.Count; j++)
                    pairs[(ids[i], ids[j])] = pairs.GetValueOrDefault((ids[i], ids[j])) + 1;
        }
        return pairs;
    }

    /// <summary>Whole months between two dates, rounded to the nearest.</summary>
    public static int MonthsBetween(DateOnly from, DateOnly to) => (int)Math.Round((to.DayNumber - from.DayNumber) / 30.44, MidpointRounding.AwayFromZero);

    private static DateOnly Starts(NewExecutive a) => a.StartsOn ?? a.AnnouncedOn;
    private static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"\b(?:former|retired|ex)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Former();

    [GeneratedRegex(@"\b(?:interim|acting|fractional)\b", RegexOptions.IgnoreCase)]
    private static partial Regex InterimTitle();
}
