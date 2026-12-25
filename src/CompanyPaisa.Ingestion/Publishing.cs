namespace CompanyPaisa.Ingestion;

/// <summary>What publishing a database did.</summary>
/// <param name="Changes">Changes sent; 0 when the published data was already the same.</param>
public sealed record PublishResult(string Revision, int Changes, IReadOnlyDictionary<string, TableCounts> Tables);

/// <summary>Makes the published data set the same as a finished database on this PC (ADR 0003).</summary>
public interface IDataSetPublisher
{
    /// <param name="database">A finished, checked database. It is only read.</param>
    /// <param name="job">Named in the batch and in the server's journal.</param>
    /// <param name="log">Gets a line for each step.</param>
    /// <exception cref="BatchRefusedException">The server refused the changes; the published data is as it was.</exception>
    Task<PublishResult> PublishAsync(string database, string job, Action<string> log, CancellationToken ct = default);
}

/// <summary>For a job that starts from the published data instead of a file of its own.</summary>
public interface IPublishedData : IDataSetPublisher
{
    /// <summary>Writes a copy of the published database to <paramref name="database"/> and returns its revision.</summary>
    Task<string> DownloadAsync(string database, Action<string> log, CancellationToken ct = default);

    /// <summary>
    /// Publishes a database that was made from revision <paramref name="basedOn"/>. If the published data has moved on since,
    /// it is refused as <see cref="RefusalCode.StaleRevision"/>: sending it would undo what came in between.
    /// </summary>
    /// <exception cref="BatchRefusedException">The server refused the changes, or the data moved on.</exception>
    Task<PublishResult> PublishAsync(string database, string basedOn, string job, Action<string> log, CancellationToken ct = default);
}

/// <summary>The ingestion API as a worker sees it.</summary>
public interface IIngestionApi
{
    Task<string> CurrentRevisionAsync(CancellationToken ct = default);
    /// <summary>Downloads the whole published database to <paramref name="path"/> and returns its revision.</summary>
    Task<string> DownloadSnapshotAsync(string path, CancellationToken ct = default);
    /// <summary>Sends a batch. Sending the same one again is safe.</summary>
    Task<BatchResult> SendAsync(Guid batchId, string path, CancellationToken ct = default);
    /// <summary>The result of an applied batch, or null.</summary>
    Task<BatchResult?> FindAsync(Guid batchId, CancellationToken ct = default);
}
