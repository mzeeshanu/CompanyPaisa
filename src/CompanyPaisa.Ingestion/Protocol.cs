namespace CompanyPaisa.Ingestion;

/// <summary>The addresses and headers of the ingestion API, the same on both sides.</summary>
public static class IngestionProtocol
{
    public const string Root = "/ops/ingest/v1";
    /// <summary>SHA-256 of the body in lowercase hex. It is what the signature covers, so a stranger is turned away before sending 50 MB.</summary>
    public const string BodyHashHeader = "X-Agent-Content-SHA256";
    /// <summary>The revision a snapshot is.</summary>
    public const string RevisionHeader = "X-Data-Revision";
    /// <summary>The version a downloaded file is.</summary>
    public const string FileVersionHeader = "X-File-Version";
    /// <summary>The version a sent file was made from; left out for a new one.</summary>
    public const string ReplacesHeader = "X-File-Replaces";
}

/// <summary>The published revision and the latest batches, newest first.</summary>
public sealed record IngestionStatus(string Revision, IReadOnlyList<BatchAttempt> Recent);
