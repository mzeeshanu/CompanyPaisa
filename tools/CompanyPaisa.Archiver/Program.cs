// Fills and checks the filing archive (docs/adr/0002-filing-archive-and-audit.md). From the repo root:
//   dotnet run --project tools/CompanyPaisa.Archiver -c Release -- sec                       every SEC company the site publishes
//   dotnet run --project tools/CompanyPaisa.Archiver -c Release -- sec --tickers AAPL,GS     a few
//   dotnet run --project tools/CompanyPaisa.Archiver -c Release -- sec --limit 50            the first 50
//   dotnet run --project tools/CompanyPaisa.Archiver -c Release -- datasets [--from 2016q1]  the SEC's quarterly statement data sets
//   dotnet run --project tools/CompanyPaisa.Archiver -c Release -- verify                    re-check every checksum
//   dotnet run --project tools/CompanyPaisa.Archiver -c Release -- stats
// Stopping it (Ctrl+C) is safe: the next run carries on from the first filing that isn't complete.
// The SEC identity is Archive:Sec:UserAgent, or else the importer's Importer:Sec:UserAgent (appsettings.Local.json).

using System.Diagnostics;
using CompanyPaisa.Archive;
using CompanyPaisa.Archive.Sec;
using CompanyPaisa.Archiver;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

var repo = RepoRoot();
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = [], ContentRootPath = AppContext.BaseDirectory });
builder.Configuration
    .AddJsonFile(Path.Combine(repo, "tools", "CompanyPaisa.Importer", "appsettings.Local.json"), optional: true)
    .AddJsonFile("appsettings.Local.json", optional: true)
    .AddEnvironmentVariables();
builder.Services.AddFilingArchive(builder.Configuration);
builder.Services.PostConfigure<ArchiveOptions>(o =>
{
    if (string.IsNullOrWhiteSpace(o.Sec.UserAgent)) o.Sec.UserAgent = builder.Configuration["Importer:Sec:UserAgent"] ?? "";
});
using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Archiver");
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); logger.LogWarning("Stopping after the filings in progress…"); };

return args switch
{
    ["sec", .. var rest] => await ArchiveSecAsync(rest),
    ["datasets", .. var rest] => await ArchiveDataSetsAsync(rest),
    ["verify"] => await VerifyAsync(),
    ["stats"] => Stats(),
    _ => Usage()
};

async Task<int> ArchiveSecAsync(string[] rest)
{
    var options = host.Services.GetRequiredService<IOptions<ArchiveOptions>>().Value;
    var archiver = host.Services.GetRequiredService<ISecArchiver>();
    var fetcher = host.Services.GetRequiredService<ISecFetcher>();
    var companies = PublishedSecCompanies.Read(Path.Combine(repo, "data", "companypaisa.db"));
    if (Option(rest, "--tickers") is { } tickers)
    {
        var only = tickers.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
        companies = companies.Where(c => only.Contains(c.CompanyId)).ToList();
    }
    if (Option(rest, "--limit") is { } limit) companies = companies.Take(int.Parse(limit)).ToList();
    // One CIK can back two listings (share classes); archive it once.
    var ciks = companies.GroupBy(c => SecIndexes.Cik10(c.Cik)).Select(g => (Cik: g.Key, Ids: string.Join(",", g.Select(c => c.CompanyId)))).ToList();

    logger.LogInformation("Archiving {Count} SEC filers into {Root} ({Forms}, {Years} years, {Rate}/s)",
        ciks.Count, options.Root, string.Join(" ", options.Sec.EffectiveForms), options.Sec.YearsBack, options.Sec.MaxRequestsPerSecond);
    var clock = Stopwatch.StartNew();
    int done = 0, filings = 0, files = 0, withProblems = 0;
    var problems = new List<string>();
    try
    {
        await Parallel.ForEachAsync(ciks, new ParallelOptions { MaxDegreeOfParallelism = options.Sec.Parallelism, CancellationToken = cts.Token },
            async (company, ct) =>
            {
                CompanyArchiveResult result;
                try { result = await archiver.ArchiveCompanyAsync(company.Cik, ct); }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    result = new CompanyArchiveResult(company.Cik, 0, 0, 0, 0, [$"{e.GetType().Name}: {e.Message}"]);
                }
                lock (problems)
                {
                    done++;
                    filings += result.FilingsArchived;
                    files += result.FilesStored;
                    if (result.Problems.Count > 0)
                    {
                        withProblems++;
                        problems.AddRange(result.Problems.Select(p => $"{company.Ids} (CIK {company.Cik}): {p}"));
                    }
                    if (done % 25 == 0 || done == ciks.Count)
                    {
                        var perCompany = clock.Elapsed / done;
                        logger.LogInformation("{Done}/{Total} filers · {Filings} filings · {Files} files · {Requests} requests ({Rate:F1}/s) · ~{Left:F0} min left",
                            done, ciks.Count, filings, files, fetcher.Requests, fetcher.Requests / Math.Max(clock.Elapsed.TotalSeconds, 1),
                            (perCompany * (ciks.Count - done)).TotalMinutes);
                    }
                }
            });
    }
    catch (OperationCanceledException) { logger.LogWarning("Stopped; run again to carry on."); }

    var log = WriteRunLog(options.Root, "sec", [
        $"Filers: {done} of {ciks.Count}", $"Filings archived this run: {filings}", $"Files stored this run: {files}",
        $"SEC requests: {fetcher.Requests}", $"Time: {clock.Elapsed:hh\\:mm\\:ss}", $"Filers with problems: {withProblems}", "", .. problems]);
    logger.LogInformation("Done: {Done}/{Total} filers, {Filings} filings, {Files} files in {Elapsed:hh\\:mm\\:ss}; {Problems} filers with problems (see {Log})",
        done, ciks.Count, filings, files, clock.Elapsed, withProblems, log);
    Stats();
    return cts.IsCancellationRequested ? 2 : 0;
}

