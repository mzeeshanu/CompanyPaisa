using System.Globalization;
using System.Text.Json;
using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Core.Services;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Data.Sqlite;

/// <summary>
/// The published data set as one SQLite file. Every row belongs to a market — the importer run that produced it
/// ("sec", "uk", "eu"…) — so each import replaces only its own rows. Filing URLs are stored once in their own table
/// (a quarter of a million rows point at about a hundred thousand filings), with their common prefixes shortened.
/// </summary>
public static class SqliteDataStore
{
    /// <summary>Bumped whenever the table layout changes; an older file is refused rather than misread.</summary>
    /// <remarks>
    /// 2: companies.careers_url. 3: worker_pay (median employee and CEO pay ratio), job_salaries and extras. 4:
    /// job_salaries.source (visa filings or job ads) and .url. 5: companies.class_* (the industry classification the
    /// company's exchange or the SEC publishes). 6: new_executives.origin, .previous_employer and .background (hired from outside
    /// or promoted, read from the announcement), and joining_dates (written whole by --joining-dates). 7:
    /// executive_compensation.cash_incentive, .pension_growth and .option_awards (parts of other and stock_awards; null = not known). 8:
    /// executive_compensation.options_exercised and .stock_vested (received from equity in the year; null = not known). An older file is upgraded in place when an importer writes to it.
    /// </remarks>
    public const int SchemaVersion = 8;

    // Amounts are NUMERIC: whole numbers (nearly all of them) are stored as compact integers, fractions (EPS) as REAL.
    // No per-market indexes: replacing a market scans each table once, which takes well under a second.
    private const string Schema = """
        CREATE TABLE IF NOT EXISTS meta (market TEXT NOT NULL, key TEXT NOT NULL, value TEXT NOT NULL, PRIMARY KEY (market, key));
        CREATE TABLE IF NOT EXISTS filings (id INTEGER PRIMARY KEY, url TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS companies (
            company_id TEXT NOT NULL PRIMARY KEY COLLATE NOCASE, market TEXT NOT NULL,
            name TEXT NOT NULL, ticker TEXT NOT NULL, exchange TEXT NOT NULL, sector TEXT NOT NULL, industry TEXT, website TEXT,
            careers_url TEXT, employees INTEGER, market_cap NUMERIC, description TEXT, currency TEXT NOT NULL, pay_currency TEXT,
            fiscal_year_end TEXT, logo_url TEXT, as_of_date TEXT, class_scheme TEXT, class_code TEXT, class_industry TEXT,
            class_name TEXT, class_source TEXT, class_checked_on TEXT);
        CREATE TABLE IF NOT EXISTS locations (
            location_id TEXT NOT NULL PRIMARY KEY COLLATE NOCASE, company_id TEXT NOT NULL, market TEXT NOT NULL,
            type TEXT NOT NULL, label TEXT NOT NULL, street TEXT NOT NULL, city TEXT NOT NULL, state TEXT NOT NULL,
            postal_code TEXT NOT NULL, latitude REAL NOT NULL, longitude REAL NOT NULL);
        CREATE TABLE IF NOT EXISTS financials (
            company_id TEXT NOT NULL, market TEXT NOT NULL, period_type TEXT NOT NULL, fiscal_year INTEGER NOT NULL,
            fiscal_quarter INTEGER, revenue NUMERIC NOT NULL, net_income NUMERIC NOT NULL, operating_income NUMERIC, eps NUMERIC,
            filing_id INTEGER REFERENCES filings(id));
        CREATE TABLE IF NOT EXISTS executive_compensation (
            company_id TEXT NOT NULL, market TEXT NOT NULL, person_id TEXT NOT NULL, exec_name TEXT NOT NULL, title TEXT NOT NULL,
            year INTEGER NOT NULL, salary NUMERIC NOT NULL, bonus NUMERIC NOT NULL, stock_awards NUMERIC NOT NULL, other NUMERIC NOT NULL,
            total NUMERIC NOT NULL, filing_id INTEGER REFERENCES filings(id),
            cash_incentive NUMERIC, pension_growth NUMERIC, option_awards NUMERIC,
            options_exercised NUMERIC, stock_vested NUMERIC);
        CREATE TABLE IF NOT EXISTS people (
            person_id TEXT NOT NULL COLLATE NOCASE, market TEXT NOT NULL, name TEXT NOT NULL, sec_cik TEXT,
            PRIMARY KEY (person_id, market));
        CREATE TABLE IF NOT EXISTS new_executives (
            company_id TEXT NOT NULL, market TEXT NOT NULL, person_id TEXT, name TEXT NOT NULL, title TEXT NOT NULL,
            announced_on TEXT NOT NULL, starts_on TEXT, filing_id INTEGER REFERENCES filings(id), package TEXT NOT NULL,
            origin TEXT, previous_employer TEXT, background TEXT);
        CREATE TABLE IF NOT EXISTS joining_dates (
            company_id TEXT NOT NULL, person_id TEXT NOT NULL, year INTEGER NOT NULL, joined_on TEXT, evidence TEXT NOT NULL, filing_url TEXT NOT NULL,
            PRIMARY KEY (company_id, person_id)) WITHOUT ROWID;
        CREATE TABLE IF NOT EXISTS worker_pay (
            company_id TEXT NOT NULL, market TEXT NOT NULL, year INTEGER NOT NULL, median_pay NUMERIC NOT NULL, ceo_pay NUMERIC NOT NULL,
            ratio NUMERIC NOT NULL, filing_id INTEGER REFERENCES filings(id));
        CREATE TABLE IF NOT EXISTS job_salaries (
            company_id TEXT NOT NULL, title TEXT NOT NULL, occupation TEXT, city TEXT, state TEXT, latitude REAL, longitude REAL,
            filings INTEGER NOT NULL, low NUMERIC NOT NULL, median NUMERIC NOT NULL, high NUMERIC NOT NULL, min NUMERIC NOT NULL, max NUMERIC NOT NULL,
            source TEXT NOT NULL DEFAULT 'h1b', url TEXT);
        CREATE TABLE IF NOT EXISTS extras (key TEXT NOT NULL PRIMARY KEY, value TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS financial_corrections (
            company_id TEXT NOT NULL COLLATE NOCASE, fiscal_year INTEGER NOT NULL, revenue NUMERIC, net_income NUMERIC,
            source TEXT NOT NULL, note TEXT NOT NULL, PRIMARY KEY (company_id, fiscal_year));
        CREATE TABLE IF NOT EXISTS filing_figures (
            company_id TEXT NOT NULL COLLATE NOCASE, fiscal_year INTEGER NOT NULL, revenue NUMERIC, net_income NUMERIC,
            source TEXT NOT NULL, note TEXT NOT NULL, PRIMARY KEY (company_id, fiscal_year));
        """;

    private static readonly JsonSerializerOptions PackageJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    /// <summary>Common URL starts stored as short tokens (112,000 filing links share a handful of prefixes).</summary>
    private static readonly (string Token, string Prefix)[] UrlPrefixes =
    [
        ("~sec/", "https://www.sec.gov/Archives/edgar/data/"),
        ("~xbrl/", "https://filings.xbrl.org/")
    ];

