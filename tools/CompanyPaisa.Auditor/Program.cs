// Audits every published SEC annual figure against facts.db (docs/adr/0002-filing-archive-and-audit.md, stage 3). From the repo root:
//   dotnet run --project tools/CompanyPaisa.Auditor -c Release -- run                     all; writes audit.db and data/audit-report.md
//   dotnet run --project tools/CompanyPaisa.Auditor -c Release -- run --tickers AAPL,GS   a few (report to the console only)
//   dotnet run --project tools/CompanyPaisa.Auditor -c Release -- show GS                 each year's verdict and what every reader saw
//   dotnet run --project tools/CompanyPaisa.Auditor -c Release -- publish                 stage 4: the filing's figure where the readers
//                                                      agree and the import differs, into companypaisa.db's filing_figures; then run
//   dotnet run --project tools/CompanyPaisa.Auditor -c Release -- fixture --tickers A,B --out f.json.gz
//                                                      freeze those companies' figures and readings for the golden test
// Offline: reads data/companypaisa.db, facts.db and data/curated/audit-decisions.csv; no HTTP client is registered.

using System.Diagnostics;
using System.Globalization;
using CompanyPaisa.Audit;
using CompanyPaisa.Auditor;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Extraction;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

var repo = RepoRoot();
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = [], ContentRootPath = AppContext.BaseDirectory });
builder.Services.AddOptions<ExtractionOptions>().Bind(builder.Configuration.GetSection(ExtractionOptions.SectionName));
builder.Services.AddSingleton<IFactsStore>(sp => new SqliteFactsStore(sp.GetRequiredService<IOptions<ExtractionOptions>>().Value.FactsDb));
builder.Services.AddAudit(builder.Configuration);
using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Auditor");

return args switch
{
    ["run", .. var rest] => Run(rest),
    ["publish"] => Publish(),
    ["show", var ticker] => Show(ticker),
    ["fixture", "--tickers", var list, "--out", var output] => Fixture(list, output),
    _ => Usage()
};

int Run(string[] rest)
{
    var clock = Stopwatch.StartNew();
    var tickers = rest is ["--tickers", var list] ? list.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase) : null;
    var (companies, version) = Published(tickers, withFilingFigures: true);
    var findings = AuditAll(companies);
    logger.LogInformation("Audited {Companies:N0} companies in {Elapsed:mm\\:ss}: {Summary}", companies.Count, clock.Elapsed,
        string.Join(", ", findings.GroupBy(f => f.Verdict).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count():N0}")));
    if (tickers is not null)
    {
        foreach (var f in findings.Where(f => f.Verdict is not (Verdict.Verified or Verdict.NotCovered)))
            Console.WriteLine($"{f.CompanyId} {f.Measure} {f.FiscalYear}: {f.Verdict} ours {f.Ours:N0} filing {f.Filed:N0} [{string.Join("", f.Support)}] {f.Source?.Concept} {string.Join("; ", f.Causes)}");
        return 0;
    }
    var store = host.Services.GetRequiredService<IAuditStore>();
    var published = findings.Where(f => f.Ours is not null).Select(f => (f.CompanyId, f.Measure, f.FiscalYear)).ToHashSet();
    var vanished = store.LastPublished().Where(kv => !published.Contains(kv.Key))
        .Select(kv => new VanishedYear(kv.Key.CompanyId, kv.Key.Measure, kv.Key.FiscalYear, kv.Value)).ToList();
    var now = DateTimeOffset.UtcNow;
    var run = store.Save(now, version, findings);
    var report = AuditReport.Write(findings, DateOnly.FromDateTime(now.UtcDateTime), version, vanished, SqliteDataStore.ReadFilingFigures(DbPath()).Count);
    var path = Path.Combine(repo, "data", "audit-report.md");
    File.WriteAllText(path, report);
    logger.LogInformation("Run {Run} saved to audit.db; {Vanished} years gone since the last run; report: {Path}", run, vanished.Count, path);
    return 0;
}

