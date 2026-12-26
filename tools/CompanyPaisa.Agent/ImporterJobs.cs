using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Client;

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
    private readonly RunProgram _run = run ?? ChildProcess.RunAsync;

    /// <param name="steps">The importer's arguments, one entry per run.</param>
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
            var annualReports = Path.Combine(job.Folder, JobFiles.AnnualReports);
            if (output == JobOutput.Everything && steps.Any(ReadsSecFigures) && !(Directory.Exists(annualReports) && Directory.EnumerateFiles(annualReports, "*.json").Any()))
                throw new InvalidOperationException($"{annualReports} is empty and the server doesn't have the annual reports' figures either: without them this would publish other numbers.");
            var database = Path.Combine(job.Folder, "data", "companypaisa.db");
            var revision = await published.DownloadAsync(database, job.Log, ct);
            job.Log($"Working on revision {revision}.");

            PublishResult? result = null;
            try
            {
                foreach (var step in steps) await ImportAsync(job, step, ct);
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
            return result switch
            {
                null => $"Finished; nothing was published (revision {revision}).",
                { Changes: 0 } => $"No figures changed (revision {result.Revision}).",
                _ => $"Published {result.Changes:N0} changes (revision {result.Revision})."
            };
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
            if (File.Exists(target) && !JobFiles.IsKeptByHand(source)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(source, target, overwrite: true);
        }
    }
}
