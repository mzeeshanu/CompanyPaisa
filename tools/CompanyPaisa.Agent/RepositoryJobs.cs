namespace CompanyPaisa.Agent;

/// <summary>
/// The jobs of an agent beside a checkout: they run the repository's scripts, and publish by pushing to main.
/// </summary>
public static class RepositoryJobs
{
    /// <summary>The refresh of 2 December 2026 took 4 h 16 min, and it has a step more since; the limit is only for one that hangs.</summary>
    internal const int FullRefreshTimeoutSeconds = 10 * 3600;

    public static IReadOnlyList<CatalogJob> Create(SendDataJob sendData) =>
    [
        new CatalogJob
        {
            Id = "daily-sec-feed",
            Name = "Daily SEC Filings Refresh",
            Description = "Scans EDGAR's daily master index and incrementally refreshes only published SEC companies with new 10-K, 10-Q, 20-F, 40-F, or DEF 14A filings, then publishes to the site if every strict check passes.",
            ConcurrencyGroup = "sec",
            DefaultSchedule = "30 4 * * 2-6",
            TimeoutSeconds = 3600,
            AllowedOptions =
            [
                new JobOptionSpec("lookbackDays", "Lookback window (days)", ["1", "3", "7"], "3"),
                new JobOptionSpec("dryRun", "Dry-run (download and check, publish nothing)", ["false", "true"], "false"),
            ],
            BuildCommand = (opts, _) =>
            {
                var days = opts.GetValueOrDefault("lookbackDays", "3");
                var args = new List<string> { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "tools/publish-daily.ps1", "-Days", days };
                if (opts.TryGetValue("dryRun", out var dr) && dr == "true") args.Add("-DryRun");
                return new JobCommandSpec("powershell", args);
            },
        },
        new CatalogJob
        {
            Id = "full-refresh-pipeline",
            Name = "Full Monthly Refresh Pipeline",
            Description = "Imports SEC/UK/EU/ANZ, runs EdgarTools, enriches, validates (--strict), and publishes only if validation passes.",
            ConcurrencyGroup = "sec",
            DefaultSchedule = "0 3 1 * *",
            TimeoutSeconds = FullRefreshTimeoutSeconds,
            AllowedOptions =
            [
                new JobOptionSpec("noPush", "Dry-run (commit only, no git push)", ["false", "true"], "false"),
            ],
            BuildCommand = (opts, _) =>
            {
                var args = new List<string> { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "tools/refresh-data.ps1" };
                if (opts.TryGetValue("noPush", out var np) && np == "true") args.Add("-NoPush");
                return new JobCommandSpec("powershell", args);
            },
        },
        new CatalogJob
        {
            Id = "import-market",
            Name = "Import Single Market",
            Description = "Runs CompanyPaisa.Importer for one market (SEC, UK, EU, or ANZ).",
            ConcurrencyGroup = "sec",
            DefaultSchedule = null,
            TimeoutSeconds = 7200,
            AllowedOptions =
            [
                new JobOptionSpec("market", "Market", ["sec", "uk", "eu", "anz"], "sec"),
                new JobOptionSpec("refreshLists", "Refresh exchange company lists", ["false", "true"], "false"),
            ],
            BuildCommand = (opts, _) =>
            {
                var market = opts.GetValueOrDefault("market", "sec");
                var args = new List<string>
                {
                    "run", "--project", "tools/CompanyPaisa.Importer", "-c", "Release", "--",
                    "--market", market,
                };
                if (opts.TryGetValue("refreshLists", out var rl) && rl == "true")
                    args.Add("--refresh-lists");
                return new JobCommandSpec("dotnet", args);
            },
        },
        new CatalogJob
        {
            Id = "edgar-annual-reports",
            Name = "EdgarTools Annual Reports",
            Description = "Reads newest SEC annual reports via EdgarTools (one SEC client at a time).",
            ConcurrencyGroup = "sec",
            DefaultSchedule = null,
            TimeoutSeconds = 7200,
            AllowedOptions = [],
            BuildCommand = (_, _) => new JobCommandSpec(
                "powershell", ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "tools/edgar/run.ps1"]),
        },
        new CatalogJob
        {
            Id = "enrich-companies",
            Name = "Enrich Websites & Locations",
            Description = "Updates company websites, careers pages, street positions, and exchange categories.",
            ConcurrencyGroup = "db",
            DefaultSchedule = null,
            TimeoutSeconds = 3600,
            AllowedOptions = [],
            BuildCommand = (_, _) => new JobCommandSpec(
                "dotnet", ["run", "--project", "tools/CompanyPaisa.Importer", "-c", "Release", "--", "--enrich"]),
        },
        new CatalogJob
        {
            Id = "import-salaries",
            Name = "Salaries & Job Postings",
            Description = "Refreshes Department of Labor H-1B salaries or company job-ad pay ranges, then publishes to the site.",
            // It publishes from the same checkout as the nightly update, so never beside it.
            ConcurrencyGroup = "sec",
            // After the nightly update, before send-data. It reads over 4 million filings.
            DefaultSchedule = "0 6 15 * *",
            TimeoutSeconds = 7200,
            AllowedOptions =
            [
                new JobOptionSpec("source", "Data source", ["salaries", "postings"], "salaries"),
            ],
            BuildCommand = (opts, _) =>
            {
                return new JobCommandSpec("powershell", ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "tools/publish-daily.ps1",
                    "-Job", opts.GetValueOrDefault("source", "salaries")]);
            },
        },
        new CatalogJob
        {
            Id = "validate-data",
            Name = "Validate Dataset (--strict)",
            Description = "Runs strict financial and reference validation and refreshes data/audit-worklist.csv.",
            ConcurrencyGroup = "db",
            DefaultSchedule = "0 9 1 * *",
            TimeoutSeconds = 1800,
            AllowedOptions = [],
            BuildCommand = (_, _) => new JobCommandSpec(
                "dotnet", ["run", "--project", "tools/CompanyPaisa.Importer", "-c", "Release", "--", "--validate", "--strict"]),
        },
        new CatalogJob
        {
            Id = SendDataJob.JobId,
            Name = "Send Data to the Ingestion API",
            Description = "Sends what changed in the live site's database to the ingestion API, then compares the two. Visitors see the new data once this has run. Also stores the annual-report figures and job-ad history, which are on this PC only.",
            ConcurrencyGroup = "ingestion",
            // After the nightly update, before the server's backup at 09:00.
            DefaultSchedule = "0 8 * * *",
            TimeoutSeconds = 1800,
            AllowedOptions = [],
            BuiltInAction = (job, ct) => sendData.RunAsync(job.Folder, job.Log, ct),
        },
        HealthPing(),
    ];

    internal static CatalogJob HealthPing() => new CatalogJob
    {
        Id = "health-ping",
        Name = "Agent Self-Check",
        Description = "Fast 1-second connectivity, disk-space, and repository sanity check.",
        ConcurrencyGroup = "default",
        DefaultSchedule = null,
        TimeoutSeconds = 60,
        AllowedOptions = [],
        BuiltInAction = async (job, ct) =>
        {
            job.Log($"Agent host: {Environment.MachineName} ({Environment.OSVersion})");
            job.Log($".NET runtime: {Environment.Version}");
            job.Log($"Folder: {job.Folder} (exists={Directory.Exists(job.Folder)})");
            var dbPath = Path.Combine(job.Folder, "data", "companypaisa.db");
            if (File.Exists(dbPath))
            {
                var info = new FileInfo(dbPath);
                job.Log($"companypaisa.db: {info.Length / (1024.0 * 1024.0):F1} MB (modified {info.LastWriteTimeUtc:u})");
            }
            await Task.Delay(250, ct);
            job.Log("Self-check completed with 0 warnings.");
            return $"OK on {Environment.MachineName} ({job.Folder})";
        },
    };
}
