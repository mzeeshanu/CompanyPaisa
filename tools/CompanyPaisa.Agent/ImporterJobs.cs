using CompanyPaisa.Ingestion;

namespace CompanyPaisa.Agent;

/// <param name="Importer">The importer that comes with the worker.</param>
/// <param name="ShippedData">The hand-kept and reference lists that come with the worker.</param>
/// <param name="SecUserAgent">Who the SEC is told is calling; it requires a contact address.</param>
public sealed record ImporterSettings(string Importer, string ShippedData, string SecUserAgent)
{
    public static ImporterSettings From(AgentOptions options) => new(
        Path.Combine(AppContext.BaseDirectory, "importer", OperatingSystem.IsWindows() ? "CompanyPaisa.Importer.exe" : "CompanyPaisa.Importer"),
        Path.Combine(AppContext.BaseDirectory, "shipped", "data"), options.SecUserAgent);
}

/// <summary>Runs a program in a folder, with extra environment variables, and returns its exit code.</summary>
public delegate Task<int> RunProgram(JobCommandSpec command, string folder, Action<string> log, CancellationToken ct, IReadOnlyDictionary<string, string>? environment = null);

/// <summary>
/// An update without the source code (CP-171): download the published data, let the importer change that copy, check it, and
/// send what changed. Nothing is published unless every step succeeded. The importer runs as a program of its own, so
/// cancelling it is certain and its memory is gone when it ends.
/// </summary>
public sealed class ImporterJobs(IPublishedData published, ImporterSettings settings, RunProgram? run = null)
{
    private readonly RunProgram _run = run ?? ChildProcess.RunAsync;

    /// <summary>Lists people keep by hand: the worker's version always wins. The importer writes the others itself.</summary>
    private static readonly HashSet<string> KeptByHand = new(StringComparer.OrdinalIgnoreCase)
    {
        "audit-decisions.csv", "category-overrides.csv", "financial-corrections.csv", "related-companies.csv", "utah-offices.csv", "employer-aliases.csv"
    };

    /// <summary>
    /// What EdgarTools read from the annual reports. The SEC import prefers these figures where it has them, so without them
    /// it works but gives other numbers for some companies.
    /// </summary>
    private const string AnnualReports = "data/cache/edgar";

    /// <param name="steps">The importer's arguments, one entry per run.</param>
    /// <param name="publish">False for a check or a trial: the published data stays as it is.</param>
    public async Task<string> RunAsync(string jobId, JobContext job, IReadOnlyList<IReadOnlyList<string>> steps, bool publish, CancellationToken ct)
    {
        var annualReports = Path.Combine(job.Folder, AnnualReports);
        if (publish && steps.Any(ReadsSecFigures) && !(Directory.Exists(annualReports) && Directory.EnumerateFiles(annualReports, "*.json").Any()))
            throw new InvalidOperationException($"{annualReports} is empty: without the annual reports' figures this would publish other numbers. Copy the folder from the PC that did the last monthly refresh.");
        if (!settings.SecUserAgent.Contains('@'))
            throw new InvalidOperationException("Agent:SecUserAgent is empty: the SEC wants to know who is calling (\"CompanyPaisa name@example.com\").");
        for (var attempt = 1; ; attempt++)
        {
            Prepare(job.Folder);
            var database = Path.Combine(job.Folder, "data", "companypaisa.db");
            var revision = await published.DownloadAsync(database, job.Log, ct);
            job.Log($"Working on revision {revision}.");
            foreach (var step in steps) await ImportAsync(job, step, ct);
            if (!publish) return $"Finished; nothing was published (revision {revision}).";

            try
            {
                var result = await published.PublishAsync(database, revision, jobId, job.Log, ct);
                return result.Changes == 0
                    ? $"No figures changed (revision {result.Revision})."
                    : $"Published {result.Changes:N0} changes (revision {result.Revision}).";
            }
            // Another PC published meanwhile. Again from its version; what was downloaded is still in the cache.
            catch (BatchRefusedException ex) when (ex.Code == RefusalCode.StaleRevision && attempt == 1)
            {
                job.Log($"{ex.Message} Starting again from the new one.");
            }
        }
    }

    private static bool ReadsSecFigures(IReadOnlyList<string> step) => step.Contains("--daily-sec") || step is ["--market", "sec", ..];

    private async Task ImportAsync(JobContext job, IReadOnlyList<string> arguments, CancellationToken ct)
    {
        var name = string.Join(' ', arguments);
        job.Log($"== {name}");
        var environment = new Dictionary<string, string> { ["COMPANYPAISA_DATA_ROOT"] = job.Folder, ["Importer__Sec__UserAgent"] = settings.SecUserAgent };
        var exitCode = await _run(new JobCommandSpec(settings.Importer, arguments), job.Folder, job.Log, ct, environment);
        if (exitCode != 0) throw new InvalidOperationException($"The importer ({name}) ended with code {exitCode}. Nothing was published.");
    }

    /// <summary>Puts the shipped lists in the data folder, without touching the ones earlier runs have added to.</summary>
    private void Prepare(string folder)
    {
        foreach (var source in Directory.EnumerateFiles(settings.ShippedData, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(folder, "data", Path.GetRelativePath(settings.ShippedData, source));
            if (File.Exists(target) && !KeptByHand.Contains(Path.GetFileName(source))) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(source, target, overwrite: true);
        }
    }
}
