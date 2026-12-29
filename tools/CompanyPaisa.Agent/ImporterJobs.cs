using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Client;

namespace CompanyPaisa.Agent;

/// <param name="Importer">The importer that comes with the worker.</param>
/// <param name="ShippedData">The hand-kept and reference lists that come with the worker.</param>
/// <param name="SecUserAgent">Who the SEC is told is calling; it requires a contact address.</param>
/// <param name="AnnualReportReader">The folder with the annual-report reader and its own Python (tools/edgar/bundle.ps1).</param>
public sealed record ImporterSettings(string Importer, string ShippedData, string SecUserAgent, string AnnualReportReader)
{
    public static ImporterSettings From(AgentOptions options) => new(
        Path.Combine(AppContext.BaseDirectory, "importer", OperatingSystem.IsWindows() ? "CompanyPaisa.Importer.exe" : "CompanyPaisa.Importer"),
        Path.Combine(AppContext.BaseDirectory, "shipped", "data"), options.SecUserAgent,
        Path.Combine(AppContext.BaseDirectory, "edgar"));
}

/// <summary>Runs a program in a folder, with extra environment variables, and returns its exit code.</summary>
public delegate Task<int> RunProgram(JobCommandSpec command, string folder, Action<string> log, CancellationToken ct, IReadOnlyDictionary<string, string>? environment = null);

/// <summary>What a job leaves on the server when it succeeds.</summary>
public enum JobOutput
{
    /// <summary>A trial.</summary>
    Nothing,
    /// <summary>A check of the published data: its reports, whatever it found.</summary>
    Reports,
    /// <summary>The changed data, lists and reports.</summary>
    Everything
}

/// <summary>
/// An update without the source code (CP-171): download the published data and the files jobs build up, let the importer
/// change those copies, check the result, and send what changed. Nothing is published unless every step succeeded. The
/// importer runs as a program of its own, so cancelling it is certain and its memory is gone when it ends.
/// </summary>
public sealed class ImporterJobs(IPublishedData published, IWorkerFiles files, ImporterSettings settings, RunProgram? run = null)
{
    /// <summary>The one step that isn't the importer's: EdgarTools reads each company's newest annual report (<see cref="JobFiles.AnnualReports"/>).</summary>
    public static readonly IReadOnlyList<string> ReadAnnualReports = ["annual-reports"];

    private readonly RunProgram _run = run ?? ChildProcess.RunAsync;

