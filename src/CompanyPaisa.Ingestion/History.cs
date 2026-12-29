namespace CompanyPaisa.Ingestion;

/// <summary>The current data set, or an earlier one that is still kept.</summary>
/// <param name="PublishedAt">Null for the copy everything started from.</param>
/// <param name="Job">What published it.</param>
public sealed record DataSetRevision(string Revision, bool Current, DateTimeOffset? PublishedAt, string? Job, long Companies, long Bytes);

/// <summary>The earlier revisions of the published data set, and the way back to one.</summary>
public interface IDataSetHistory
{
    /// <summary>The current revision, then the kept ones, newest first.</summary>
    Task<IReadOnlyList<DataSetRevision>> ListAsync(CancellationToken ct = default);

    /// <summary>
    /// Publishes a kept revision's data again, as a new revision: numbers never go back, so work that started from the data
    /// being left is refused. What is left behind is kept too, so this can be undone the same way.
    /// </summary>
    /// <param name="current">The revision the person was looking at when they decided.</param>
    /// <returns>The new revision, or null when <paramref name="revision"/> isn't kept.</returns>
    /// <exception cref="BatchRefusedException">Nothing was changed: the data has moved on, or the site can't show the old one.</exception>
    Task<string?> GoBackAsync(string revision, string current, CancellationToken ct = default);
}