int Show(string ticker)
{
    var (companies, _) = Published(new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ticker }, withFilingFigures: true);
    if (companies.Count == 0) { Console.Error.WriteLine($"No published SEC company {ticker}."); return 1; }
    foreach (var f in AuditAll(companies).OrderBy(f => f.Measure).ThenBy(f => f.FiscalYear))
    {
        Console.WriteLine($"{f.Measure,-9} {f.FiscalYear}  {f.Verdict,-11} ours {AuditReport.Money(f.Ours),10}  filing {AuditReport.Money(f.Filed),10} [{string.Join("", f.Support)}]  {string.Join("; ", f.Causes)}{(f.Decision is { } d ? "  " + d : "")}");
        foreach (var e in f.Evidence.Where(e => e.Headline).OrderBy(e => e.Reader).ThenBy(e => e.Filed))
            Console.WriteLine($"      {e.Reader} {e.Form,-6} {e.Filed:yyyy-MM-dd} {(e.OwnYear ? "own " : "comp")} {AuditReport.Money(e.Value),10}  {e.Concept}  {e.Label}");
    }
    return 0;
}

(IReadOnlyList<PublishedCompany> Companies, string Version) Published(ISet<string>? tickers, bool withFilingFigures)
{
    var data = SqliteDataStore.Read(DbPath(), DateTimeOffset.UtcNow, withFilingFigures);
    var all = PublishedFigures.From(data);
    return (tickers is null ? all : all.Where(c => tickers.Contains(c.Ticker) || tickers.Contains(c.CompanyId)).ToList(), data.Metadata.DataVersion);
}

List<Finding> AuditAll(IReadOnlyList<PublishedCompany> companies)
{
    var facts = host.Services.GetRequiredService<IFactsStore>();
    var auditor = host.Services.GetRequiredService<IAuditor>();
    var decisionsFile = Path.Combine(repo, "data", "curated", "audit-decisions.csv");
    var decisions = File.Exists(decisionsFile) ? AuditDecisions.Parse(File.ReadLines(decisionsFile)) : [];
    var byCompany = decisions.ToLookup(d => d.CompanyId, StringComparer.OrdinalIgnoreCase);
    var findings = new List<Finding>();
    foreach (var c in companies)
    {
        var readings = c.Ciks.SelectMany(cik => facts.Readings(cik)).ToList();
        findings.AddRange(auditor.Audit(new AuditCompany(c.CompanyId, c.Currency, c.Ciks, c.Figures, readings, c.Sic), [.. byCompany[c.CompanyId]]));
    }
    return findings;
}

int Fixture(string list, string output)
{
    var tickers = list.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
    var (companies, _) = Published(tickers, withFilingFigures: false);
    var facts = host.Services.GetRequiredService<IFactsStore>();
    var frozen = companies.OrderBy(c => c.CompanyId, StringComparer.Ordinal)
        .Select(c => new AuditCompany(c.CompanyId, c.Currency, c.Ciks, c.Figures, c.Ciks.SelectMany(cik => facts.Readings(cik)).ToList(), c.Sic))
        .ToList();
    using (var file = File.Create(output))
    using (var gz = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionLevel.SmallestSize))
        System.Text.Json.JsonSerializer.Serialize(gz, frozen, AuditFixture.Json);
    logger.LogInformation("Froze {Companies} companies ({Readings:N0} readings) to {Path}; not found: {Missing}", frozen.Count,
        frozen.Sum(c => c.Readings.Count), output, string.Join(",", tickers.Where(t => !companies.Any(c => string.Equals(c.Ticker, t, StringComparison.OrdinalIgnoreCase)))));
    return 0;
}

// Stage 4: judge the importer's own figures (hand corrections applied, no filing figures), replace the filing_figures
// table with the filing's figure wherever the readers agree on it, then audit what the site now shows.
int Publish()
{
    var (companies, _) = Published(null, withFilingFigures: false);
    var figures = FilingFigureSelection.Figures(AuditAll(companies));
    SqliteDataStore.ReplaceFilingFigures(DbPath(), figures);
    logger.LogInformation("Published the filing's figure for {Years:N0} company-years ({Revenue:N0} revenue, {Profit:N0} net income) into {Path}",
        figures.Count, figures.Count(f => f.Revenue is not null), figures.Count(f => f.NetIncome is not null), DbPath());
    return Run([]);
}

string DbPath() => Path.Combine(repo, "data", "companypaisa.db");

int Usage()
{
    Console.Error.WriteLine("usage: run [--tickers A,B] | publish | show TICKER | fixture --tickers A,B --out FILE.json.gz");
    return 1;
}

static string RepoRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "CompanyPaisa.slnx"))) return dir.FullName;
    throw new InvalidOperationException("Run from inside the CompanyPaisa repository.");
}
