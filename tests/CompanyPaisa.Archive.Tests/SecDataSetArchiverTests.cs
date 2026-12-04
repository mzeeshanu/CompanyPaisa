using CompanyPaisa.Archive.Sec;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Archive.Tests;

/// <summary>The SEC's quarterly Financial Statement Data Sets into the archive, offline against a fake SEC.</summary>
public sealed class SecDataSetArchiverTests : IDisposable
{
    private readonly TempFolder _folder = new();
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 12, 3, 6, 0, 0, TimeSpan.Zero));
    private readonly FakeSecFetcher _sec = new();
    private readonly SqliteArchiveCatalog _catalog;
    private readonly FileArchive _archive;
    private readonly SecDataSetArchiver _archiver;

    public SecDataSetArchiverTests()
    {
        _catalog = new SqliteArchiveCatalog(Path.Combine(_folder.Path, "catalog.db"));
        _archive = new FileArchive(new LocalDiskBlobStore(_folder.Path), _catalog, _clock);
        var options = Options.Create(new ArchiveOptions { Root = _folder.Path, Sec = { UserAgent = "Test test@test.invalid", YearsBack = 10 } });
        _archiver = new SecDataSetArchiver(_sec, _archive, options, _clock, NullLogger<SecDataSetArchiver>.Instance);
    }

    [Fact]
    public void Holds_every_quarter_that_has_ended()
    {
        var quarters = SecDataSetArchiver.Quarters(new Quarter(2025, 3), new DateOnly(2026, 12, 3));

        Assert.Equal(["2025q3", "2025q4", "2026q1", "2026q2", "2026q3"], quarters.Select(q => q.ToString()));
        Assert.Equal(new Quarter(2016, 4), _archiver.DefaultFrom());   // ten years back from 2026-12-03
    }

    [Fact]
    public async Task Fetches_each_quarter_once_and_skips_one_not_yet_posted()
    {
        _sec.Serve(SecDataSetArchiver.Url(new(2026, 1)), [1, 2, 3]).Serve(SecDataSetArchiver.Url(new(2026, 2)), [4, 5]);

        var first = await _archiver.ArchiveAsync(new Quarter(2026, 1));
        var asked = _sec.Requests;
        var second = await _archiver.ArchiveAsync(new Quarter(2026, 1));

        Assert.Equal((3, 2, 0), (first.Quarters, first.Stored, first.AlreadyArchived));
        Assert.Equal([new Quarter(2026, 3)], first.NotPublished);
        Assert.Equal([1, 2, 3], await _archive.ReadAsync(SecDataSetArchiver.Key(new(2026, 1))));
        Assert.Equal("https://www.sec.gov/files/dera/data/financial-statement-data-sets/2026q2.zip", _catalog.Find(SecDataSetArchiver.Key(new(2026, 2)))!.SourceUrl);
        // The second run asks only for the quarter that wasn't there.
        Assert.Equal((2, 1), (second.AlreadyArchived, _sec.Requests - asked));
    }

    public void Dispose()
    {
        _catalog.Dispose();
        _folder.Dispose();
    }
}
