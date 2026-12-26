namespace CompanyPaisa.Agent;

/// <summary>
/// Lightweight 5-field UTC cron schedule evaluator (<c>minute hour day-of-month month day-of-week</c>).
/// Supports <c>*</c>, single numbers, comma lists, ranges (<c>1-5</c>), and step values (<c>*/15</c>).
/// </summary>
public sealed class CronSchedule
{
    private readonly HashSet<int> _minutes;
    private readonly HashSet<int> _hours;
    private readonly HashSet<int> _daysOfMonth;
    private readonly HashSet<int> _months;
    private readonly HashSet<int> _daysOfWeek;

    public string Expression { get; }

    private CronSchedule(
        string expression,
        HashSet<int> minutes,
        HashSet<int> hours,
        HashSet<int> daysOfMonth,
        HashSet<int> months,
        HashSet<int> daysOfWeek)
    {
        Expression = expression;
        _minutes = minutes;
        _hours = hours;
        _daysOfMonth = daysOfMonth;
        _months = months;
        _daysOfWeek = daysOfWeek;
    }

    public static CronSchedule Parse(string expression)
    {
        var parts = expression.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 5)
            throw new FormatException($"Cron expression must have 5 fields: '{expression}'.");

        return new CronSchedule(
            expression,
            ParseField(parts[0], 0, 59),
            ParseField(parts[1], 0, 23),
            ParseField(parts[2], 1, 31),
            ParseField(parts[3], 1, 12),
            ParseField(parts[4], 0, 6));
    }

    /// <summary>Returns the next UTC occurrence strictly after <paramref name="afterUtc"/>.</summary>
    public DateTimeOffset? GetNextOccurrence(DateTimeOffset afterUtc)
    {
        var t = new DateTimeOffset(afterUtc.UtcDateTime.Year, afterUtc.UtcDateTime.Month, afterUtc.UtcDateTime.Day,
            afterUtc.UtcDateTime.Hour, afterUtc.UtcDateTime.Minute, 0, TimeSpan.Zero).AddMinutes(1);
        var limit = t.AddYears(2);

        while (t <= limit)
        {
            if (!_months.Contains(t.Month))
            {
                t = new DateTimeOffset(t.Year, t.Month, 1, 0, 0, 0, TimeSpan.Zero).AddMonths(1);
                continue;
            }
            if (!_daysOfMonth.Contains(t.Day) || !_daysOfWeek.Contains((int)t.DayOfWeek))
            {
                t = new DateTimeOffset(t.Year, t.Month, t.Day, 0, 0, 0, TimeSpan.Zero).AddDays(1);
                continue;
            }
            if (!_hours.Contains(t.Hour))
            {
                t = new DateTimeOffset(t.Year, t.Month, t.Day, t.Hour, 0, 0, TimeSpan.Zero).AddHours(1);
                continue;
            }
            if (!_minutes.Contains(t.Minute))
            {
                t = t.AddMinutes(1);
                continue;
            }
            return t;
        }
        return null;
    }

    /// <summary>
    /// The newest UTC occurrence after <paramref name="afterUtc"/> up to <paramref name="nowUtc"/>, or null: after days off, the
    /// run that is due is the last one missed, not the first.
    /// </summary>
    public DateTimeOffset? GetLatestDue(DateTimeOffset afterUtc, DateTimeOffset nowUtc)
    {
        DateTimeOffset? latest = null;
        while (GetNextOccurrence(latest ?? afterUtc) is { } next && next <= nowUtc) latest = next;
        return latest;
    }

    private static HashSet<int> ParseField(string field, int min, int max)
    {
        var set = new HashSet<int>();
        foreach (var token in field.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var stepParts = token.Split('/');
            var step = stepParts.Length == 2 ? int.Parse(stepParts[1]) : 1;
            if (step <= 0) throw new FormatException($"Invalid cron step in '{field}'.");

            var rangePart = stepParts[0];
            int start, end;
            if (rangePart == "*")
            {
                start = min;
                end = max;
            }
            else if (rangePart.Contains('-'))
            {
                var bounds = rangePart.Split('-');
                start = int.Parse(bounds[0]);
                end = int.Parse(bounds[1]);
            }
            else
            {
                start = int.Parse(rangePart);
                end = stepParts.Length == 2 ? max : start;
            }

            if (start < min || end > max || start > end)
                throw new FormatException($"Cron field '{field}' out of range [{min}..{max}].");

            for (var v = start; v <= end; v += step)
                set.Add(v);
        }
        return set;
    }
}