async Task<int> ArchiveDataSetsAsync(string[] rest)
{
    var archiver = (SecDataSetArchiver)host.Services.GetRequiredService<ISecDataSetArchiver>();
    var from = Option(rest, "--from") is { } f && System.Text.RegularExpressions.Regex.Match(f, @"^(\d{4})q([1-4])$") is { Success: true } m
        ? new Quarter(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value))
        : archiver.DefaultFrom();
    var clock = Stopwatch.StartNew();
    try
    {
        var result = await archiver.ArchiveAsync(from, cts.Token);
        logger.LogInformation("Data sets from {From}: {Quarters} quarters, {Stored} fetched, {Already} already archived, not published: {NotPublished} ({Elapsed:hh\\:mm\\:ss})",
            from, result.Quarters, result.Stored, result.AlreadyArchived, string.Join(", ", result.NotPublished), clock.Elapsed);
    }
    catch (OperationCanceledException) { logger.LogWarning("Stopped; run again to carry on."); return 2; }
    Stats();
    return 0;
}

async Task<int> VerifyAsync()
{
    var archive = host.Services.GetRequiredService<IArchive>();
    var report = await archive.VerifyAsync(new Progress<int>(n => logger.LogInformation("{Count} files checked", n)), cts.Token);
    logger.LogInformation("Checked {Checked} files: {Corrupt} corrupt, {Missing} missing, {Unrecorded} not in the catalog",
        report.Checked, report.Corrupt.Count, report.MissingBlobs.Count, report.Unrecorded.Count);
    foreach (var p in report.Corrupt.Take(50)) logger.LogError("Corrupt: {Path}", p);
    foreach (var p in report.MissingBlobs.Take(50)) logger.LogError("Missing: {Path}", p);
    foreach (var p in report.Unrecorded.Take(50)) logger.LogWarning("Not in the catalog: {Path}", p);
    return report.Healthy ? 0 : 1;
}

int Stats()
{
    var s = host.Services.GetRequiredService<IArchiveCatalog>().Stats();
    logger.LogInformation("Archive: {Files:N0} files, {Bytes:N1} GB as fetched, {Stored:N1} GB on disk; {Filings:N0} filings ({Complete:N0} complete) from {Companies:N0} filers",
        s.Files, s.Bytes / 1e9, s.StoredBytes / 1e9, s.Filings, s.CompleteFilings, s.Companies);
    return 0;
}

int Usage()
{
    Console.Error.WriteLine("Usage: sec [--tickers A,B] [--limit N] | datasets [--from 2016q1] | verify | stats");
    return 64;
}

static string? Option(string[] args, string name)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

static string WriteRunLog(string root, string job, IEnumerable<string> lines)
{
    // Next to the archive, not in it (the archive holds only catalogued files).
    var dir = Path.Combine(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(root))!, "logs");
    Directory.CreateDirectory(dir);
    var file = Path.Combine(dir, $"archive-{job}-{DateTime.Now:yyyy-MM-dd-HHmm}.txt");
    File.WriteAllLines(file, lines);
    return file;
}

static string RepoRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null && dir.GetFiles("*.slnx").Length == 0) dir = dir.Parent;
    return dir?.FullName ?? Directory.GetCurrentDirectory();
}
