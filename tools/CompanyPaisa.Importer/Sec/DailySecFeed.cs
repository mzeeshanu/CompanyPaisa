using System.Globalization;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Importer.Compensation;
using CompanyPaisa.Importer.Financials;
using CompanyPaisa.Importer.Publishing;
using CompanyPaisa.Importer.Validation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Importer.Sec;

/// <summary>
/// Daily incremental SEC refresh (CP-81): reads EDGAR's daily master index for the last N days, re-fetches
/// submissions/companyfacts/proxies only for our published companies that filed a watched form (10-K, 10-Q, 20-F,
/// 40-F, DEF 14A), atomically updates only those companies in <c>companypaisa.db</c>, and runs strict validation.
/// </summary>
public sealed class DailySecFeed(
    ISecClient client,
    IEdgarService edgar,
    IFinancialsExtractor financials,
    ImportPipeline pipeline,
    NewHireReader newHires,
    DataPublisher publisher,
    ValidationRun validation,
    IOptions<ImporterOptions> options,
    RepoPaths paths,
    ILogger<DailySecFeed> logger)
{
    public async Task<int> RunAsync(int lookbackDays, bool dryRun, CancellationToken ct)
    {
        lookbackDays = Math.Clamp(lookbackDays, 1, 14);
        var o = options.Value;
        var database = publisher.DatabasePath;
        if (!File.Exists(database))
        {
            logger.LogError("Database not found at {Path}; run a full --market sec import first.", database);
            return 1;
        }

        // 1. Map every published SEC company's CIK -> CompanyId.
        var knownCiks = SqliteDataStore.ReadMarketCiks(database, ImportPipeline.Market);
        logger.LogInformation("Daily SEC feed: {Count} published SEC companies indexed; scanning last {Days} day(s) of EDGAR daily indexes",
            knownCiks.Count, lookbackDays);

        // 2. Fetch master.YYYYMMDD.idx for each day in the lookback window (weekends/holidays return 404 and are skipped).
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var matchedByCik = new Dictionary<long, HashSet<string>>();
        var daysFound = 0;
        for (var i = 0; i < lookbackDays; i++)
        {
            var day = today.AddDays(-i);
            var url = DailyIndexParser.DailyIndexUrl(day);
            var policy = i <= 1 ? CachePolicy.NoStore : CachePolicy.Immutable;
            var content = await client.GetStringAsync(url, policy, ct);
            if (content is null) continue;
            daysFound++;
            foreach (var entry in DailyIndexParser.Parse(content))
            {
                if (!knownCiks.ContainsKey(entry.Cik)) continue;
                if (!matchedByCik.TryGetValue(entry.Cik, out var forms))
                    matchedByCik[entry.Cik] = forms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                forms.Add(entry.Form);
            }
        }

        if (daysFound == 0)
        {
            logger.LogInformation("No EDGAR daily index files published in the last {Days} day(s) (weekend/holiday). Nothing to update.", lookbackDays);
            return 0;
        }
        if (matchedByCik.Count == 0)
        {
            logger.LogInformation("Scanned {Days} daily index(es); 0 published SEC companies filed a watched form. Nothing to update.", daysFound);
            return 0;
        }

        logger.LogInformation("Found {Count} published SEC company(ies) with new filings across {Days} daily index(es)",
            matchedByCik.Count, daysFound);

        // 3. Re-extract each affected company using the existing extractors & published-year guards.
        var before = SqliteDataStore.Read(database, DateTimeOffset.UtcNow);
        var existingCompanies = before.Companies.ToDictionary(c => c.CompanyId, StringComparer.OrdinalIgnoreCase);
        var publishedPeriods = before.Financials.ToLookup(p => p.CompanyId, StringComparer.OrdinalIgnoreCase);
        var existingPayCounts = before.Pay.GroupBy(p => p.CompanyId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
        var existingPeopleIds = before.People.Select(p => p.PersonId).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var statements = EdgarCrossCheck.Load(paths.Resolve(ValidationRun.EdgarCacheDir))
            .Where(r => r.Cik > 0 && r.ToStatement() is not null)
            .GroupBy(r => r.Cik).ToDictionary(g => g.Key, g => g.MaxBy(r => r.Filed)!.ToStatement()!);

        var historyStart = new DateOnly(DateTime.UtcNow.Year - o.History.Years - 1, 1, 1);

        var updatedCompanies = new List<Company>();
        var updatedFinancials = new List<FinancialPeriod>();
        var updatedPay = new List<ExecutiveCompensation>();
        var updatedPeople = new Dictionary<string, Person>(StringComparer.OrdinalIgnoreCase);
        var updatedAppointments = new List<NewExecutive>();
        var updatedWorkerPay = new List<WorkerPay>();
        var changes = new List<string>();
        var skipped = 0;

        foreach (var (cik, forms) in matchedByCik.OrderBy(kv => knownCiks[kv.Key], StringComparer.OrdinalIgnoreCase))
        {
            ct.ThrowIfCancellationRequested();
            var ticker = knownCiks[cik];
            if (!existingCompanies.TryGetValue(ticker, out var existing)) { skipped++; continue; }

            var sec = await edgar.GetCompanyAsync(cik, historyStart, ct, refresh: true);
            if (sec is null) { logger.LogWarning("{Ticker}: could not refresh submissions (CIK {Cik}); skipping", ticker, cik); skipped++; continue; }

            var facts = await edgar.GetCompanyFactsAsync(cik, ct, refresh: true);
            var statement = statements.GetValueOrDefault(cik);
            var fin = facts is null ? null : financials.Extract(ticker, cik, facts, o.History.Years, statement);
            var predecessor = o.Sec.Predecessors.TryGetValue(cik, out var oldCik) ? oldCik : (long?)null;
            if (predecessor is { } pc && await edgar.GetCompanyFactsAsync(pc, ct) is { } oldFacts)
                fin = PredecessorFiler.Merge(fin, financials.Extract(ticker, pc, oldFacts, o.History.Years, statements.GetValueOrDefault(pc)), pc, o.History.Years);
            if (fin is { Periods.Count: > 0 })
                fin = PublishedYears.Keep(fin, cik, o.History.Years, publishedPeriods[ticker].ToList(), existing.Currency, statement);
            if (fin is { Periods.Count: > 0 })
                fin = StatementYears.AddNewest(fin, cik, o.History.Years, statement);

            if (fin is null || fin.Periods.Count == 0)
            {
                logger.LogWarning("{Ticker}: refreshed facts produced 0 financial periods; keeping previous data", ticker);
                skipped++;
                continue;
            }

            var payResult = await pipeline.ReadExecutivePayAsync(sec, ticker, historyStart.Year + 1, ct);
            if (payResult.Rows.Count == 0 && predecessor is { } payCik && await edgar.GetCompanyAsync(payCik, historyStart, ct) is { } oldSec)
                payResult = await pipeline.ReadExecutivePayAsync(oldSec, ticker, historyStart.Year + 1, ct);

            var ids = new Dictionary<string, string>();
            if (payResult.Rows.Count > 0)
            {
                var insiders = await edgar.GetInsidersAsync(cik, ct);
                foreach (var name in payResult.Rows.Select(p => p.Name).DistinctBy(ImportPipeline.PersonId))
                {
                    var match = InsiderMatcher.Match(name, insiders);
                    ids[ImportPipeline.PersonId(name)] = match is null
                        ? $"{ImportPipeline.PersonId(name)}-{ticker.ToLowerInvariant()}"
                        : $"{ImportPipeline.PersonId(name)}-{match.Cik}";
                }
            }

            foreach (var row in payResult.Rows)
            {
                var personId = ids[ImportPipeline.PersonId(row.Name)];
                updatedPeople.TryAdd(personId, new Person { PersonId = personId, Name = row.Name });
                updatedPay.Add(new ExecutiveCompensation
                {
                    CompanyId = ticker, PersonId = personId, ExecutiveName = row.Name, Title = row.Title, Year = row.Year,
                    Salary = row.Salary, Bonus = row.Bonus, StockAwards = row.StockAwards, Other = row.Other, Total = row.Total,
                    SourceFiling = row.Source
                });
            }

            var companyAppointments = await newHires.ReadAsync(sec, ticker, ids, ct);
            updatedAppointments.AddRange(companyAppointments);
            updatedWorkerPay.AddRange(payResult.Ratios.Select(r => new WorkerPay
            {
                CompanyId = ticker, Year = r.Year, MedianEmployeePay = r.Ratio.MedianEmployeePay, CeoPay = r.Ratio.CeoPay,
                Ratio = r.Ratio.Ratio, SourceFiling = r.Source
            }));

            var refreshedCompany = existing with
            {
                FiscalYearEnd = FiscalYears.YearEnd(sec.FiscalYearEnd, fin.LatestYearEnd),
                AsOfDate = fin.LatestPeriodEnd,
                Currency = fin.Currency,
                PayCurrency = payResult.Rows.Count > 0 && fin.Currency != "USD" ? "USD" : null
            };
            updatedCompanies.Add(refreshedCompany);
            updatedFinancials.AddRange(fin.Periods.Select(p => p with { CompanyId = ticker }));

            var oldPeriods = publishedPeriods[ticker].Count();
            var oldPay = existingPayCounts.GetValueOrDefault(ticker);
            var summary = string.Create(CultureInfo.InvariantCulture,
                $"{ticker} [{string.Join(", ", forms.Order(StringComparer.Ordinal))}]: periods {oldPeriods}->{fin.Periods.Count}, pay {oldPay}->{payResult.Rows.Count}, as_of {existing.AsOfDate:yyyy-MM-dd}->{refreshedCompany.AsOfDate:yyyy-MM-dd}");
            changes.Add(summary);
            logger.LogInformation("Updated {Summary}", summary);
        }

        if (updatedCompanies.Count == 0)
        {
            logger.LogInformation("No companies produced updated figures ({Skipped} skipped).", skipped);
            return 0;
        }

        if (dryRun)
        {
            logger.LogInformation("Dry-run complete: would update {Count} company(ies) ({Requests} network requests).",
                updatedCompanies.Count, client.NetworkRequests);
            return 0;
        }

        // 4. Atomic company-scoped publish + hand corrections + strict validation.
        var allPeopleIds = existingPeopleIds.Union(updatedPeople.Keys, StringComparer.OrdinalIgnoreCase).ToList();
        var linkedAppointments = NewHireReader.LinkByUniqueName(updatedAppointments, allPeopleIds);
        var now = DateTime.UtcNow;
        var metaUpdates = new Dictionary<string, string>
        {
            ["data_version"] = $"{ImportPipeline.Market}-{now:yyyy.MM.dd}",
            ["as_of_date"] = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };

        SqliteDataStore.UpdateMarketCompanies(
            database,
            ImportPipeline.Market,
            updatedCompanies,
            updatedFinancials,
            updatedPay,
            updatedPeople.Values.ToList(),
            linkedAppointments,
            updatedWorkerPay,
            metaUpdates);
        publisher.PublishCorrections();

        var validationExit = await validation.RunAsync(strict: true, ct);
        logger.LogInformation(
            "Daily SEC feed finished: {Updated} updated, {Skipped} skipped, {Requests} network requests, validation={Validation}",
            updatedCompanies.Count, skipped, client.NetworkRequests, validationExit == 0 ? "PASS" : "FAIL");
        return validationExit;
    }
}