    /// <param name="steps">The importer's arguments, one entry per run, or <see cref="ReadAnnualReports"/>.</param>
    public async Task<string> RunAsync(string jobId, JobContext job, IReadOnlyList<IReadOnlyList<string>> steps, JobOutput output, CancellationToken ct)
    {
        if (!settings.SecUserAgent.Contains('@'))
            throw new InvalidOperationException("Agent:SecUserAgent is empty: the SEC wants to know who is calling (\"CompanyPaisa name@example.com\").");
        IReadOnlyList<WorkerFile> onlyHere = JobFiles.OnlyHere(job.Folder), reports = JobFiles.Reports(job.Folder),
            all = [.. onlyHere, .. JobFiles.Lists(job.Folder, settings.ShippedData), .. reports];
        for (var attempt = 1; ; attempt++)
        {
            await files.FetchAsync(all, job.Log, ct);
            Prepare(job.Folder);
            // An import without them would publish companies without their website, position or category.
            if (output == JobOutput.Everything && JobFiles.FoundByJobs.Where(list => !File.Exists(Path.Combine(job.Folder, "data", list))).ToList() is { Count: > 0 } missing)
                throw new InvalidOperationException($"Not here and not on the server: {string.Join(", ", missing)}. Put back the server's files from a backup first.");
            var annualReports = Path.Combine(job.Folder, JobFiles.AnnualReports);
            if (output == JobOutput.Everything && steps.Any(ReadsSecFigures) && !(Directory.Exists(annualReports) && Directory.EnumerateFiles(annualReports, "*.json").Any()))
                throw new InvalidOperationException($"{annualReports} is empty and the server doesn't have the annual reports' figures either: without them this would publish other numbers. The job edgar-annual-reports reads them.");
            var database = Path.Combine(job.Folder, "data", "companypaisa.db");
            var revision = await published.DownloadAsync(database, job.Log, ct);
            job.Log($"Working on revision {revision}.");

            PublishResult? result = null;
            try
            {
                foreach (var step in steps) await RunStepAsync(job, step, ct);
                if (output == JobOutput.Everything) result = await published.PublishAsync(database, revision, jobId, job.Log, ct);
            }
            // Another PC published meanwhile. Again from its version; what was downloaded is still in the cache.
            catch (BatchRefusedException ex) when (ex.Code == RefusalCode.StaleRevision && attempt == 1)
            {
                job.Log($"{ex.Message} Starting again from the new one.");
                continue;
            }
            catch (Exception) when (output != JobOutput.Nothing && !ct.IsCancellationRequested)
            {
                // The lists of a failed job are dropped, but ads seen today can't be seen again, and a failed check's report says why.
                try { await files.SaveAsync(output == JobOutput.Reports ? reports : [.. onlyHere.Where(f => f.CantBeRemade)], job.Log, ct: ct); }
                catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException) { job.Log(ex.Message); }
                throw;
            }

            if (output != JobOutput.Nothing) await files.SaveAsync(output == JobOutput.Reports ? reports : all, job.Log, ct: ct);
            if (output == JobOutput.Everything) ReportListsTheSiteLacks(job);
            return result switch
            {
                null => $"Finished; nothing was published (revision {revision}).",
                { Changes: 0 } => $"No figures changed (revision {result.Revision}).",
                _ => $"Published {result.Changes:N0} changes (revision {result.Revision})."
            };
        }
    }

    private static bool ReadsSecFigures(IReadOnlyList<string> step) => step.Contains("--daily-sec") || step is ["--market", "sec", ..];

    private async Task RunStepAsync(JobContext job, IReadOnlyList<string> arguments, CancellationToken ct)
    {
        var name = string.Join(' ', arguments);
        job.Log($"== {name}");
        var environment = new Dictionary<string, string> { ["COMPANYPAISA_DATA_ROOT"] = job.Folder, ["Importer__Sec__UserAgent"] = settings.SecUserAgent };
        // -I and -B: nothing outside its folder is loaded, and nothing is written there. -u: its progress shows as it happens.
        var command = ReferenceEquals(arguments, ReadAnnualReports)
            ? new JobCommandSpec(Path.Combine(settings.AnnualReportReader, "python", "python.exe"),
                ["-I", "-B", "-u", "-X", "utf8", Path.Combine(settings.AnnualReportReader, "extract.py")])
            : new JobCommandSpec(settings.Importer, arguments);
        var exitCode = await _run(command, job.Folder, job.Log, ct, environment);
        if (exitCode != 0) throw new InvalidOperationException($"The step {name} ended with code {exitCode}. Nothing was published.");
    }

    private void ReportListsTheSiteLacks(JobContext job)
    {
        foreach (var list in JobFiles.ReadByTheSite)
        {
            string shipped = Path.Combine(settings.ShippedData, list), mine = Path.Combine(job.Folder, "data", list);
            if (File.Exists(shipped) && File.Exists(mine) && !File.ReadAllBytes(shipped).AsSpan().SequenceEqual(File.ReadAllBytes(mine)))
                job.Log($"{list} differs from the one in the source code. The site reads that one: commit {mine} to use the new places there.");
        }
    }

    /// <summary>Puts the shipped lists in the data folder, without touching the ones earlier runs have added to.</summary>
    private void Prepare(string folder)
    {
        foreach (var source in Directory.EnumerateFiles(settings.ShippedData, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(folder, "data", Path.GetRelativePath(settings.ShippedData, source));
            if (File.Exists(target) && !JobFiles.IsKeptByHand(source)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(source, target, overwrite: true);
        }
    }
}
