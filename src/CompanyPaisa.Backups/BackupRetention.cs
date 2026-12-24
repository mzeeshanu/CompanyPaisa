using System.Globalization;

namespace CompanyPaisa.Backups;

/// <summary>Which backups to keep: the newest days, then the last one of each week and of each month.</summary>
public static class BackupRetention
{
    public static IReadOnlySet<DateOnly> Keep(IEnumerable<DateOnly> days, BackupOptions options)
    {
        var newest = days.Distinct().OrderDescending().ToList();
        return newest.Take(options.KeepDays)
            .Concat(newest.GroupBy(Week).Take(options.KeepWeeks).Select(g => g.First()))
            .Concat(newest.GroupBy(d => (d.Year, d.Month)).Take(options.KeepMonths).Select(g => g.First()))
            .ToHashSet();
    }

    private static (int, int) Week(DateOnly day)
    {
        var date = day.ToDateTime(TimeOnly.MinValue);
        return (ISOWeek.GetYear(date), ISOWeek.GetWeekOfYear(date));
    }
}
