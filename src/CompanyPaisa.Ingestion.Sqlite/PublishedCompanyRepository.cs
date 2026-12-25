using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Data;
using Microsoft.Extensions.Logging;

namespace CompanyPaisa.Ingestion.Sqlite;

/// <summary>Something that keeps the published data in memory and follows its updates.</summary>
public interface IPublishedDataReader
{
    /// <summary>
    /// Loads the current data unless that was done already. Called before an update takes the file for itself: a first load
    /// in the middle of one would wait for it, and it for the load.
    /// </summary>
    void EnsureLoaded();

    /// <summary>
    /// Gets ready to show an update's data, already read and checked. It may throw, and then the update is refused and
    /// nothing changes. The returned action, run once the update is in place, only swaps.
    /// </summary>
    Action Prepare(CompanyData data);
}

/// <summary>
/// The site reading the database the ingestion API owns (DataSource:Provider "Published"). An update shows as soon as it is
/// applied, without a restart, from the copy that was loaded to check it.
/// </summary>
public sealed class PublishedCompanyRepository(PublishedDatabase database, IClock clock, IDataChangeSignal changeSignal, ILogger<PublishedCompanyRepository> logger)
    : SnapshotRepository([], reloadOnChange: false, debounceMs: 0, clock, changeSignal, logger), IPublishedDataReader
{
    protected override string Source => database.FilePath;

    protected override CompanyData Read(DateTimeOffset loadedAt) => database.Read(loadedAt);
}
