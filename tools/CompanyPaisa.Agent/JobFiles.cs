using CompanyPaisa.Ingestion.Client;

namespace CompanyPaisa.Agent;

/// <summary>Which files in a data folder the server keeps too (ADR 0003, decision 5).</summary>
public static class JobFiles
{
    /// <summary>
    /// What EdgarTools read from the annual reports. The SEC import prefers these figures where it has them, so without them
    /// it works but gives other numbers for some companies.
    /// </summary>
    public const string AnnualReports = "data/cache/edgar";

    /// <summary>Lists people keep by hand: they come with the program and the server never has them. The importer writes the others itself.</summary>
    private static readonly HashSet<string> KeptByHand = new(StringComparer.OrdinalIgnoreCase)
    {
        "audit-decisions.csv", "category-overrides.csv", "financial-corrections.csv", "related-companies.csv", "utah-offices.csv", "employer-aliases.csv"
    };

    public static bool IsKeptByHand(string path) => KeptByHand.Contains(Path.GetFileName(path));

    /// <summary>In no other place than the PC that made them; git never had them.</summary>
    public static IReadOnlyList<WorkerFile> OnlyHere(string folder) =>
    [
        new("annual-reports", Path.Combine(folder, AnnualReports), IsFolder: true),
        new("job-ads", Path.Combine(folder, "data/cache/postings/postings.db"), CantBeRemade: true),
    ];

    /// <summary>What the console shows about the data.</summary>
    public static IReadOnlyList<WorkerFile> Reports(string folder) =>
    [
        .. new[] { "validation-report.md", "edgar-crosscheck.md", "audit-worklist.csv", "removed-companies.csv", "import-report.md", "import-report-uk.md", "import-report-eu.md",
            "import-report-anz.md", "import-report-enrichment.md", "import-report-salaries.md", "import-report-postings.md" }
            .Select(name => new WorkerFile(name, Path.Combine(folder, "data", name)))
    ];

    /// <param name="shippedData">The lists that came with the program say which there are.</param>
    public static IReadOnlyList<WorkerFile> Lists(string folder, string shippedData) =>
    [
        .. Directory.EnumerateFiles(shippedData, "*.csv", SearchOption.AllDirectories).Where(path => !IsKeptByHand(path)).Order(StringComparer.Ordinal)
            .Select(path => new WorkerFile(Path.GetFileName(path), Path.Combine(folder, "data", Path.GetRelativePath(shippedData, path))))
    ];
}
