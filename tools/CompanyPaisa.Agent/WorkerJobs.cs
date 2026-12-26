using CompanyPaisa.Ingestion.Client;

namespace CompanyPaisa.Agent;

/// <summary>
/// The jobs of a worker without the source code. Same ids, schedules and options as <see cref="RepositoryJobs"/>, so the ops
/// console sees no difference. Still missing: the monthly refresh and the annual reports, which need Python (CP-171).
/// </summary>
public static class WorkerJobs
{
    // They all change the same copy of the database, and there is one SEC client at a time: on this PC, and with turns (CP-180) on all of them.
    private const string OneAtATime = "sec";
    private static readonly IReadOnlyList<string> Check = ["--validate", "--strict"];
    private static readonly IReadOnlyList<string> YesNo = ["false", "true"];

    public static IReadOnlyList<CatalogJob> Create(ImporterJobs importer, IJobTurns turns)
    {
        return
        [
            // It checks its own result before it replaces the database.
            Job("daily-sec-feed", "Daily SEC Filings Refresh",
                "Reads the published SEC companies that filed in the last days again, and publishes what changed if every strict check passes.",
                3600, "30 4 * * 2-6",
                [new("lookbackDays", "Lookback window (days)", ["1", "3", "7"], "3"), new("dryRun", "Dry-run (download and check, publish nothing)", YesNo, "false")],
                o => [["--daily-sec", "--days", o["lookbackDays"], .. o["dryRun"] == "true" ? ["--dry-run"] : Array.Empty<string>()]],
                o => o["dryRun"] == "true" ? JobOutput.Nothing : JobOutput.Everything),
            Job("import-market", "Import Single Market",
                "Imports one market (SEC, UK, EU, or ANZ), checks the data and publishes what changed.",
                14400, null,
                [new("market", "Market", ["sec", "uk", "eu", "anz"], "sec"), new("refreshLists", "Refresh exchange company lists", YesNo, "false")],
                o => [["--market", o["market"], .. o["refreshLists"] == "true" ? ["--refresh-lists"] : Array.Empty<string>()], Check]),
            Job("enrich-companies", "Enrich Websites & Locations",
                "Updates company websites, careers pages, street positions, and exchange categories, checks the data and publishes what changed.",
                7200, null, [], _ => [["--enrich"], Check]),
            Job("import-salaries", "Salaries & Job Postings",
                "Refreshes Department of Labor H-1B salaries or company job-ad pay ranges, then publishes to the site.",
                7200, "0 6 15 * *",
                [new("source", "Data source", ["salaries", "postings"], "salaries")],
                o => [[$"--{o["source"]}"], Check]),
            Job("validate-data", "Validate Dataset (--strict)",
                "Runs the strict financial and reference checks on the published data. Changes nothing.",
                1800, "0 9 1 * *", [], _ => [Check], _ => JobOutput.Reports),
            RepositoryJobs.HealthPing(),
        ];

        CatalogJob Job(string id, string name, string description, int timeout, string? schedule, IReadOnlyList<JobOptionSpec> options,
            Func<IReadOnlyDictionary<string, string>, IReadOnlyList<IReadOnlyList<string>>> steps, Func<IReadOnlyDictionary<string, string>, JobOutput>? output = null) => new()
        {
            Id = id, Name = name, Description = description, ConcurrencyGroup = OneAtATime, DefaultSchedule = schedule, TimeoutSeconds = timeout,
            AllowedOptions = options,
            BuiltInAction = (job, ct) => turns.RunAsync(OneAtATime, id, job.Due,
                mine => importer.RunAsync(id, job, steps(job.Options), output?.Invoke(job.Options) ?? JobOutput.Everything, mine), job.Log, ct),
        };
    }
}
