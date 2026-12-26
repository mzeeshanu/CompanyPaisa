using System.ComponentModel.DataAnnotations;

namespace CompanyPaisa.Ingestion;

/// <summary>appsettings section "Ingestion".</summary>
public sealed class IngestionOptions
{
    public const string SectionName = "Ingestion";

    /// <summary>Off: the API's addresses don't exist.</summary>
    public bool Enabled { get; set; }
    /// <summary>The database this API owns. Nothing else may write to it.</summary>
    public string DatabasePath { get; set; } = "";
    /// <summary>Copied to <see cref="DatabasePath"/> when that doesn't exist yet.</summary>
    public string SeedPath { get; set; } = "data/companypaisa.db";
    /// <summary>Earlier revisions kept beside the database, to go back to.</summary>
    [Range(0, 50)] public int RevisionsKept { get; set; } = 3;
    /// <summary>The largest batch accepted, as sent. Cloudflare's free plan stops at 100 MB.</summary>
    [Range(1, 95)] public int MaxBatchMegabytes { get; set; } = 50;
    /// <summary>The most a batch may unpack to.</summary>
    [Range(1, 4096)] public int MaxUnpackedMegabytes { get; set; } = 512;
    /// <summary>Calls a minute from one address. A job needs three or four.</summary>
    [Range(1, 10_000)] public int RequestsPerMinute { get; set; } = 60;
    /// <summary>Removing more than this share of a table's rows in a market needs an OK (the 2 December 2026 refresh: 0.4%).</summary>
    [Range(0, 100)] public double MaxRemovedPercent { get; set; } = 2;
    /// <summary>Up to this many rows may always go, so a small table isn't stopped by one row.</summary>
    [Range(0, 100_000)] public int AlwaysRemovable { get; set; } = 25;
    /// <summary>Removing more companies than this needs an OK (the 2 December 2026 refresh: 13).</summary>
    [Range(0, 100_000)] public int MaxRemovedCompanies { get; set; } = 25;
    /// <summary>A worker's file may not shrink below this share of the stored one; 0 lets one through that really did.</summary>
    [Range(0, 100)] public int MinFilePercent { get; set; } = 50;
    /// <summary>A worker that hasn't been heard from for this long loses its turn. Workers call every 2 minutes.</summary>
    [Range(5, 120)] public int LeaseMinutes { get; set; } = 10;
}

/// <summary>A batch as it arrived, already signed for and saved to a file that can be read again.</summary>
/// <param name="ContentHash">SHA-256 of the bytes, in hex: the same id with another hash is another batch.</param>
public sealed record IncomingBatch(string BatchId, string ContentHash, string Worker, string Path);

/// <summary>The published data set and the only way to change it.</summary>
public interface IDataSetIngestor
{
    Task<string> CurrentRevisionAsync(CancellationToken ct = default);

    /// <summary>
    /// Applies a batch completely or not at all. A repeat of an applied batch does nothing and returns the first result.
    /// </summary>
    /// <exception cref="BatchRefusedException">The batch wasn't applied; the data is as it was.</exception>
    Task<BatchResult> ApplyAsync(IncomingBatch batch, CancellationToken ct = default);

    /// <summary>The result of an applied batch, or null.</summary>
    Task<BatchResult?> FindAsync(string batchId, CancellationToken ct = default);

    /// <summary>A whole copy of the current data set and the revision it is. The stream deletes its file when closed.</summary>
    Task<(string Revision, Stream Database)> SnapshotAsync(CancellationToken ct = default);
}

/// <summary>One time a batch was sent, and what came of it.</summary>
public sealed record BatchAttempt(string BatchId, string ContentHash, string Worker, string? Job, DateTimeOffset At, string Outcome, string? Message);

/// <summary>Remembers every attempt, refused ones too, and the removals someone has allowed.</summary>
public interface IBatchJournal
{
    void Record(BatchAttempt attempt);
    IReadOnlyList<BatchAttempt> Recent(int count);
    /// <summary>Allows a refused batch to remove what it asked to: that content only. False when it was never refused for that.</summary>
    bool AllowRemovals(string batchId, string actor, DateTimeOffset at);
    bool RemovalsAllowed(string batchId, string contentHash);
}