    private static string Shorten(string url)
    {
        foreach (var (token, prefix) in UrlPrefixes)
            if (url.StartsWith(prefix, StringComparison.Ordinal)) return token + url[prefix.Length..];
        return url;
    }

    private static string Expand(string stored)
    {
        foreach (var (token, prefix) in UrlPrefixes)
            if (stored.StartsWith(token, StringComparison.Ordinal)) return prefix + stored[token.Length..];
        return stored;
    }

    /// <summary>The tables whose rows belong to a market. job_salaries doesn't: the --salaries step replaces it whole.</summary>
    private static readonly string[] Tables = ["companies", "locations", "financials", "executive_compensation", "people", "new_executives", "worker_pay", "meta"];

    /// <summary>A company a market no longer lists takes its job salaries with it.</summary>
    private const string OrphanSalaries = "DELETE FROM job_salaries WHERE company_id COLLATE NOCASE NOT IN (SELECT company_id FROM companies)";

    /// <summary>
    /// Replaces one market's rows. Works on a copy that is read back and checked with the API's own rules before it
    /// replaces the file, so a failed import never leaves a half-written or invalid database behind.
    /// </summary>
    /// <param name="meta">data_version, as_of_date, is_sample, source… for this market.</param>
    public static void ReplaceMarket(string path, string market, CompanyData data, IReadOnlyDictionary<string, string> meta)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var staging = path + ".new";
        if (File.Exists(staging)) File.Delete(staging);
        if (File.Exists(path)) File.Copy(path, staging);
        try
        {
            WriteStaging(staging, path, market, data, meta);
            DataRules.Check(Read(staging, DateTimeOffset.UtcNow), staging);
            File.Move(staging, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(staging)) File.Delete(staging);   // only left when something failed
        }
    }

    private static void WriteStaging(string staging, string path, string market, CompanyData data, IReadOnlyDictionary<string, string> meta)
    {
        using (var db = Open(staging, readOnly: false))
        {
            Prepare(db, path);
            using (var tx = db.BeginTransaction())
            {
                var before = Filers(db, market);
                foreach (var table in Tables) Execute(db, $"DELETE FROM {table} WHERE market = $m", ("$m", market));
                Insert(db, market, data, meta);
                RecordRenames(db, before, Filers(db, market));
                Execute(db, OrphanSalaries);
                Execute(db, UnusedFilings);
                tx.Commit();
            }
            Execute(db, "VACUUM");
        }
    }

    private const string FormerTickerKey = "former_ticker.";

    /// <summary>Who files for each company of a market: the SEC CIK or the LEI in its reports' addresses.</summary>
    private static Dictionary<string, HashSet<string>> Filers(SqliteConnection db, string market)
    {
        var filers = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var urls = Query(db, "SELECT DISTINCT x.market, x.company_id, f.url FROM financials x JOIN filings f ON f.id = x.filing_id",
            r => (Market: r.GetString(0), Id: r.GetString(1), Url: r.GetString(2)));
        foreach (var (_, id, url) in urls.Where(u => u.Market == market))
        {
            if (!url.StartsWith("~sec/", StringComparison.Ordinal) && !url.StartsWith("~xbrl/", StringComparison.Ordinal)) continue;
            if (!filers.TryGetValue(id, out var set)) filers[id] = set = [];
            set.Add(url.Split('/')[1]);
        }
        return filers;
    }

    /// <summary>
    /// A company gone from a market whose filer is now published under another id changed its ticker: the old address
    /// keeps leading to it.
    /// </summary>
    private static void RecordRenames(SqliteConnection db, Dictionary<string, HashSet<string>> before, Dictionary<string, HashSet<string>> after)
    {
        foreach (var (old, filers) in before.Where(b => !after.ContainsKey(b.Key)))
        {
            var now = after.Where(a => a.Value.Overlaps(filers)).Select(a => a.Key).ToList();
            // Both listed before: two classes of share, or one was matched to the other's filer (B&M had Mitchells & Butlers').
            if (now.Count != 1 || before.ContainsKey(now[0])) continue;
            Execute(db, "UPDATE extras SET value = $now WHERE key LIKE 'former_ticker.%' AND value = $old COLLATE NOCASE", ("$now", now[0]), ("$old", old));
            Execute(db, "INSERT OR REPLACE INTO extras (key, value) VALUES ($key, $now)", ("$key", FormerTickerKey + old.ToUpperInvariant()), ("$now", now[0]));
        }
        // A ticker in use again is that company's address, and stays so if it leaves later.
        Execute(db, "DELETE FROM extras WHERE key LIKE 'former_ticker.%' AND substr(key, 15) COLLATE NOCASE IN (SELECT company_id FROM companies)");
    }

    private const string UnusedFilings = """
        DELETE FROM filings WHERE id NOT IN (
            SELECT filing_id FROM financials WHERE filing_id IS NOT NULL
            UNION SELECT filing_id FROM executive_compensation WHERE filing_id IS NOT NULL
            UNION SELECT filing_id FROM new_executives WHERE filing_id IS NOT NULL
            UNION SELECT filing_id FROM worker_pay WHERE filing_id IS NOT NULL)
        """;

    /// <summary>
    /// Maps each SEC CIK currently stored in <paramref name="market"/> to its <c>company_id</c> (derived from stored
    /// filing URLs). Used by the daily SEC feed to intersect EDGAR's daily index with our published companies.
    /// </summary>
    public static Dictionary<long, string> ReadMarketCiks(string path, string market)
    {
        var map = new Dictionary<long, string>();
        using var db = Open(path, readOnly: true);
        var rows = new List<(string Id, string Url)>();
        using (var cmd = db.CreateCommand())
        {
            cmd.CommandText = "SELECT DISTINCT x.company_id, f.url FROM financials x JOIN filings f ON f.id = x.filing_id WHERE x.market = $m";
            cmd.Parameters.AddWithValue("$m", market);
            using var r = cmd.ExecuteReader();
            while (r.Read()) rows.Add((r.GetString(0), r.GetString(1)));
        }
        foreach (var (id, url) in rows)
        {
            long cik;
            if (url.StartsWith("~sec/", StringComparison.Ordinal))
            {
                var seg = url.Split('/');
                if (seg.Length >= 2 && long.TryParse(seg[1], CultureInfo.InvariantCulture, out cik)) map.TryAdd(cik, id);
            }
            else if (url.Contains("/edgar/data/", StringComparison.Ordinal))
            {
                var after = url[(url.IndexOf("/edgar/data/", StringComparison.Ordinal) + "/edgar/data/".Length)..];
                var seg = after.Split('/');
                if (seg.Length >= 1 && long.TryParse(seg[0], CultureInfo.InvariantCulture, out cik)) map.TryAdd(cik, id);
            }
        }
        return map;
    }

    /// <summary>
    /// Atomically updates only the specified companies within <paramref name="market"/> (financials, executive pay,
    /// people, new executives, worker pay, and company date/currency metadata), leaving untouched companies, enriched
    /// fields (websites, careers, locations, categories), and all other markets intact. Validated on a staging copy
    /// with <see cref="DataRules.Check"/> before replacing the file.
    /// </summary>
    public static void UpdateMarketCompanies(
        string path,
        string market,
        IReadOnlyList<Company> companies,
        IReadOnlyList<FinancialPeriod> financials,
        IReadOnlyList<ExecutiveCompensation> pay,
        IReadOnlyList<Person> people,
        IReadOnlyList<NewExecutive> appointments,
        IReadOnlyList<WorkerPay> workerPays,
        IReadOnlyDictionary<string, string>? metaUpdates = null)
    {
        if (companies.Count == 0) return;
        var staging = path + ".new";
        if (File.Exists(staging)) File.Delete(staging);
        File.Copy(path, staging);
        try
        {
            using (var db = Open(staging, readOnly: false))
            {
                Prepare(db, path);
                using (var tx = db.BeginTransaction())
                {
                    var filings = FilingIds(db);
                    object FilingId(string? url) => filings(url);

                    foreach (var c in companies)
                    {
                        Execute(db, """
                            UPDATE companies
                            SET fiscal_year_end = COALESCE($fye, fiscal_year_end),
                                currency = $cur,
                                pay_currency = $pcur,
                                as_of_date = $aod
                            WHERE market = $m AND company_id = $id COLLATE NOCASE
                            """,
                            ("$fye", (object?)c.FiscalYearEnd ?? DBNull.Value),
                            ("$cur", c.Currency),
                            ("$pcur", (object?)c.PayCurrency ?? DBNull.Value),
                            ("$aod", (object?)c.AsOfDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? DBNull.Value),
                            ("$m", market),
                            ("$id", c.CompanyId));

                        foreach (var table in new[] { "financials", "executive_compensation", "new_executives", "worker_pay" })
                            Execute(db, $"DELETE FROM {table} WHERE market = $m AND company_id = $id COLLATE NOCASE",
                                ("$m", market), ("$id", c.CompanyId));
                    }

                    using (var cmd = Command(db, """
                        INSERT INTO financials (company_id, market, period_type, fiscal_year, fiscal_quarter, revenue, net_income, operating_income, eps, filing_id)
                        VALUES ($0, $market, $1, $2, $3, $4, $5, $6, $7, $8)
                        """, market, 9))
                        foreach (var f in financials)
                            Run(cmd, f.CompanyId, f.PeriodType.ToString(), f.FiscalYear, f.FiscalQuarter, f.Revenue, f.NetIncome, f.OperatingIncome, f.Eps, FilingId(f.SourceFiling));

                    using (var cmd = Command(db, """
                        INSERT INTO executive_compensation (company_id, market, person_id, exec_name, title, year, salary, bonus, stock_awards, other, total, filing_id, cash_incentive, pension_growth, option_awards, options_exercised, stock_vested)
                        VALUES ($0, $market, $1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15)
                        """, market, 16))
                        foreach (var e in pay)
                            Run(cmd, e.CompanyId, e.PersonId, e.ExecutiveName, e.Title, e.Year, e.Salary, e.Bonus, e.StockAwards, e.Other, e.Total, FilingId(e.SourceFiling), e.CashIncentive, e.PensionGrowth, e.OptionAwards, e.OptionsExercised, e.StockVested);

                    using (var cmd = Command(db, "INSERT OR REPLACE INTO people (person_id, market, name, sec_cik) VALUES ($0, $market, $1, $2)", market, 3))
                        foreach (var p in people) Run(cmd, p.PersonId, p.Name, p.SecCik);

                    InsertNewExecutives(db, market, appointments, filings);

                    using (var cmd = Command(db, """
                        INSERT INTO worker_pay (company_id, market, year, median_pay, ceo_pay, ratio, filing_id) VALUES ($0, $market, $1, $2, $3, $4, $5)
                        """, market, 6))
                        foreach (var w in workerPays)
                            Run(cmd, w.CompanyId, w.Year, w.MedianEmployeePay, w.CeoPay, w.Ratio, FilingId(w.SourceFiling));

                    if (metaUpdates is not null)
                    {
                        using var cmd = Command(db, "INSERT OR REPLACE INTO meta (market, key, value) VALUES ($market, $0, $1)", market, 2);
                        foreach (var (k, v) in metaUpdates) Run(cmd, k, v);
                    }

                    Execute(db, UnusedFilings);
                    tx.Commit();
                }
                // No VACUUM: it moves nearly every page, and this file is committed nightly (2.9 MB a night in git with it,
                // 0.06 MB without: CP-147). The monthly refresh compacts the file.
            }
            DataRules.Check(Read(staging, DateTimeOffset.UtcNow), staging);
            File.Move(staging, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(staging)) File.Delete(staging);
        }
    }

    /// <summary>
    /// Replaces one source's job salaries (visa filings or job ads; they come from national sources, not from a market's
    /// import), keeping only rows for companies in the file. Same safety as <see cref="ReplaceMarket"/>: written to a copy, checked, then swapped in.
    /// </summary>
    public static void ReplaceJobSalaries(string path, IReadOnlyList<JobSalary> rows, JobSalarySource source)
    {
        var staging = path + ".new";
        if (File.Exists(staging)) File.Delete(staging);
        File.Copy(path, staging);
        try
        {
            using (var db = Open(staging, readOnly: false))
            {
                Prepare(db, path);
                using (var tx = db.BeginTransaction())
                {
                    Execute(db, "DELETE FROM job_salaries WHERE source = $s", ("$s", source.Kind));
                    using (var cmd = Command(db, """
                        INSERT INTO job_salaries (company_id, title, occupation, city, state, latitude, longitude, filings, low, median, high, min, max, source, url)
                        VALUES ($0, $1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14)
                        """, null, 15))
                        foreach (var j in rows)
                            Run(cmd, j.CompanyId, j.Title, j.Occupation, j.City, j.State, j.Point?.Latitude, j.Point?.Longitude,
                                j.Filings, j.Low, j.Median, j.High, j.Min, j.Max, source.Kind, j.Url);
                    Execute(db, OrphanSalaries);
                    Execute(db, "DELETE FROM extras WHERE key LIKE $k", ("$k", $"job_salaries.{source.Kind}.%"));
                    if (source.Kind == JobSalary.VisaFilings) Execute(db, "DELETE FROM extras WHERE key IN ('job_salaries.from', 'job_salaries.to', 'job_salaries.source')");
                    using (var cmd = Command(db, "INSERT INTO extras (key, value) VALUES ($0, $1)", null, 2))
                    {
                        Run(cmd, $"job_salaries.{source.Kind}.from", source.From.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                        Run(cmd, $"job_salaries.{source.Kind}.to", source.To.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                        Run(cmd, $"job_salaries.{source.Kind}.source", source.Source);
                    }
                    tx.Commit();
                }
                Execute(db, "VACUUM");
            }
            DataRules.Check(Read(staging, DateTimeOffset.UtcNow), staging);
            File.Move(staging, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(staging)) File.Delete(staging);
        }
    }

    /// <summary>
    /// Replaces one market's officer appointments only, leaving its companies and pay as they are (a separate, quicker
    /// import step). Same safety as <see cref="ReplaceMarket"/>: written to a copy, checked, then swapped in.
    /// </summary>
    public static void ReplaceNewExecutives(string path, string market, IReadOnlyList<NewExecutive> rows)
    {
        var staging = path + ".new";
        if (File.Exists(staging)) File.Delete(staging);
        File.Copy(path, staging);
        try
        {
            using (var db = Open(staging, readOnly: false))
            {
                Prepare(db, path);
                using (var tx = db.BeginTransaction())
                {
                    Execute(db, "DELETE FROM new_executives WHERE market = $m", ("$m", market));
                    InsertNewExecutives(db, market, rows, FilingIds(db));
                    Execute(db, UnusedFilings);
                    tx.Commit();
                }
                Execute(db, "VACUUM");
            }
            DataRules.Check(Read(staging, DateTimeOffset.UtcNow), staging);
            File.Move(staging, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(staging)) File.Delete(staging);
        }
    }

    /// <summary>Replaces every joining date (they're worked out over all companies at once, so they belong to no market).</summary>
    public static void ReplaceJoiningDates(string path, IReadOnlyList<JoiningDate> rows)
    {
        using var db = Open(path, readOnly: false);
        Prepare(db, path);
        using var tx = db.BeginTransaction();
        Execute(db, "DELETE FROM joining_dates");
        foreach (var j in rows)
            Execute(db, "INSERT INTO joining_dates (company_id, person_id, year, joined_on, evidence, filing_url) VALUES ($c, $p, $y, $o, $e, $u)",
                ("$c", j.CompanyId), ("$p", j.PersonId), ("$y", j.Year), ("$o", (object?)j.On?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? DBNull.Value),
                ("$e", j.Evidence), ("$u", Shorten(j.SourceFiling)));
        tx.Commit();
    }

    /// <summary>
    /// Creates the tables, or brings an older layout up to date (layout 1 → 2 adds companies.careers_url; 2 → 3 only adds
    /// tables, which the CREATE IF NOT EXISTS schema does).
    /// </summary>
    private static void Prepare(SqliteConnection db, string path)
    {
        var version = Convert.ToInt32(Scalar(db, "PRAGMA user_version"), CultureInfo.InvariantCulture);
        if (version is not (0 or 1 or 2 or 3 or 4 or 5 or 6 or 7) && version != SchemaVersion)
            throw new InvalidOperationException($"'{path}' uses database layout {version}, this code writes {SchemaVersion}. " +
                                                "Rebuild it: delete the file and run every importer (or --migrate-xlsx).");
        Execute(db, Schema);
        if (version == 1) Execute(db, "ALTER TABLE companies ADD COLUMN careers_url TEXT");
        if (version == 3)
        {
            Execute(db, "ALTER TABLE job_salaries ADD COLUMN source TEXT NOT NULL DEFAULT 'h1b'");
            Execute(db, "ALTER TABLE job_salaries ADD COLUMN url TEXT");
        }
        if (version is >= 1 and <= 4)
            foreach (var column in ClassColumns) Execute(db, $"ALTER TABLE companies ADD COLUMN {column} TEXT");
        // Added by presence: a file from before appointments were collected got the whole table just above.
        foreach (var column in OriginColumns.Where(c => !HasColumn(db, "new_executives", c)))
            Execute(db, $"ALTER TABLE new_executives ADD COLUMN {column} TEXT");
        foreach (var column in PayPartColumns.Concat(ReceivedColumns).Where(c => !HasColumn(db, "executive_compensation", c)))
            Execute(db, $"ALTER TABLE executive_compensation ADD COLUMN {column} NUMERIC");
        Execute(db, $"PRAGMA user_version = {SchemaVersion}");
    }

    private static readonly string[] PayPartColumns = ["cash_incentive", "pension_growth", "option_awards"];

    private static readonly string[] ReceivedColumns = ["options_exercised", "stock_vested"];

    private static readonly string[] OriginColumns = ["origin", "previous_employer", "background"];

    private static bool HasColumn(SqliteConnection db, string table, string column) =>
        Convert.ToInt64(Scalar(db, $"SELECT count(*) FROM pragma_table_info('{table}') WHERE name = '{column}'"), CultureInfo.InvariantCulture) > 0;

    private static readonly string[] ClassColumns = ["class_scheme", "class_code", "class_industry", "class_name", "class_source", "class_checked_on"];

    /// <summary>Brings an existing file to the current layout in place (adds the columns a newer layout has; data untouched).</summary>
    public static void Upgrade(string path)
    {
        using var db = Open(path, readOnly: false);
        Prepare(db, path);
    }

    /// <summary>
    /// Fills in company websites and careers pages, industry classifications, and moves locations to their geocoded street
    /// address, across every market (from the enrichment tables in data/reference). Same safety net as publishing: a checked copy replaces the file.
    /// </summary>
    public static void ApplyCompanyDetails(string path, IReadOnlyList<(string CompanyId, string? Website, string? CareersUrl)> sites,
        IReadOnlyList<(string LocationId, double Latitude, double Longitude)> points,
        IReadOnlyList<(string CompanyId, string Exchange)>? exchanges = null,
        IReadOnlyList<(string CompanyId, string Sector, IndustryClassification Classification)>? classifications = null)
    {
        var staging = path + ".new";
        if (File.Exists(staging)) File.Delete(staging);
        File.Copy(path, staging);
        try
        {
            using (var db = Open(staging, readOnly: false))
            {
                Prepare(db, path);
                using (var tx = db.BeginTransaction())
                {
                    using (var cmd = Command(db, "UPDATE companies SET website = COALESCE(website, $0), careers_url = COALESCE($1, careers_url) WHERE company_id = $2", null, 3))
                        foreach (var s in sites) Run(cmd, s.Website, s.CareersUrl, s.CompanyId);
                    using (var cmd = Command(db, "UPDATE locations SET latitude = $0, longitude = $1 WHERE location_id = $2", null, 3))
                        foreach (var p in points) Run(cmd, p.Latitude, p.Longitude, p.LocationId);
                    using (var cmd = Command(db, "UPDATE companies SET exchange = $0 WHERE company_id = $1", null, 2))
                        foreach (var e in exchanges ?? []) Run(cmd, e.Exchange, e.CompanyId);
                    using (var cmd = Command(db, """
                        UPDATE companies SET sector = $0, industry = $1, class_scheme = $2, class_code = $3, class_industry = $4, class_name = $5,
                                             class_source = $6, class_checked_on = $7 WHERE company_id = $8
                        """, null, 9))
                        foreach (var (id, sector, k) in classifications ?? [])
                            Run(cmd, sector, k.Name, k.Scheme, k.Code, k.Industry, k.Name, k.Source,
                                k.CheckedOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), id);
                    tx.Commit();
                }
                Execute(db, "VACUUM");
            }
            DataRules.Check(Read(staging, DateTimeOffset.UtcNow), staging);
            File.Move(staging, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(staging)) File.Delete(staging);
        }
    }

    /// <summary>
    /// Replaces the hand-set figures (<see cref="FinancialCorrection"/>) with <paramref name="corrections"/>. They live in
    /// their own table, beside every market's rows, and apply as the data loads; the file is checked with the API's rules
    /// before it replaces the old one.
    /// </summary>
    public static void ReplaceCorrections(string path, IReadOnlyList<FinancialCorrection> corrections)
    {
        // Already there: leave the file as it is, so a nightly commit holds only what changed (CP-147).
        static IEnumerable<FinancialCorrection> Sorted(IEnumerable<FinancialCorrection> rows) =>
            rows.OrderBy(c => c.CompanyId, StringComparer.Ordinal).ThenBy(c => c.FiscalYear);
        if (Sorted(ReadCorrections(path)).SequenceEqual(Sorted(corrections))) return;

        var staging = path + ".new";
        if (File.Exists(staging)) File.Delete(staging);
        File.Copy(path, staging);
        try
        {
            using (var db = Open(staging, readOnly: false))
            {
                Prepare(db, path);
                using (var tx = db.BeginTransaction())
                {
                    Execute(db, "DELETE FROM financial_corrections");
                    using (var cmd = Command(db, "INSERT OR REPLACE INTO financial_corrections (company_id, fiscal_year, revenue, net_income, source, note) VALUES ($0, $1, $2, $3, $4, $5)", null, 6))
                        foreach (var c in corrections) Run(cmd, c.CompanyId, c.FiscalYear, c.Revenue, c.NetIncome, c.Source, c.Note);
                    tx.Commit();
                }
            }
            DataRules.Check(Read(staging, DateTimeOffset.UtcNow), staging);
            File.Move(staging, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(staging)) File.Delete(staging);
        }
    }

    /// <summary>The hand-set figures (files written before they existed have no such table).</summary>
    public static List<FinancialCorrection> ReadCorrections(string path)
    {
        using var db = Open(path, readOnly: true);
        return ReadCorrections(db);
    }

    private static List<FinancialCorrection> ReadCorrections(SqliteConnection db) =>
        Convert.ToInt64(Scalar(db, "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = 'financial_corrections'"), CultureInfo.InvariantCulture) == 0
            ? []
            : Query(db, "SELECT company_id, fiscal_year, revenue, net_income, source, note FROM financial_corrections ORDER BY company_id, fiscal_year",
                r => new FinancialCorrection(r.GetString(0), r.GetInt32(1), Money(r, 2), Money(r, 3), r.GetString(4), r.GetString(5)));

    /// <summary>
    /// Replaces the filing's figures (ADR 0002 stage 4: the auditor's publish command). Like the corrections: written to a
    /// copy, checked with the API's rules, then moved over the old file.
    /// </summary>
    public static void ReplaceFilingFigures(string path, IReadOnlyList<FilingFigure> figures)
    {
        var staging = path + ".new";
        if (File.Exists(staging)) File.Delete(staging);
        File.Copy(path, staging);
        try
        {
            using (var db = Open(staging, readOnly: false))
            {
                Prepare(db, path);
                using (var tx = db.BeginTransaction())
                {
                    Execute(db, "DELETE FROM filing_figures");
                    using (var cmd = Command(db, "INSERT OR REPLACE INTO filing_figures (company_id, fiscal_year, revenue, net_income, source, note) VALUES ($0, $1, $2, $3, $4, $5)", null, 6))
                        foreach (var f in figures) Run(cmd, f.CompanyId, f.FiscalYear, f.Revenue, f.NetIncome, f.Source, f.Note);
                    tx.Commit();
                }
            }
            DataRules.Check(Read(staging, DateTimeOffset.UtcNow), staging);
            File.Move(staging, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(staging)) File.Delete(staging);
        }
    }

    /// <summary>The filing's figures the auditor published (files written before they existed have no such table).</summary>
    public static List<FilingFigure> ReadFilingFigures(string path)
    {
        using var db = Open(path, readOnly: true);
        return ReadFilingFigures(db);
    }

    private static List<FilingFigure> ReadFilingFigures(SqliteConnection db) =>
        Convert.ToInt64(Scalar(db, "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = 'filing_figures'"), CultureInfo.InvariantCulture) == 0
            ? []
            : Query(db, "SELECT company_id, fiscal_year, revenue, net_income, source, note FROM filing_figures ORDER BY company_id, fiscal_year",
                r => new FilingFigure(r.GetString(0), r.GetInt32(1), Money(r, 2), Money(r, 3), r.GetString(4), r.GetString(5)));

    /// <summary>Every market's rows as one data set; metadata combined across markets.</summary>
    /// <param name="withFilingFigures">Apply the filing_figures table (the default, as the site loads); false gives the
    /// importer's figures with only the hand corrections, for the auditor's publish command to judge.</param>
    /// <remarks>
    /// Every table is read in the order of what identifies its rows, never the order they are stored in: the same rows can
    /// be stored differently (an importer rewrites a market, the ingestion API changes rows in place), and stored order
    /// would otherwise decide ties all over the site — which id a merged person keeps, how equal rows are listed.
    /// </remarks>
    public static CompanyData Read(string path, DateTimeOffset loadedAt, bool withFilingFigures = true)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"Database not found at '{path}'. tools/data.ps1 get downloads the published one, or set DataSource:Provider to Excel for the sample data.", path);
        using var db = Open(path, readOnly: true);
        var version = Convert.ToInt32(Scalar(db, "PRAGMA user_version"), CultureInfo.InvariantCulture);
        // The layout before this one only lacks what was received from equity, and is read without them: the site can start on data the
        // importers haven't written to since.
        if (version is not (SchemaVersion or SchemaVersion - 1))
            throw new DataLoadException(path, [$"Database layout {version}; this version of the site reads layout {SchemaVersion}. Re-run the importers."]);
        var pool = new StringPool();
        var filings = Query(db, "SELECT id, url FROM filings", r => (Id: r.GetInt64(0), Url: Expand(r.GetString(1)))).ToDictionary(x => x.Id, x => x.Url);
        string? Filing(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : filings.GetValueOrDefault(r.GetInt64(i));

        var companies = Query(db, """
            SELECT company_id, name, ticker, exchange, sector, industry, website, employees, market_cap, description,
                   currency, pay_currency, fiscal_year_end, logo_url, as_of_date, careers_url, market,
                   class_scheme, class_code, class_industry, class_name, class_source, class_checked_on FROM companies ORDER BY company_id
            """, r => new Company
        {
            CompanyId = r.GetString(0), Name = r.GetString(1), Ticker = r.GetString(2), Exchange = pool.Of(r.GetString(3)), Sector = pool.Of(r.GetString(4)),
            Industry = pool.OrNull(Text(r, 5)), Website = Text(r, 6), Employees = r.IsDBNull(7) ? null : r.GetInt32(7), MarketCap = Money(r, 8),
            Description = Text(r, 9), Currency = pool.Of(r.GetString(10)), PayCurrency = pool.OrNull(Text(r, 11)), FiscalYearEnd = pool.OrNull(Text(r, 12)), LogoUrl = Text(r, 13),
            AsOfDate = Text(r, 14) is { } d ? DateOnly.Parse(d, CultureInfo.InvariantCulture) : null, CareersUrl = Text(r, 15),
            Market = pool.Of(r.GetString(16)),
            Classification = Text(r, 17) is { } scheme && Text(r, 20) is { } className && Text(r, 21) is { } classSource
                ? new IndustryClassification
                {
                    Scheme = pool.Of(scheme), Code = pool.OrNull(Text(r, 18)), Industry = pool.OrNull(Text(r, 19)), Name = pool.Of(className),
                    Source = pool.Of(classSource), CheckedOn = Text(r, 22) is { } on ? DateOnly.Parse(on, CultureInfo.InvariantCulture) : null
                }
                : null
        });
        var locations = Query(db, """
            SELECT location_id, company_id, type, label, street, city, state, postal_code, latitude, longitude FROM locations ORDER BY company_id, location_id
            """, r => new CompanyLocation
        {
            LocationId = r.GetString(0), CompanyId = pool.Of(r.GetString(1)), Type = Enum.Parse<LocationType>(r.GetString(2)), Label = pool.Of(r.GetString(3)),
            Street = r.GetString(4), City = pool.Of(r.GetString(5)), State = pool.Of(r.GetString(6)), PostalCode = r.GetString(7),
            Point = new GeoPoint(r.GetDouble(8), r.GetDouble(9))
        });
        var financials = Query(db, """
            SELECT company_id, period_type, fiscal_year, fiscal_quarter, revenue, net_income, operating_income, eps, filing_id
            FROM financials ORDER BY company_id, period_type, fiscal_year, fiscal_quarter
            """, r => new FinancialPeriod
        {
            CompanyId = pool.Of(r.GetString(0)), PeriodType = Enum.Parse<PeriodType>(r.GetString(1)), FiscalYear = r.GetInt32(2),
            FiscalQuarter = r.IsDBNull(3) ? null : r.GetInt32(3), Revenue = Money(r, 4)!.Value, NetIncome = Money(r, 5)!.Value,
            OperatingIncome = Money(r, 6), Eps = Money(r, 7), SourceFiling = Filing(r, 8)
        });
        var parts = string.Join(", ", version == SchemaVersion ? PayPartColumns.Concat(ReceivedColumns) : PayPartColumns.Append("NULL, NULL"));
        var pay = Query(db, $"""
            SELECT company_id, person_id, exec_name, title, year, salary, bonus, stock_awards, other, total, filing_id, {parts}
            FROM executive_compensation ORDER BY company_id, person_id, year
            """, r => new ExecutiveCompensation
        {
            // Titles are tidied by ExecutivePayCleanup below (as they load, so footnote text a past import let in doesn't reach
            // the site); it needs them raw first, to spot a neighbour's name that ran into the cell.
            CompanyId = pool.Of(r.GetString(0)), PersonId = pool.Of(r.GetString(1)), ExecutiveName = pool.Of(r.GetString(2)), Title = pool.Of(r.GetString(3)), Year = r.GetInt32(4),
            Salary = Money(r, 5)!.Value, Bonus = Money(r, 6)!.Value, StockAwards = Money(r, 7)!.Value, Other = Money(r, 8)!.Value,
            Total = Money(r, 9)!.Value, SourceFiling = Filing(r, 10), CashIncentive = Money(r, 11), PensionGrowth = Money(r, 12), OptionAwards = Money(r, 13),
            OptionsExercised = Money(r, 14), StockVested = Money(r, 15)
        });
        // Files written before appointments were collected have no such table.
        var appointments = Convert.ToInt64(Scalar(db, "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = 'new_executives'"), CultureInfo.InvariantCulture) == 0
            ? []
            : Query(db, """
                SELECT company_id, person_id, name, title, announced_on, starts_on, filing_id, package, origin, previous_employer, background FROM new_executives
                ORDER BY company_id, announced_on, name, title, starts_on, package
                """, r => new NewExecutive
            {
                CompanyId = pool.Of(r.GetString(0)), PersonId = pool.OrNull(Text(r, 1)), Name = pool.Of(r.GetString(2)), Title = pool.Of(ExecutiveTitles.Clean(r.GetString(3))),
                AnnouncedOn = DateOnly.Parse(r.GetString(4), CultureInfo.InvariantCulture),
                StartsOn = Text(r, 5) is { } s ? DateOnly.Parse(s, CultureInfo.InvariantCulture) : null,
                SourceFiling = Filing(r, 6),
                Package = JsonSerializer.Deserialize<List<PackageItem>>(r.GetString(7), PackageJson) ?? [],
                Origin = Text(r, 8) is { } o ? Enum.Parse<HireOrigin>(o) : HireOrigin.Unknown, PreviousEmployer = Text(r, 9), Background = Text(r, 10)
            });
        // A company that has gone leaves its rows behind until the next --joining-dates.
        var joining = Query(db, "SELECT company_id, person_id, year, joined_on, evidence, filing_url FROM joining_dates WHERE company_id COLLATE NOCASE IN (SELECT company_id FROM companies)",
            r => new JoiningDate
            {
                CompanyId = pool.Of(r.GetString(0)), PersonId = pool.Of(r.GetString(1)), Year = r.GetInt32(2),
                On = Text(r, 3) is { } on ? DateOnly.Parse(on, CultureInfo.InvariantCulture) : null, Evidence = r.GetString(4), SourceFiling = Expand(r.GetString(5))
            });
        var workerPay = Query(db, "SELECT company_id, year, median_pay, ceo_pay, ratio, filing_id FROM worker_pay ORDER BY company_id, year", r => new WorkerPay
        {
            CompanyId = pool.Of(r.GetString(0)), Year = r.GetInt32(1), MedianEmployeePay = Money(r, 2)!.Value, CeoPay = Money(r, 3)!.Value,
            Ratio = Money(r, 4)!.Value, SourceFiling = Filing(r, 5)
        });
        var jobSalaries = Query(db, """
            SELECT company_id, title, occupation, city, state, latitude, longitude, filings, low, median, high, min, max, source, url FROM job_salaries
            ORDER BY company_id, source, title, city, state, url, filings, median
            """, r => new JobSalary
        {
            CompanyId = pool.Of(r.GetString(0)), Title = pool.Of(r.GetString(1)), Occupation = pool.OrNull(Text(r, 2)), City = pool.OrNull(Text(r, 3)), State = pool.OrNull(Text(r, 4)),
            Point = r.IsDBNull(5) || r.IsDBNull(6) ? null : new GeoPoint(r.GetDouble(5), r.GetDouble(6)),
            Filings = r.GetInt32(7), Low = Money(r, 8)!.Value, Median = Money(r, 9)!.Value, High = Money(r, 10)!.Value,
            Min = Money(r, 11)!.Value, Max = Money(r, 12)!.Value, Source = pool.Of(r.GetString(13)), Url = Text(r, 14)
        });
        var extras = Query(db, "SELECT key, value FROM extras", r => (Key: r.GetString(0), Value: r.GetString(1)))
            .ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
        var salarySources = jobSalaries.Select(j => j.Source).Distinct().Select(kind => SalarySource(extras, kind)).OfType<JobSalarySource>().ToList();
        var people = Query(db, "SELECT person_id, name, sec_cik FROM people ORDER BY person_id, sec_cik IS NULL, market",
                r => new Person { PersonId = pool.Of(r.GetString(0)), Name = pool.Of(r.GetString(1)), SecCik = Text(r, 2) })
            .DistinctBy(p => p.PersonId, StringComparer.OrdinalIgnoreCase).ToList();
        // Names tidied, table labels dropped and one executive under two spellings merged as they load, so what a past
        // import let in doesn't reach the site. Announced appointments follow a merged person.
        // Figures set by hand after review first (kept apart from the imported rows, so a re-import never loses them); then
        // figures a filing tagged in the wrong unit (1,000× off what the company's own quarters or neighbouring years say),
        // and fourth quarters worked out from them, corrected as they load — the reviewed years left alone.
        // Then the filing's own figure where the audit's readers agree on it and ours differed (ADR 0002 stage 4), unless
        // the caller wants the importer's figures as they are (the auditor's publish command judges those).
        var corrected = FinancialCorrections.Apply(financials, ReadCorrections(db));
        var reviewed = new HashSet<(string CompanyId, int FiscalYear)>(corrected.Covered, new FinancialCorrections.KeyComparer());
        financials = corrected.Financials;
        if (withFilingFigures)
        {
            var filed = FilingFigures.Apply(financials, ReadFilingFigures(db), corrected.Covered);
            financials = filed.Financials;
            reviewed.UnionWith(filed.Covered);
        }
        financials = FinancialsCleanup.Apply(financials, reviewed).Financials.ToList();
        var cleaned = ExecutivePayCleanup.Apply(pay, people);
        pay = cleaned.Pay.ToList();
        people = cleaned.People.ToList();
        // The cleanup passes build fresh name strings per row; share them again so one tidy spelling is one instance.
        pay = [.. pay.Select(p => p with { CompanyId = pool.Of(p.CompanyId), PersonId = pool.Of(p.PersonId), ExecutiveName = pool.Of(p.ExecutiveName), Title = pool.Of(p.Title) })];
        people = [.. people.Select(p => p with { PersonId = pool.Of(p.PersonId), Name = pool.Of(p.Name) })];
        if (cleaned.Merged.Count > 0)
            appointments = appointments.Select(a => a.PersonId is { } id && cleaned.Merged.TryGetValue((a.CompanyId, id), out var to) ? a with { PersonId = to } : a).ToList();

        // One row per market and key; the data set's version lists every market's.
        var meta = Query(db, "SELECT market, key, value FROM meta ORDER BY market", r => (Market: r.GetString(0), Key: r.GetString(1), Value: r.GetString(2)))
            .GroupBy(x => x.Market).Select(g => g.ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase)).ToList();
        var marketDates = new Dictionary<string, DateOnly>();
        foreach (var (market, _, value) in Query(db, "SELECT market, key, value FROM meta WHERE key = 'as_of_date'", r => (r.GetString(0), r.GetString(1), r.GetString(2))))
            if (DateOnly.TryParse(value, CultureInfo.InvariantCulture, out var date)) marketDates[market] = date;
        var metadata = new DataSetMetadata(
            meta.Count == 0 ? "unversioned" : string.Join('+', meta.Select(m => m.GetValueOrDefault("data_version", "unversioned"))),
            marketDates.Count == 0 ? null : marketDates.Values.Max(),
            meta.Any(m => bool.TryParse(m.GetValueOrDefault("is_sample"), out var s) && s),
            loadedAt,
            marketDates);
        var formerTickers = Query(db, "SELECT key, value FROM extras WHERE key LIKE 'former_ticker.%'", r => (Key: r.GetString(0), Value: r.GetString(1)))
            .ToDictionary(x => x.Key[FormerTickerKey.Length..], x => x.Value, StringComparer.OrdinalIgnoreCase);

        return new CompanyData(companies, locations, financials, pay, people, metadata, appointments, workerPay, jobSalaries, salarySources, formerTickers, joining)
        {
            MergedPeople = cleaned.Merged.GroupBy(m => m.Key.PersonId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.OrderBy(m => m.Key.CompanyId, StringComparer.Ordinal).First().Value, StringComparer.OrdinalIgnoreCase)
        };
    }

    /// <summary>A source's date range from the extras table (layout 3 stored the visa filings' without the kind).</summary>
    private static JobSalarySource? SalarySource(Dictionary<string, string> extras, string kind)
    {
        string? Get(string key) => extras.GetValueOrDefault($"job_salaries.{kind}.{key}") ??
                                   (kind == JobSalary.VisaFilings ? extras.GetValueOrDefault($"job_salaries.{key}") : null);
        return DateOnly.TryParse(Get("from"), CultureInfo.InvariantCulture, out var from) && DateOnly.TryParse(Get("to"), CultureInfo.InvariantCulture, out var to)
            ? new JobSalarySource(from, to, Get("source") ?? "", kind)
            : null;
    }

    /// <summary>The markets in the file and each one's metadata (for reports).</summary>
    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Markets(string path)
    {
        using var db = Open(path, readOnly: true);
        return Query(db, "SELECT market, key, value FROM meta", r => (Market: r.GetString(0), Key: r.GetString(1), Value: r.GetString(2)))
            .GroupBy(x => x.Market)
            .ToDictionary(g => g.Key, g => (IReadOnlyDictionary<string, string>)g.ToDictionary(x => x.Key, x => x.Value), StringComparer.OrdinalIgnoreCase);
    }

    private static void Insert(SqliteConnection db, string market, CompanyData data, IReadOnlyDictionary<string, string> meta)
    {
        using (var cmd = Command(db, "INSERT INTO meta (market, key, value) VALUES ($market, $0, $1)", market, 2))
            foreach (var (k, v) in meta) Run(cmd, k, v);

        var filings = FilingIds(db);
        object FilingId(string? url) => filings(url);

        using (var cmd = Command(db, """
            INSERT INTO companies (company_id, market, name, ticker, exchange, sector, industry, website, employees, market_cap, description,
                                   currency, pay_currency, fiscal_year_end, logo_url, as_of_date, careers_url,
                                   class_scheme, class_code, class_industry, class_name, class_source, class_checked_on)
            VALUES ($0, $market, $1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18, $19, $20, $21)
            """, market, 22))
            foreach (var c in data.Companies)
                Run(cmd, c.CompanyId, c.Name, c.Ticker, c.Exchange, c.Sector, c.Industry, c.Website, c.Employees, c.MarketCap, c.Description,
                    c.Currency, c.PayCurrency, c.FiscalYearEnd, c.LogoUrl, c.AsOfDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), c.CareersUrl,
                    c.Classification?.Scheme, c.Classification?.Code, c.Classification?.Industry, c.Classification?.Name, c.Classification?.Source,
                    c.Classification?.CheckedOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        using (var cmd = Command(db, """
            INSERT INTO locations (location_id, company_id, market, type, label, street, city, state, postal_code, latitude, longitude)
            VALUES ($0, $1, $market, $2, $3, $4, $5, $6, $7, $8, $9)
            """, market, 10))
            foreach (var l in data.Locations)
                Run(cmd, l.LocationId, l.CompanyId, l.Type.ToString(), l.Label, l.Street, l.City, l.State, l.PostalCode, l.Point.Latitude, l.Point.Longitude);

        using (var cmd = Command(db, """
            INSERT INTO financials (company_id, market, period_type, fiscal_year, fiscal_quarter, revenue, net_income, operating_income, eps, filing_id)
            VALUES ($0, $market, $1, $2, $3, $4, $5, $6, $7, $8)
            """, market, 9))
            foreach (var f in data.Financials)
                Run(cmd, f.CompanyId, f.PeriodType.ToString(), f.FiscalYear, f.FiscalQuarter, f.Revenue, f.NetIncome, f.OperatingIncome, f.Eps, FilingId(f.SourceFiling));

        using (var cmd = Command(db, """
            INSERT INTO executive_compensation (company_id, market, person_id, exec_name, title, year, salary, bonus, stock_awards, other, total, filing_id, cash_incentive, pension_growth, option_awards, options_exercised, stock_vested)
            VALUES ($0, $market, $1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15)
            """, market, 16))
            foreach (var e in data.Pay)
                Run(cmd, e.CompanyId, e.PersonId, e.ExecutiveName, e.Title, e.Year, e.Salary, e.Bonus, e.StockAwards, e.Other, e.Total, FilingId(e.SourceFiling), e.CashIncentive, e.PensionGrowth, e.OptionAwards, e.OptionsExercised, e.StockVested);

        using (var cmd = Command(db, "INSERT OR IGNORE INTO people (person_id, market, name, sec_cik) VALUES ($0, $market, $1, $2)", market, 3))
            foreach (var p in data.People) Run(cmd, p.PersonId, p.Name, p.SecCik);

        InsertNewExecutives(db, market, data.Appointments, filings);

        using (var cmd = Command(db, """
            INSERT INTO worker_pay (company_id, market, year, median_pay, ceo_pay, ratio, filing_id) VALUES ($0, $market, $1, $2, $3, $4, $5)
            """, market, 6))
            foreach (var w in data.WorkerPays)
                Run(cmd, w.CompanyId, w.Year, w.MedianEmployeePay, w.CeoPay, w.Ratio, FilingId(w.SourceFiling));
    }

    private static void InsertNewExecutives(SqliteConnection db, string market, IReadOnlyList<NewExecutive> rows, Func<string?, object> filingId)
    {
        using var cmd = Command(db, """
            INSERT INTO new_executives (company_id, market, person_id, name, title, announced_on, starts_on, filing_id, package, origin, previous_employer, background)
            VALUES ($0, $market, $1, $2, $3, $4, $5, $6, $7, $8, $9, $10)
            """, market, 11);
        foreach (var e in rows)
            Run(cmd, e.CompanyId, e.PersonId, e.Name, e.Title, e.AnnouncedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                e.StartsOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), filingId(e.SourceFiling),
                JsonSerializer.Serialize(e.Package, PackageJson),
                e.Origin == HireOrigin.Unknown ? null : e.Origin.ToString(), e.PreviousEmployer, e.Background);
    }

    /// <summary>Filing ids by URL; filings other markets already use are shared (matched in memory, not through an index).</summary>
    private static Func<string?, object> FilingIds(SqliteConnection db)
    {
        var filingIds = Query(db, "SELECT id, url FROM filings", r => (Id: r.GetInt64(0), Url: r.GetString(1)))
            .GroupBy(x => x.Url, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().Id, StringComparer.Ordinal);
        var addFiling = Command(db, "INSERT INTO filings (url) VALUES ($0) RETURNING id", null, 1);
        return url =>
        {
            if (string.IsNullOrEmpty(url)) return DBNull.Value;
            var stored = Shorten(url);
            if (filingIds.TryGetValue(stored, out var id)) return id;
            id = (long)(Run(addFiling, stored) ?? throw new InvalidOperationException("No filing id returned."));
            filingIds[stored] = id;
            return id;
        };
    }

    // Pooling off: no connection keeps the file open, so the importer can replace it while the website is running.
    private static SqliteConnection Open(string path, bool readOnly)
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path, Mode = readOnly ? SqliteOpenMode.ReadOnly : SqliteOpenMode.ReadWriteCreate, Pooling = false
        }.ToString());
        db.Open();
        return db;
    }

    /// <summary>A prepared command with parameters $0…$n-1 (and $market when given).</summary>
    private static SqliteCommand Command(SqliteConnection db, string sql, string? market, int parameters)
    {
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        for (var i = 0; i < parameters; i++) cmd.Parameters.Add(new SqliteParameter($"${i}", null));
        if (market is not null) cmd.Parameters.AddWithValue("$market", market);
        return cmd;
    }

    private static object? Run(SqliteCommand cmd, params object?[] values)
    {
        // decimal would be bound as TEXT; amounts are REAL columns.
        for (var i = 0; i < values.Length; i++) cmd.Parameters[i].Value = values[i] switch { null => DBNull.Value, decimal d => (double)d, var v => v };
        return cmd.CommandText.Contains("RETURNING", StringComparison.Ordinal) ? cmd.ExecuteScalar() : cmd.ExecuteNonQuery();
    }

    private static void Execute(SqliteConnection db, string sql, params (string Name, object Value)[] parameters)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value);
        cmd.ExecuteNonQuery();
    }

    private static object? Scalar(SqliteConnection db, string sql)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar();
    }

    private static List<T> Query<T>(SqliteConnection db, string sql, Func<SqliteDataReader, T> map)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        using var r = cmd.ExecuteReader();
        var list = new List<T>();
        while (r.Read()) list.Add(map(r));
        return list;
    }

    private static string? Text(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);

    /// <summary>Amounts come back as decimal: whole ones exactly (stored as integers), fractions from REAL.</summary>
    private static decimal? Money(SqliteDataReader r, int i) => r.GetValue(i) switch
    {
        DBNull => null,
        long whole => whole,
        double d => (decimal)d,
        var other => Convert.ToDecimal(other, CultureInfo.InvariantCulture)
    };
}
