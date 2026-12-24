// Builds the website's database (data/companypaisa.db) from companies' official filings — offline, never inside the website.
// Usage (from the repo root):  dotnet run --project tools/CompanyPaisa.Importer -- --all   (see "Markets" below)
// Settings: tools/CompanyPaisa.Importer/appsettings.json ("Importer" section). Downloads are cached in data/cache.

using CompanyPaisa.Importer;
using CompanyPaisa.Importer.Compensation;
using CompanyPaisa.Importer.Financials;
using CompanyPaisa.Importer.Geo;
using CompanyPaisa.Importer.Publishing;
using CompanyPaisa.Importer.Sec;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });
// Personal settings (the SEC contact email) live in appsettings.Local.json, which git ignores.
// Environment variable alternative: Importer__Sec__UserAgent="CompanyPaisa you@example.com"
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true);
builder.Configuration.AddEnvironmentVariables();
builder.Services.AddOptions<ImporterOptions>().Bind(builder.Configuration.GetSection(ImporterOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddSingleton<RepoPaths>();
builder.Services.AddSingleton<ISecClient, SecClient>();
builder.Services.AddSingleton<IEdgarService, EdgarService>();
builder.Services.AddSingleton<IFinancialsExtractor, XbrlFinancialsExtractor>();
builder.Services.AddSingleton<ICompensationParser, SummaryCompensationTableParser>();
builder.Services.AddSingleton<IZipGeocoder, ZipGeocoder>();
builder.Services.AddSingleton<NewHireReader>();
builder.Services.AddSingleton<DailySecFeed>();
builder.Services.AddSingleton<ImportPipeline>();
builder.Services.AddSingleton<CompanyPaisa.Importer.Uk.UkImportPipeline>();
builder.Services.AddSingleton<CompanyPaisa.Importer.Eu.EuImportPipeline>();
builder.Services.AddSingleton<CompanyPaisa.Importer.Pk.PkImportPipeline>();
builder.Services.AddSingleton<CompanyPaisa.Importer.Anz.AnzImportPipeline>();
builder.Services.AddSingleton<CompanyPaisa.Importer.Enrichment.EnrichmentRun>();
builder.Services.AddSingleton<CompanyPaisa.Importer.Salaries.SalaryRun>();
builder.Services.AddSingleton<CompanyPaisa.Importer.Postings.PostingRun>();
builder.Services.AddSingleton<CompanyPaisa.Importer.Publishing.DataPublisher>();
builder.Services.AddSingleton<CompanyPaisa.Importer.Publishing.LegacyWorkbookMigration>();
builder.Services.AddSingleton<CompanyPaisa.Importer.Validation.ValidationRun>();
// The markets, in the order --all runs them.
builder.Services.AddSingleton<IMarketImporter>(sp => sp.GetRequiredService<ImportPipeline>());
builder.Services.AddSingleton<IMarketImporter>(sp => sp.GetRequiredService<CompanyPaisa.Importer.Uk.UkImportPipeline>());
builder.Services.AddSingleton<IMarketImporter>(sp => sp.GetRequiredService<CompanyPaisa.Importer.Eu.EuImportPipeline>());
builder.Services.AddSingleton<IMarketImporter>(sp => sp.GetRequiredService<CompanyPaisa.Importer.Pk.PkImportPipeline>());
builder.Services.AddSingleton<IMarketImporter>(sp => sp.GetRequiredService<CompanyPaisa.Importer.Anz.AnzImportPipeline>());
builder.Services.AddSingleton<MarketRunner>();

using var host = builder.Build();

// Diagnostics for one annual report: -- --debug-uk-pay <report xhtml url>
if (args is ["--debug-uk-pay", var reportUrl])
{
    var html = await new HttpClient { Timeout = TimeSpan.FromMinutes(5), DefaultRequestHeaders = { { "User-Agent", "CompanyPaisa" } } }.GetStringAsync(reportUrl);
    foreach (var line in CompanyPaisa.Importer.Uk.RemunerationParser.Describe(html).Take(400)) Console.WriteLine(line);
    var parsed = CompanyPaisa.Importer.Uk.RemunerationParser.Parse(html);
    foreach (var r in parsed.Rows)
        Console.WriteLine($"{r.Name} | {r.Year} | salary {r.Salary:N0} bonus {r.Bonus:N0} long-term {r.LongTerm:N0} other {r.Other:N0} total {r.Total:N0} {parsed.Currency} {(r.Verified ? "✓" : "✗")}");
    foreach (var w in parsed.Warnings) Console.WriteLine("warning: " + w);
    return 0;
}
// Diagnostics for new-hire packages (8-K Item 5.02): -- --debug-new-hires <filing url>
if (args is ["--debug-new-hires", var hireUrl])
{
    var html = await host.Services.GetRequiredService<ISecClient>().GetStringAsync(hireUrl, CachePolicy.Immutable) ?? "";
    Console.WriteLine(NewHireParser.Item502(NewHireParser.PlainText(html)) ?? "(no Item 5.02)");
    Console.WriteLine();
    foreach (var h in NewHireParser.Parse(html))
        Console.WriteLine($"{h.Name} | {h.Title} | starts {h.StartsOn} | total {h.Total:N0} | " + string.Join("; ", h.Parts.Select(p => $"{p.Label} {p.Amount:N0}")));
    return 0;
}
// Try the new-hire reader on the officer-change 8-Ks of N companies from the database: -- --scan-new-hires <N> [months]
if (args is ["--scan-new-hires", var count, .. var rest])
{
    var edgar = host.Services.GetRequiredService<IEdgarService>();
    var paths = host.Services.GetRequiredService<RepoPaths>();
    var months = rest.Length > 0 ? int.Parse(rest[0]) : 18;
    var since = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-months));
    var data = CompanyPaisa.Data.Sqlite.SqliteDataStore.Read(paths.Resolve("data/companypaisa.db"), DateTimeOffset.UtcNow);
    // A number = an evenly spread sample of that many US companies (the same each run); otherwise a list of tickers.
    var all = data.Companies.Where(c => !c.Ticker.Contains('.')).Select(c => c.Ticker).Order(StringComparer.Ordinal).ToList();
    var tickers = int.TryParse(count, out var n)
        ? all.Where((_, i) => i % Math.Max(1, all.Count / n) == 0).Take(n).ToList()
        : count.Split(',').ToList();
    int filings = 0, withHires = 0;
    foreach (var ticker in tickers)
    {
        if (await edgar.FindCikByTickerAsync(ticker, CancellationToken.None) is not { } cik) continue;
        var sec = await edgar.GetCompanyAsync(cik, since, CancellationToken.None);
        foreach (var f in sec?.Filings.Where(f => f.Form == "8-K" && f.Items.Contains("5.02") && f.FilingDate >= since) ?? [])
        {
            filings++;
            var html = await edgar.GetDocumentAsync(f.Url(cik), CancellationToken.None) ?? "";
            var hires = NewHireParser.Parse(html, f.FilingDate);
            if (hires.Count > 0) withHires++;
            foreach (var h in hires)
                Console.WriteLine($"{ticker} {f.FilingDate} | {h.Name} | {h.Title} | starts {h.StartsOn} | total {h.Total:N0} | " + string.Join("; ", h.Parts.Select(p => $"{p.Label} {p.Amount:N0}")) + $" | {f.Url(cik)}");
        }
    }
    Console.WriteLine($"{tickers.Count} companies, {filings} officer-change 8-Ks, {withHires} with a package read.");
    return 0;
}
// Where appointed officers came from, read again from the announcements already in the cache: -- --hire-origins [--dry-run]
if (args.Contains("--hire-origins"))
{
    var edgar = host.Services.GetRequiredService<IEdgarService>();
    var path = host.Services.GetRequiredService<RepoPaths>().Resolve(host.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<ImporterOptions>>().Value.Output.DatabasePath);
    if (!args.Contains("--dry-run")) CompanyPaisa.Data.Sqlite.SqliteDataStore.Upgrade(path);
    var data = CompanyPaisa.Data.Sqlite.SqliteDataStore.Read(path, DateTimeOffset.UtcNow);
    var names = data.Companies.ToDictionary(c => c.CompanyId, c => c.Name, StringComparer.OrdinalIgnoreCase);
    var read = new List<CompanyPaisa.Core.Domain.NewExecutive>();
    foreach (var e in data.Appointments)
    {
        var html = e.SourceFiling is null ? null : await edgar.GetDocumentAsync(e.SourceFiling, CancellationToken.None);
        read.Add(html is null ? e : NewHireReader.WithBackground(e, html, names[e.CompanyId]));   // couldn't be read: keep what we had
    }
    if (args.Contains("--dry-run"))
        foreach (var e in read) Console.WriteLine($"{e.Origin}\t{e.CompanyId}\t{names[e.CompanyId]}\t{e.Name}\t{e.Title}\t{e.PreviousEmployer}\t{e.Background}");
    else CompanyPaisa.Data.Sqlite.SqliteDataStore.ReplaceNewExecutives(path, ImportPipeline.Market, read);
    Console.WriteLine($"{read.Count} appointments: " + string.Join(", ", read.GroupBy(e => e.Origin).OrderBy(g => g.Key).Select(g => $"{g.Count()} {g.Key}")));
    return 0;
}
// When people joined, read from the proxies in the cache (needed before a stay can be called short): -- --joining-dates [--dry-run]
if (args.Contains("--joining-dates"))
{
    var path = host.Services.GetRequiredService<RepoPaths>().Resolve(host.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<ImporterOptions>>().Value.Output.DatabasePath);
    if (!args.Contains("--dry-run")) CompanyPaisa.Data.Sqlite.SqliteDataStore.Upgrade(path);
    var before = CompanyPaisa.Data.Sqlite.SqliteDataStore.Read(path, DateTimeOffset.UtcNow);
    var joined = await JoiningDates.ReadAsync(before, host.Services.GetRequiredService<IEdgarService>(), CancellationToken.None);
    if (args.Contains("--dry-run"))
        foreach (var j in joined) Console.WriteLine($"{j.CompanyId}\t{j.PersonId}\t{j.Year}\t{j.On:yyyy-MM-dd}\t{j.Evidence}");
    else if (joined.Count < before.JoiningDates.Count / 2)
    {
        // Filings that can't be read would otherwise empty the Executive moves page without a word.
        Console.Error.WriteLine($"Only {joined.Count} joining dates found, {before.JoiningDates.Count} on record: left as they were.");
        return 1;
    }
    else CompanyPaisa.Data.Sqlite.SqliteDataStore.ReplaceJoiningDates(path, joined);
    Console.WriteLine($"{joined.Count} joining dates.");
    return 0;
}
// Officer appointments only, for the SEC companies already in the database (quicker than a full import): -- --new-hires
if (args.Contains("--new-hires"))
{
    var edgar = host.Services.GetRequiredService<IEdgarService>();
    var reader = host.Services.GetRequiredService<NewHireReader>();
    var path = host.Services.GetRequiredService<RepoPaths>().Resolve(host.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<ImporterOptions>>().Value.Output.DatabasePath);
    var data = CompanyPaisa.Data.Sqlite.SqliteDataStore.Read(path, DateTimeOffset.UtcNow);
    var since = DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(-host.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<ImporterOptions>>().Value.NewHires.Months);
    var peopleByCompany = data.Pay.GroupBy(p => p.CompanyId, StringComparer.OrdinalIgnoreCase)
        .ToDictionary(g => g.Key, g => (IReadOnlyDictionary<string, string>)g.GroupBy(p => ImportPipeline.PersonId(p.ExecutiveName)).ToDictionary(x => x.Key, x => x.First().PersonId), StringComparer.OrdinalIgnoreCase);
    var found = new List<CompanyPaisa.Core.Domain.NewExecutive>();
    var secCompanies = data.Companies.Where(c => !c.Ticker.Contains('.')).ToList();
    var done = 0;
    foreach (var company in secCompanies)
    {
        if (++done % 250 == 0) Console.WriteLine($"{done}/{secCompanies.Count} companies, {found.Count} appointments so far");
        var cik = company.CompanyId.Length == 10 && long.TryParse(company.CompanyId, out var id) ? id : await edgar.FindCikByTickerAsync(company.Ticker, CancellationToken.None);
        if (cik is null) continue;
        var sec = await edgar.GetCompanyAsync(cik.Value, since, CancellationToken.None);
        if (sec is null) continue;
        found.AddRange(await reader.ReadAsync(sec, company.CompanyId, peopleByCompany.GetValueOrDefault(company.CompanyId) ?? new Dictionary<string, string>(), CancellationToken.None));
    }
    var linked = NewHireReader.LinkByUniqueName(found, data.People.Select(p => p.PersonId));
    CompanyPaisa.Data.Sqlite.SqliteDataStore.ReplaceNewExecutives(path, ImportPipeline.Market, linked);
    Console.WriteLine($"{linked.Count} appointments at {linked.Select(x => x.CompanyId).Distinct().Count()} companies ({linked.Count(x => x.PersonId is not null)} linked to a person) → {path}");
    return 0;
}
// Pakistan: the text of a results PDF as the reader sees it: -- --debug-pk-pdf <pdf url>
if (args is ["--debug-pk-pdf", var pdfUrl])
{
    Console.OutputEncoding = System.Text.Encoding.UTF8;
    using var http = new HttpClient { DefaultRequestHeaders = { { "User-Agent", "CompanyPaisa" } } };
    var bytes = File.Exists(pdfUrl) ? File.ReadAllBytes(pdfUrl) : await http.GetByteArrayAsync(pdfUrl);
    foreach (var line in CompanyPaisa.Importer.Pk.PdfLines.Describe(bytes)) Console.WriteLine(line);
    return 0;
}
// Pakistan: what the rules read from annual reports: -- --debug-pk-report <pdf url, .pdf or .txt from --debug-pk-pdf> [more…]
if (args is ["--debug-pk-report", .. var reports])
{
    Console.OutputEncoding = System.Text.Encoding.UTF8;
    using var http = new HttpClient { DefaultRequestHeaders = { { "User-Agent", "CompanyPaisa" } } };
    foreach (var source in reports)
    {
        IReadOnlyList<CompanyPaisa.Importer.Pk.PdfTextLine> lines = source.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
            ? File.ReadAllLines(source).Select(l => CompanyPaisa.Importer.Pk.PdfTextLine.Plain(System.Text.RegularExpressions.Regex.Replace(l, @"^\s*\d+: ", ""))).ToList()
            : source.EndsWith(".lines.gz", StringComparison.OrdinalIgnoreCase)   // the importer's cache (data/cache/pk/reports)
            ? new StreamReader(new System.IO.Compression.GZipStream(File.OpenRead(source), System.IO.Compression.CompressionMode.Decompress))
                .ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => CompanyPaisa.Importer.Pk.PdfTextLine.Deserialise(l.TrimEnd('\r'))).ToList()
            : CompanyPaisa.Importer.Pk.PdfLines.Read(File.Exists(source) ? File.ReadAllBytes(source) : await http.GetByteArrayAsync(source));
        var report = CompanyPaisa.Importer.Pk.AnnualReportReader.Read(lines);
        Console.WriteLine($"== {Path.GetFileName(source)} ({lines.Count} lines)");
        foreach (var s in report.Statements)
            Console.WriteLine($"   {(s.Consolidated ? "group  " : "company")} FY{s.FiscalYear} ends {s.PeriodEnd} | revenue {s.Revenue:N0} ({s.PriorRevenue:N0}) \"{s.RevenueLine}\" | profit {s.NetIncome:N0} ({s.PriorNetIncome:N0}) | eps {s.Eps} ({s.PriorEps}) | line {s.Line}");
        if (report.CeoPay is { } p) Console.WriteLine($"   CEO FY{p.FiscalYear}: {p.Total:N0} (salary {p.Salary:N0}, bonus {p.Bonus:N0}) line {p.Line}");
        if (report.HeadOffice is { } office) Console.WriteLine($"   head office: {office}");
        foreach (var w in report.Warnings) Console.WriteLine("   warning: " + w);
    }
    return 0;
}
// Australia / New Zealand: the report links found on company websites: -- --debug-anz-find <website> [more…]
if (args is ["--debug-anz-find", .. var sites])
{
    Console.OutputEncoding = System.Text.Encoding.UTF8;
    using var http = new HttpClient(new HttpClientHandler { AutomaticDecompression = System.Net.DecompressionMethods.All }) { Timeout = TimeSpan.FromSeconds(30) };
    var finder = new CompanyPaisa.Importer.Anz.ReportFinder(http, trace: Environment.GetEnvironmentVariable("ANZ_TRACE") is null ? null : Console.WriteLine);
    foreach (var site in sites)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var links = await finder.FindAsync(site, CancellationToken.None);
        Console.WriteLine($"== {site}: {links.Count} report links ({watch.Elapsed.TotalSeconds:0}s)");
        foreach (var l in links.Take(5)) Console.WriteLine($"   {l.Year} [{l.Score}] {l.Text} → {l.Url}");
    }
    return 0;
}
// Australia / New Zealand: what the rules read from reports: -- --debug-anz-report <pdf url | .pdf | .lines.gz> [more…]
if (args is ["--debug-anz-report", .. var anzReports])
{
    Console.OutputEncoding = System.Text.Encoding.UTF8;
    using var http = new HttpClient { DefaultRequestHeaders = { { "User-Agent", CompanyPaisa.Importer.Anz.ReportFinder.UserAgent } }, Timeout = TimeSpan.FromMinutes(3) };
    foreach (var source in anzReports)
    {
        IReadOnlyList<CompanyPaisa.Importer.Pk.PdfTextLine> lines = source.EndsWith(".lines.gz", StringComparison.OrdinalIgnoreCase)
            ? new StreamReader(new System.IO.Compression.GZipStream(File.OpenRead(source), System.IO.Compression.CompressionMode.Decompress))
                .ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => CompanyPaisa.Importer.Pk.PdfTextLine.Deserialise(l.TrimEnd('\r'))).ToList()
            : CompanyPaisa.Importer.Pk.PdfLines.Read(File.Exists(source) ? File.ReadAllBytes(source) : await http.GetByteArrayAsync(source));
        var r = CompanyPaisa.Importer.Anz.ResultsReader.Read(lines, "AUD");
        Console.WriteLine(r is null
            ? $"== {Path.GetFileName(source)} ({lines.Count} lines): nothing read"
            : $"== {Path.GetFileName(source)}: FY{r.FiscalYear} ends {r.PeriodEnd} {r.Currency} | revenue {r.Revenue:N0} ({r.PriorRevenue:N0}) \"{r.RevenueLine}\" | profit {r.NetIncome:N0} ({r.PriorNetIncome:N0}) | {r.Source} line {r.Line}");
    }
    return 0;
}
// Websites, careers pages, street positions and exact US exchanges for every company in the database: -- --enrich [websites] [careers] [geocode] [exchanges]
if (args is ["--enrich", .. var steps])
{
    using var enrichCts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; enrichCts.Cancel(); };
    return await host.Services.GetRequiredService<CompanyPaisa.Importer.Enrichment.EnrichmentRun>().RunAsync(steps, enrichCts.Token);
}
// Salaries by job title from the pay ranges in companies' job ads: -- --postings [find] [fetch] [feed] [history]
if (args is ["--postings", .. var postingSteps])
{
    using var postingCts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; postingCts.Cancel(); };
    return await host.Services.GetRequiredService<CompanyPaisa.Importer.Postings.PostingRun>().RunAsync(postingSteps, postingCts.Token);
}
// Salaries by job title from the Department of Labor's H-1B wage filings: -- --salaries
if (args.Contains("--salaries"))
{
    using var salaryCts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; salaryCts.Cancel(); };
    return await host.Services.GetRequiredService<CompanyPaisa.Importer.Salaries.SalaryRun>().RunAsync(salaryCts.Token);
}
// One-off: copy the pre-SQLite workbooks into the database: -- --migrate-xlsx
if (args.Contains("--migrate-xlsx"))
    return host.Services.GetRequiredService<CompanyPaisa.Importer.Publishing.LegacyWorkbookMigration>().Run();
