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
/// 40-F, DEF 14A) and updates only those companies. The update is made and strictly validated on a copy, which replaces
/// <c>companypaisa.db</c> only when every check passes and something changed (CP-147).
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
        var o = options.Value;
        var database = publisher.DatabasePath;
        if (!File.Exists(database))
        {
            logger.LogError("Database not found at {Path}; run a full --market sec import first.", database);
            return 1;
        }

        // Nights the PC was off, or a run failed: go back to the last published day.
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var publishedOn = SqliteDataStore.Markets(database).GetValueOrDefault(ImportPipeline.Market)?.GetValueOrDefault("as_of_date");
        lookbackDays = DailyUpdate.Lookback(lookbackDays, publishedOn, today);

        // 1. Map every published SEC company's CIK -> CompanyId.
        var knownCiks = SqliteDataStore.ReadMarketCiks(database, ImportPipeline.Market);
        // A company with a new filer ID is read under that one, whichever of the two filed.
        var predecessors = await SuccessorLinks.FindAsync(edgar, o.Sec.Predecessors, knownCiks, new DateOnly(DateTime.UtcNow.Year - o.History.Years - 1, 1, 1), ct);
        var successors = new Dictionary<long, long>();
        foreach (var (current, old) in predecessors)
        {
            if (!knownCiks.Remove(old, out var id) && !knownCiks.ContainsKey(current)) continue;
            if (id is not null) knownCiks.TryAdd(current, id);
            successors[old] = current;
        }
        logger.LogInformation("Daily SEC feed: {Count} published SEC companies indexed; scanning last {Days} day(s) of EDGAR daily indexes",
            knownCiks.Count, lookbackDays);

        // 2. Fetch master.YYYYMMDD.idx for each day in the lookback window (weekends and holidays have none).
        var matchedByCik = new Dictionary<long, HashSet<string>>();
        var daysFound = 0;
        var listed = new HashSet<DateOnly>();
        foreach (var quarter in new[] { today, today.AddDays(1 - lookbackDays) }.DistinctBy(DailyIndexParser.ListingUrl))
        {
            var listing = await client.GetStringAsync(DailyIndexParser.ListingUrl(quarter), CachePolicy.NoStore, ct);
            if (listing is not null) { listed.UnionWith(DailyIndexParser.ListedDays(listing)); continue; }
            // A quarter has no folder until its first business day. Any other time the SEC is out of reach: say so, don't call it a quiet night.
            var quarterStart = new DateOnly(quarter.Year, (quarter.Month - 1) / 3 * 3 + 1, 1);
            if (today.DayNumber - quarterStart.DayNumber <= 4) continue;
            logger.LogError("The SEC's list of daily indexes couldn't be read ({Url}); nothing was updated.", DailyIndexParser.ListingUrl(quarter));
            return 1;
        }

        for (var i = 0; i < lookbackDays; i++)
        {
            var day = today.AddDays(-i);
            if (!listed.Contains(day)) continue;
            var url = DailyIndexParser.DailyIndexUrl(day);
            var policy = i <= 1 ? CachePolicy.NoStore : CachePolicy.Immutable;
            var content = await client.GetStringAsync(url, policy, ct);
            if (content is null)
            {
                logger.LogError("The SEC's index for {Day} couldn't be read; nothing was updated.", day);
                return 1;
            }
            daysFound++;
            foreach (var entry in DailyIndexParser.Parse(content))
            {
                var filer = successors.GetValueOrDefault(entry.Cik, entry.Cik);
                if (!knownCiks.ContainsKey(filer)) continue;
                if (!matchedByCik.TryGetValue(filer, out var forms))
                    matchedByCik[filer] = forms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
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
        var publishedPay = before.Pay.ToLookup(p => p.CompanyId, StringComparer.OrdinalIgnoreCase);
        var publishedAppointments = before.Appointments.ToLookup(a => a.CompanyId, StringComparer.OrdinalIgnoreCase);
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
            var predecessor = predecessors.TryGetValue(cik, out var oldCik) ? oldCik : (long?)null;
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
                var insiders = await ImportPipeline.InsidersAsync(edgar, cik, predecessor, ct);
                foreach (var name in payResult.Rows.Select(p => p.Name).DistinctBy(ImportPipeline.PersonId))
                {
                    var match = InsiderMatcher.Match(name, insiders);
                    ids[ImportPipeline.PersonId(name)] = match is null
                        ? $"{ImportPipeline.PersonId(name)}-{ticker.ToLowerInvariant()}"
                        : $"{ImportPipeline.PersonId(name)}-{match.Cik}";
                }
            }

            var companyAppointments = await newHires.ReadAsync(sec, ticker, ids, ct);
            // Nobody looks at this run before it's published: a filing that couldn't be downloaded must not erase what we have.
            if (DailyUpdate.WhatWouldBeLost(publishedPay[ticker].Select(p => p.Year).ToList(), payResult.Rows.Select(p => p.Year).ToList(), historyStart.Year + 1,
                    payResult.ProxyFailed,
                    publishedAppointments[ticker].Select(a => a.AnnouncedOn).ToList(), companyAppointments.Select(a => a.AnnouncedOn).ToList(), today) is { } lost)
            {
                logger.LogWarning("{Ticker}: the refresh would lose {Lost}; keeping previous data", ticker, lost);
                skipped++;
                continue;
            }

            foreach (var row in payResult.Rows)
            {
                var personId = ids[ImportPipeline.PersonId(row.Name)];
                updatedPeople.TryAdd(personId, new Person { PersonId = personId, Name = row.Name });
                updatedPay.Add(new ExecutiveCompensation
                {
                    CompanyId = ticker, PersonId = personId, ExecutiveName = row.Name, Title = row.Title, Year = row.Year,
                    Salary = row.Salary, Bonus = row.Bonus, StockAwards = row.StockAwards, Other = row.Other, Total = row.Total,
                    CashIncentive = row.CashIncentive, PensionGrowth = row.PensionGrowth, OptionAwards = row.OptionAwards,
                    OptionsExercised = row.OptionsExercised, StockVested = row.StockVested,
                    SourceFiling = row.Source
                });
            }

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
            var oldPay = publishedPay[ticker].Count();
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

        // 4. Company-scoped update + hand corrections + strict validation, then the swap.
        var allPeopleIds = existingPeopleIds.Union(updatedPeople.Keys, StringComparer.OrdinalIgnoreCase).ToList();
        var linkedAppointments = NewHireReader.LinkByUniqueName(updatedAppointments, allPeopleIds);
        var now = DateTime.UtcNow;
        var metaUpdates = new Dictionary<string, string>
        {
            ["data_version"] = $"{ImportPipeline.Market}-{now:yyyy.MM.dd}",
            ["as_of_date"] = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };

        // Everything happens on a copy; the published file isn't touched until the copy has passed.
        var candidate = database + ".candidate";
        try
        {
            File.Copy(database, candidate, overwrite: true);
            SqliteDataStore.UpdateMarketCompanies(
                candidate,
                ImportPipeline.Market,
                updatedCompanies,
                updatedFinancials,
                updatedPay,
                updatedPeople.Values.ToList(),
                linkedAppointments,
                updatedWorkerPay,
                metaUpdates);
            publisher.PublishCorrections(candidate);

            var changed = DailyUpdate.ChangedCompanies(before, SqliteDataStore.Read(candidate, DateTimeOffset.UtcNow));
            if (changed.Count == 0)
            {
                logger.LogInformation("Daily SEC feed finished: {Read} companies read again, no figure changed ({Skipped} skipped, {Requests} network requests).",
                    updatedCompanies.Count, skipped, client.NetworkRequests);
                return 0;
            }
            logger.LogInformation("{Count} company(ies) changed: {Companies}", changed.Count, string.Join(", ", changed));

            var validationExit = await validation.RunAsync(strict: true, ct, candidate);
            if (validationExit != 0)
            {
                logger.LogError("The update failed validation, so the published data was left as it was ({Report}).", ValidationRun.ReportPath);
                return validationExit;
            }
            if (!dryRun) File.Move(candidate, database, overwrite: true);
            logger.LogInformation("Daily SEC feed finished{DryRun}: {Changed} changed of {Updated} read, {Skipped} skipped, {Requests} network requests, validation=PASS",
                dryRun ? " (dry run, nothing written)" : "", changed.Count, updatedCompanies.Count, skipped, client.NetworkRequests);
            return 0;
        }
        finally
        {
            if (File.Exists(candidate)) File.Delete(candidate);
        }
    }
}
