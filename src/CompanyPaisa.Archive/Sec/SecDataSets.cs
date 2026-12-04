using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Archive.Sec;

/// <summary>A calendar quarter, as the SEC names its data-set files ("2026q1").</summary>
public readonly record struct Quarter(int Year, int Number) : IComparable<Quarter>
{
    public static Quarter Of(DateOnly day) => new(day.Year, (day.Month - 1) / 3 + 1);
    public Quarter Next() => Number == 4 ? new(Year + 1, 1) : new(Year, Number + 1);
    public Quarter Previous() => Number == 1 ? new(Year - 1, 4) : new(Year, Number - 1);
    public int CompareTo(Quarter other) => (Year, Number).CompareTo((other.Year, other.Number));
    public override string ToString() => $"{Year}q{Number}";
}

/// <summary>What archiving the data sets did.</summary>
public sealed record DataSetArchiveResult(int Quarters, int Stored, int AlreadyArchived, IReadOnlyList<Quarter> NotPublished);

/// <summary>
/// The SEC's Financial Statement Data Sets: one zip a quarter (sub, num, pre, tag) with every number in the primary
/// statements of every filing made in that quarter, as the SEC itself extracted them. Reader D reads them.
/// </summary>
public interface ISecDataSetArchiver
{
    Task<DataSetArchiveResult> ArchiveAsync(Quarter from, CancellationToken ct = default);
}

public sealed class SecDataSetArchiver(ISecFetcher sec, IArchive archive, IOptions<ArchiveOptions> options, TimeProvider clock,
    ILogger<SecDataSetArchiver> logger) : ISecDataSetArchiver
{
    public const string Folder = "sec/datasets/financial-statements";

    public static ArchiveKey Key(Quarter q) => new($"{Folder}/{q}.zip");

    public static Uri Url(Quarter q) => new($"https://www.sec.gov/files/dera/data/financial-statement-data-sets/{q}.zip");

    /// <summary>The quarters to hold: from the first one asked for to the last one that has ended (a quarter's file is
    /// posted after it ends; the current quarter never has one).</summary>
    public static IReadOnlyList<Quarter> Quarters(Quarter from, DateOnly today)
    {
        var last = Quarter.Of(today).Previous();
        var list = new List<Quarter>();
        for (var q = from; q.CompareTo(last) <= 0; q = q.Next()) list.Add(q);
        return list;
    }

    /// <summary>The first quarter that covers the archive's depth (filings of the last <c>YearsBack</c> years).</summary>
    public Quarter DefaultFrom() =>
        Quarter.Of(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime).AddYears(-options.Value.Sec.YearsBack));

    /// <summary>Fetches each quarter's zip that isn't archived yet. A quarter once archived is kept as it was fetched:
    /// the SEC has reposted old quarters before (December 2024), and the archive refuses changed bytes under a key.</summary>
    public async Task<DataSetArchiveResult> ArchiveAsync(Quarter from, CancellationToken ct = default)
    {
        var quarters = Quarters(from, DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime));
        int stored = 0, already = 0;
        var notPublished = new List<Quarter>();
        foreach (var q in quarters)
        {
            ct.ThrowIfCancellationRequested();
            if (archive.Contains(Key(q))) { already++; continue; }
            var bytes = await sec.GetAsync(Url(q), ct);
            if (bytes is null) { notPublished.Add(q); logger.LogInformation("{Quarter}: not published yet", q); continue; }
            await archive.StoreAsync(Key(q), bytes, Url(q).ToString(), ct);
            stored++;
            logger.LogInformation("{Quarter}: {Size:N1} MB", q, bytes.Length / 1e6);
        }
        return new DataSetArchiveResult(quarters.Count, stored, already, notPublished);
    }
}