// Figures set by hand after review, copied into the database: -- --corrections  (data/curated/financial-corrections.csv)
if (args.Contains("--corrections"))
{
    host.Services.GetRequiredService<CompanyPaisa.Importer.Publishing.DataPublisher>().PublishCorrections();
    return 0;
}
// Daily incremental SEC refresh from EDGAR's daily master index: -- --daily-sec [--days 3] [--dry-run]
if (args.Contains("--daily-sec"))
{
    var daysIdx = Array.IndexOf(args, "--days");
    var days = daysIdx >= 0 && daysIdx + 1 < args.Length && int.TryParse(args[daysIdx + 1], out var d) ? d : 3;
    using var dailyCts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; dailyCts.Cancel(); };
    return await host.Services.GetRequiredService<DailySecFeed>().RunAsync(days, args.Contains("--dry-run"), dailyCts.Token);
}
// Data-quality checks over the published database: -- --validate [--strict]  (report: data/validation-report.md)
if (args.Contains("--validate"))
    return await host.Services.GetRequiredService<CompanyPaisa.Importer.Validation.ValidationRun>().RunAsync(args.Contains("--strict"), CancellationToken.None);
// Diagnostics: dotnet run --project tools/CompanyPaisa.Importer -- --debug-proxy <filing url>
if (args is ["--debug-proxy", var url])
{
    var html = await host.Services.GetRequiredService<ISecClient>().GetStringAsync(url, CachePolicy.Immutable) ?? "";
    foreach (var line in SummaryCompensationTableParser.Describe(html)) Console.WriteLine(line);
    foreach (var row in new SummaryCompensationTableParser().Parse(html).Rows)
        Console.WriteLine($"{row.Name} | {row.Title} | {row.Year} | sal {row.Salary:N0} bonus {row.Bonus:N0} stock {row.StockAwards:N0} other {row.Other:N0} total {row.Total:N0} {(row.ComponentsVerified ? "✓" : "✗")}");
    return 0;
}
// Markets (each publishes its own rows into data/companypaisa.db):
//   -- --list-markets            what's available
//   -- --market sec [--market uk] one or more by id      (--uk, --eu, --pk and --anz work too; no arguments = --market sec)
//   -- --all [--strict]           every market, then the data-quality checks (what the monthly job runs)
//   add --refresh-lists to re-read curated company lists (e.g. the FTSE constituents)
var runner = host.Services.GetRequiredService<MarketRunner>();
if (args.Contains("--list-markets"))
{
    foreach (var m in runner.Markets) Console.WriteLine($"{m.Market,-6} {m.Description}");
    return 0;
}
var marketIds = args.Select((a, i) => a == "--market" && i + 1 < args.Length ? args[i + 1] : null).OfType<string>()
    .Concat(args.Contains("--uk") ? ["uk"] : []).Concat(args.Contains("--eu") ? ["eu"] : []).Concat(args.Contains("--pk") ? ["pk"] : []).Concat(args.Contains("--anz") ? ["anz"] : []).ToList();
var runAll = args.Contains("--all");
if (!runAll && marketIds.Count == 0 && args.Any(a => a.StartsWith("--", StringComparison.Ordinal) && a is not ("--refresh-lists" or "--refresh-uk-list" or "--strict")))
{
    Console.Error.WriteLine($"Unknown option. Try --list-markets, --market <id>, --all, --validate, --migrate-xlsx. ({string.Join(' ', args)})");
    return 2;
}
if (!runAll && marketIds.Count == 0) marketIds.Add(ImportPipeline.Market);

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
return await runner.RunAsync(runAll ? [] : marketIds, args.Contains("--refresh-lists") || args.Contains("--refresh-uk-list"), args.Contains("--strict"), cts.Token);
