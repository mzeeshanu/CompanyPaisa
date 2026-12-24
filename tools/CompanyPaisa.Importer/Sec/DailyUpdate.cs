using System.Globalization;
using System.Text.Json;
using CompanyPaisa.Data;

namespace CompanyPaisa.Importer.Sec;

/// <summary>The decisions <see cref="DailySecFeed"/> makes unattended: how far back to look, what must not be lost, and what changed.</summary>
public static class DailyUpdate
{
    /// <summary>EDGAR's daily indexes are read this far back at most; the monthly refresh covers a longer gap.</summary>
    public const int MaxLookbackDays = 14;

    /// <summary>The days asked for, or back to the day before the last publish when that is longer ago.</summary>
    public static int Lookback(int asked, string? publishedOn, DateOnly today)
    {
        var gap = DateOnly.TryParseExact(publishedOn, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var last)
            ? today.DayNumber - last.DayNumber + 2
            : 0;
        return Math.Clamp(Math.Max(asked, gap), 1, MaxLookbackDays);
    }

    /// <summary>
    /// What a refresh would drop that was published, in words; null when nothing. More than half of the pay rows, a
    /// year of pay between others, or an appointment of the last 12 months doesn't disappear from the filings: something wasn't
    /// read. The oldest years do go when a new proxy arrives (only the newest few are read), unless a proxy failed to download.
    /// </summary>
    public static string? WhatWouldBeLost(IReadOnlyList<int> publishedPayYears, IReadOnlyList<int> payYears, int fromYear, bool proxyFailed,
        IReadOnlyList<DateOnly> publishedAppointments, IReadOnlyList<DateOnly> appointments, DateOnly today)
    {
        var inRange = publishedPayYears.Where(y => y >= fromYear).ToList();
        var oldestRead = payYears.Count == 0 || proxyFailed ? int.MinValue : payYears.Min();
        var missing = inRange.Except(payYears).Where(y => y > oldestRead).Order().ToList();
        if (missing.Count > 0) return $"executive pay for {string.Join(", ", missing)}";
        if (payYears.Count * 2 < inRange.Count) return $"{inRange.Count - payYears.Count} of {inRange.Count} executive pay rows";

        var recent = today.AddYears(-1);
        var had = publishedAppointments.Count(d => d >= recent);
        var has = appointments.Count(d => d >= recent);
        return has < had ? $"{had - has} of {had} recent appointments" : null;
    }

    /// <summary>The companies whose published rows differ, whatever order the rows are stored in.</summary>
    public static IReadOnlyList<string> ChangedCompanies(CompanyData before, CompanyData after)
    {
        var old = Rows(before);
        var now = Rows(after);
        return old.Keys.Union(now.Keys, StringComparer.OrdinalIgnoreCase)
            .Where(id => !old.TryGetValue(id, out var a) || !now.TryGetValue(id, out var b) || !a.SequenceEqual(b, StringComparer.Ordinal))
            .Order(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static Dictionary<string, List<string>> Rows(CompanyData data)
    {
        var rows = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        void Add<T>(IEnumerable<T> items, Func<T, string> company)
        {
            foreach (var item in items)
            {
                if (!rows.TryGetValue(company(item), out var list)) rows[company(item)] = list = [];
                list.Add(typeof(T).Name + JsonSerializer.Serialize(item));
            }
        }
        Add(data.Companies, c => c.CompanyId);
        Add(data.Financials, f => f.CompanyId);
        Add(data.Pay, p => p.CompanyId);
        Add(data.Appointments, a => a.CompanyId);
        Add(data.WorkerPays, w => w.CompanyId);
        foreach (var list in rows.Values) list.Sort(StringComparer.Ordinal);
        return rows;
    }
}
