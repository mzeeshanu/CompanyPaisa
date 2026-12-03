namespace CompanyPaisa.Archive;

/// <summary>The archive's index: every file with its source and checksum, and every filing with its progress.</summary>
public interface IArchiveCatalog
{
    void Record(ArchivedFile file);
    ArchivedFile? Find(ArchiveKey key);
    IReadOnlyList<ArchivedFile> Files(string prefix = "");

    void RecordFiling(ArchivedFiling filing);
    ArchivedFiling? FindFiling(string source, string accession);

    /// <summary>Records that another company lists the same filing (a joint 10-K, such as Eversource and NSTAR Electric).
    /// The files stay in the folder of the company that archived it first, whose CIK is <see cref="ArchivedFiling.Cik"/>.</summary>
    void LinkFiling(string source, string accession, string cik);

    /// <summary>The filings, or a company's filings: those it filed and those it shares with another company.</summary>
    IReadOnlyList<ArchivedFiling> Filings(string source, string? cik = null);

    /// <summary>The day a company's filing list was last read in full (so later runs only need what's newer).</summary>
    DateOnly? LastScan(string source, string cik);
    void RecordScan(string source, string cik, DateOnly day);

    CatalogStats Stats();
}

public sealed record CatalogStats(int Files, long Bytes, long StoredBytes, int Filings, int CompleteFilings, int Companies);
