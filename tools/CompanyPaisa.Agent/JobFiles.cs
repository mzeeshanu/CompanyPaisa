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

    /// <summary>Lists only jobs write. They leave git (CP-20), so they are named here and not found among the shipped ones.</summary>
    public static readonly IReadOnlyList<string> FoundByJobs =
        ["reference/company-categories.csv", "reference/company-sites.csv", "reference/geocoded-locations.csv", "reference/job-boards.csv"];

    /// <summary>The site reads these from its own image, so what a job adds shows only after they are committed.</summary>
    public static readonly IReadOnlyList<string> ReadByTheSite =
    [
        "reference/us-zip-centroids.csv", "reference/uk-postcode-districts.csv", "reference/ca-postal-areas.csv",
        "reference/eu-postcodes.csv", "reference/anz-postcodes.csv", "reference/pk-postcodes.csv"
    ];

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
            "import-report-anz.md", "import-report-pk.md", "audit-report.md", "import-report-enrichment.md", "import-report-salaries.md", "import-report-postings.md" }
            .Select(name => new WorkerFile(name, Path.Combine(folder, "data", name)))
    ];

    /// <summary>The ones that came with the program and those <see cref="FoundByJobs"/>.</summary>
    public static IReadOnlyList<WorkerFile> Lists(string folder, string shippedData) =>
    [
        .. new[] { "curated", "reference" }.Select(part => Path.Combine(shippedData, part)).Where(Directory.Exists).SelectMany(part => Directory.EnumerateFiles(part, "*.csv"))
            .Where(path => !IsKeptByHand(path) && !path.EndsWith(".sample.csv", StringComparison.OrdinalIgnoreCase))
            .Select(path => Path.GetRelativePath(shippedData, path).Replace('\\', '/')).Union(FoundByJobs, StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal)
            .Select(path => new WorkerFile(Path.GetFileName(path), Path.Combine(folder, "data", path)))
    ];
}
