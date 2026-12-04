// Runs readers A and B over the filing archive into facts.db (docs/adr/0002-filing-archive-and-audit.md). From the repo root:
//   dotnet run --project tools/CompanyPaisa.Extractor -c Release -- extract                     every SEC company the site publishes
//   dotnet run --project tools/CompanyPaisa.Extractor -c Release -- extract --tickers AAPL,GS   a few
//   dotnet run --project tools/CompanyPaisa.Extractor -c Release -- show AAPL                   what each reader saw, year by year
//   dotnet run --project tools/CompanyPaisa.Extractor -c Release -- datasets                    reader D over the archived SEC data sets
//   dotnet run --project tools/CompanyPaisa.Extractor -c Release -- stats
// Offline: it reads the archive and writes facts.db; no HTTP client is registered. Reader C: tools/edgar/run.ps1 read-archive.

using System.Diagnostics;
using System.Globalization;
using CompanyPaisa.Archive;
using CompanyPaisa.Archiver;
using CompanyPaisa.Extraction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var repo = RepoRoot();
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = [], ContentRootPath = AppContext.BaseDirectory });
builder.Services.AddArchiveStore(builder.Configuration);   // the archive without the SEC source: no network
builder.Services.AddExtraction(builder.Configuration);
using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Extractor");
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); logger.LogWarning("Stopping after the companies in progress…"); };

return args switch
{
    ["extract", .. var rest] => await ExtractAsync(rest),
    ["show", var ticker] => Show(ticker),
    ["datasets"] => await DataSetsAsync(),
    ["stats"] => Stats(),
    _ => Usage()
};

async Task<int> DataSetsAsync()
{
    var clock = Stopwatch.StartNew();
    logger.LogInformation("Reader D: the SEC's Financial Statement Data Sets in the archive");
    try
    {
        var r = await host.Services.GetRequiredService<CompanyPaisa.Extraction.DataSets.IDataSetExtractor>().ExtractAsync(cts.Token);
        logger.LogInformation("Done in {Elapsed:hh\\:mm\\:ss}: {DataSets} quarters, {Filings:N0} filings read, {Readings:N0} readings for {Companies:N0} companies; {Missing:N0} archived filings are in no data set",
            clock.Elapsed, r.DataSets, r.FilingsRead, r.Readings, r.Companies, r.FilingsNotInAnyDataSet);
    }
    catch (OperationCanceledException) { logger.LogWarning("Stopped; nothing was written."); return 2; }
    Stats();
    return 0;
}

async Task<int> ExtractAsync(string[] rest)
{
    var extractor = host.Services.GetRequiredService<IExtractor>();
    var companies = Companies(rest);
    var ciks = companies.GroupBy(c => long.Parse(c.Cik).ToString("D10")).Select(g => (Cik: g.Key, Ids: string.Join(",", g.Select(c => c.CompanyId)))).ToList();
    logger.LogInformation("Extracting {Count} SEC filers with readers A and B", ciks.Count);
    var clock = Stopwatch.StartNew();
    int done = 0, filings = 0, withProblems = 0;
    var problems = new List<string>();
    var counts = new Dictionary<string, int>();
    try
    {
        await Parallel.ForEachAsync(ciks, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = cts.Token }, async (company, ct) =>
        {
            var result = await extractor.ExtractCompanyAsync(company.Cik, ct);
            lock (problems)
            {
                done++;
                filings += result.Filings;
                foreach (var (reader, n) in result.ReadingsByReader) counts[reader] = counts.GetValueOrDefault(reader) + n;
                if (result.Problems.Count > 0) { withProblems++; problems.AddRange(result.Problems.Select(p => $"{company.Ids} (CIK {company.Cik}): {p}")); }
                if (done % 100 == 0 || done == ciks.Count)
                    logger.LogInformation("{Done}/{Total} filers · {Filings} filings · {Readings} · {Elapsed:mm\\:ss}", done, ciks.Count, filings,
                        string.Join(", ", counts.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}: {kv.Value:N0}")), clock.Elapsed);
            }
        });
    }
    catch (OperationCanceledException) { logger.LogWarning("Stopped; run again to carry on (each company is replaced whole)."); }
    foreach (var p in problems.Take(30)) logger.LogWarning("{Problem}", p);
    logger.LogInformation("Done: {Done}/{Total} filers in {Elapsed:hh\\:mm\\:ss}; {Problems} with problems", done, ciks.Count, clock.Elapsed, withProblems);
    Stats();
    return cts.IsCancellationRequested ? 2 : 0;
}

int Show(string ticker)
{
    var ciks = Companies(["--tickers", ticker]);
    if (ciks.Count == 0) { Console.Error.WriteLine($"{ticker} isn't an SEC company in data/companypaisa.db"); return 1; }
    var company = ciks[0];
    // Every CIK the company's figures cite (a new holding company and its predecessor).
    var store = host.Services.GetRequiredService<IFactsStore>();
    var readings = ciks.SelectMany(c => store.Readings(long.Parse(c.Cik).ToString("D10"))).ToList();
    foreach (var measure in readings.GroupBy(r => r.Measure))
    {
        Console.WriteLine($"\n{company.CompanyId} {measure.Key} (headlines; the newest filing that reports each year first)");
        foreach (var year in measure.Where(r => r.Headline).GroupBy(r => r.End).OrderByDescending(g => g.Key))
        {
            var cells = year.GroupBy(r => r.Reader).OrderBy(g => g.Key).Select(g =>
            {
                var newest = g.MaxBy(r => r.Filed)!;
                return $"{g.Key} {Money(newest.Value)} {newest.Concept}{(g.Select(r => r.Value).Distinct().Count() > 1 ? " (restated)" : "")}";
            });
            Console.WriteLine($"  {year.Key:yyyy-MM-dd}  {string.Join("  |  ", cells)}");
        }
    }
    return 0;
}

int Stats()
{
    var s = host.Services.GetRequiredService<IFactsStore>().Stats();
    logger.LogInformation("facts.db: {Readings:N0} readings ({ByReader}) for {Companies:N0} companies from {Filings:N0} filings",
        s.Readings, string.Join(", ", s.ByReader.Select(kv => $"{kv.Key}: {kv.Value:N0}")), s.Companies, s.Filings);
    return 0;
}

List<SecCompany> Companies(string[] rest)
{
    var companies = PublishedSecCompanies.Read(Path.Combine(repo, "data", "companypaisa.db")).ToList();
    if (Option(rest, "--tickers") is { } tickers)
    {
        var only = tickers.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
        companies = companies.Where(c => only.Contains(c.CompanyId)).ToList();
    }
    if (Option(rest, "--limit") is { } limit) companies = companies.Take(int.Parse(limit, CultureInfo.InvariantCulture)).ToList();
    return companies;
}

static string Money(decimal v) => Math.Abs(v) >= 1_000_000 ? $"{v / 1_000_000m:N1}M" : v.ToString("N0", CultureInfo.InvariantCulture);

int Usage()
{
    Console.Error.WriteLine("Usage: extract [--tickers A,B] [--limit N] | datasets | show TICKER | stats");
    return 64;
}

static string? Option(string[] args, string name)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

static string RepoRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null && dir.GetFiles("*.slnx").Length == 0) dir = dir.Parent;
    return dir?.FullName ?? Directory.GetCurrentDirectory();
}
