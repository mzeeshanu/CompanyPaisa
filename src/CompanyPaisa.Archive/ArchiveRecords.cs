namespace CompanyPaisa.Archive;

/// <summary>
/// One archived file: what it is, where it came from, and the checksum of the bytes as the source sent them.
/// <see cref="Key"/> is the logical path; <see cref="StoredPath"/> is where the blob sits (the key plus ".gz" when stored
/// compressed); <see cref="Sha256"/> is the lower-case hex SHA-256 of the original, uncompressed bytes.
/// </summary>
public sealed record ArchivedFile(
    ArchiveKey Key, string StoredPath, string Sha256, long Size, long StoredSize, string SourceUrl, DateTimeOffset FetchedUtc);

/// <summary>A filing the archive holds (or is filling). Complete once every file it needs has been stored.</summary>
public sealed record ArchivedFiling(
    string Source, string Cik, string Accession, string Form, DateOnly Filed, DateOnly? ReportDate, string PrimaryDocument,
    bool Complete, string? Missing, DateTimeOffset UpdatedUtc);

/// <summary>Result of re-reading the archive and checking every file against its recorded checksum.</summary>
public sealed record VerifyReport(int Checked, IReadOnlyList<string> Corrupt, IReadOnlyList<string> MissingBlobs, IReadOnlyList<string> Unrecorded)
{
    public bool Healthy => Corrupt.Count == 0 && MissingBlobs.Count == 0;
}

/// <summary>Thrown when a source sends different bytes for a file the archive already holds: archived files never change.</summary>
public sealed class ArchiveConflictException(ArchiveKey key, string existing, string incoming)
    : Exception($"{key} is already archived with sha256 {existing}; the source now sends {incoming}. Archived files never change: store it under a new (dated) key.");

/// <summary>Thrown when a stored file no longer matches its checksum.</summary>
public sealed class ArchiveCorruptException(ArchiveKey key)
    : Exception($"{key} no longer matches its recorded checksum.");
