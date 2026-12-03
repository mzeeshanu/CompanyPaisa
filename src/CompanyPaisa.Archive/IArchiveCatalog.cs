namespace CompanyPaisa.Archive;

/// <summary>The archive's index: every file with its source and checksum, and every filing with its progress.</summary>
public interface IArchiveCatalog
{
    void Record(ArchivedFile file);
    ArchivedFile? Find(ArchiveKey key);
    IReadOnlyList<ArchivedFile> Files(string prefix = "");

    void RecordFiling(ArchivedFiling filing);
    ArchivedFiling? FindFiling(string source, string accession);
    IReadOnlyList<ArchivedFiling> Filings(string source, string? cik = null);

    /// <summary>The day a company's filing list was last read in full (so later runs only need what's newer).</summary>
    DateOnly? LastScan(string source, string cik);
    void RecordScan(string source, string cik, DateOnly day);

    CatalogStats Stats();
}

public sealed record CatalogStats(int Files, long Bytes, long StoredBytes, int Filings, int CompleteFilings, int Companies);
