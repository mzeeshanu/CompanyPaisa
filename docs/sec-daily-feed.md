# SEC Daily Filings Feed — Spike & Design (CP-80 / CP-81)

Status: **Designed & implemented** (`CP-80` spike + `CP-81` daily incremental job).

## 1. Feed Options Compared

| Source | Endpoint | Latency | Requests / Day | Reliability | Verdict |
|---|---|---|---|---|---|
| **EDGAR Daily Master Index** | `https://www.sec.gov/Archives/edgar/daily-index/{YYYY}/QTR{Q}/master.{YYYYMMDD}.idx` | Published once per SEC business day after market close (~22:00–23:00 ET / 03:00–04:00 UTC next morning) | **1 request / day** (plus 2–3 cached lookback days) | Complete for the entire day; never truncates during earnings-week bursts | **Chosen for nightly refresh (`CP-81`)** |
| **Latest-Filings Atom Feed** | `https://www.sec.gov/cgi-bin/browse-edgar?action=getcurrent&output=atom` | ~1–5 minutes | 24–288+ / day (continuous polling) | Capped at 100–200 items per page; easily misses filings during peak 10-K/10-Q hours | Deferred to near-real-time 8-K alerts (`CP-82`) |
| **Per-Company Submissions JSON** | `https://data.sec.gov/submissions/CIK{cik:D10}.json` | ~15–60 minutes after filing | ~4,000 / day just to detect changes | Complete per company, but wasteful to poll all 4,000 daily | Used **only** for CIKs matched in `master.idx` |

### Why `master.{YYYYMMDD}.idx` Wins
- Pipe-delimited plain text (`CIK|Company Name|Form Type|Date Filed|Filename`), ~200 KB–1.5 MB per business day.
- One HTTP request gives every filing across all ~4,000 SEC companies in our database.
- A 3-day lookback window (`--days 3`) automatically handles weekends, US market holidays (where `master.idx` returns `404`), and missed nights idempotently.

## 2. Watched Forms

| Category | Forms | What Gets Refreshed |
|---|---|---|
| **Annual & Quarterly Financials** | `10-K`, `10-K/A`, `10-KT`, `10-KT/A`, `10-Q`, `10-Q/A`, `20-F`, `20-F/A`, `40-F`, `40-F/A` | XBRL `companyfacts` → annual & quarterly revenue, net income, `as_of_date` |
| **Executive Pay & Governance** | `DEF 14A`, `DEFA14A` | Summary Compensation Table rows, CEO pay ratio, Pay-vs-Performance verification, insider CIK linking |
| **Officer Appointments** | `8-K` (Item 5.02) | Refreshed alongside any company that files a watched form; standalone daily 8-K event ingestion is tracked in `CP-82` |

## 3. Request Budget & Rate-Limit Sharing

SEC EDGAR enforces **10 requests/second per IP** across all processes. `SecClient` already paces requests politely (default well under 10 req/s) and enforces host-scoped identity (`IdentityFor` sends `Sec:UserAgent` contact email **only** to `sec.gov` and `*.sec.gov`, never on redirects to third-party hosts).

- **Quiet day** (~15–40 of our 4,000 companies file a watched form):
  - `1–3` daily index fetches + `~3–4` requests per company (`submissions`, `companyfacts`, optional `DEF 14A` + `insiders`)
  - **Total: ~60–160 requests (< 30 seconds)**.
- **Peak earnings / 10-K deadline day** (~400–600 companies):
  - **Total: ~1,600–2,400 requests (~5–8 minutes)**.
- **Sharing with the monthly import**:
  - The `daily-sec-feed` job in `tools/CompanyPaisa.Agent/JobCatalog.cs` belongs to `ConcurrencyGroup = "sec"` — the exact same group as `full-refresh-pipeline`, `import-market`, and `edgar-annual-reports`. The agent scheduler guarantees only **one** SEC client runs at a time.

## 4. Incremental Extraction & Safe Publish Design (`CP-81`)

1. **Index scan (`DailyIndexParser`)**: Fetch `master.{YYYYMMDD}.idx` for the last `N` days (default `3`), parse pipe-delimited rows after the `---` header separator, filter to watched forms, and intersect CIKs with SEC companies currently in `data/companypaisa.db`.
2. **Targeted refresh (`CachePolicy.Refresh`)**: For each matched company, bypass the 24-hour disk cache for `submissions/CIK{cik}.json` and `companyfacts/CIK{cik}.json` so filings that landed hours ago are always fetched fresh (and written back to disk cache).
3. **Reuse existing extractors**:
   - Financials: `XbrlFinancialsExtractor` + `PredecessorFiler.Merge` + `PublishedYears.Keep` + `StatementYears.AddNewest`.
   - Executive pay & new hires: `ImportPipeline.ReadExecutivePayAsync` + `InsiderMatcher` + `NewHireReader`.
4. **Atomic company-scoped publish (`SqliteDataStore.UpdateMarketCompanies`)**:
   - Replaces `financials`, `executive_compensation`, `new_executives`, `worker_pay`, and updates `companies` metadata (`as_of_date`, `fiscal_year_end`, `currency`, `pay_currency`) **only** for the updated SEC companies, leaving all other SEC companies, enriched websites/careers/locations, and non-SEC markets untouched.
   - Runs `DataRules.Check` on the staging copy before atomically swapping `companypaisa.db`.
   - Re-applies `financial-corrections.csv` and runs `ValidationRun` (`--strict`) after publish.
5. **Run summary**: Logs every updated company with forms filed and before/after counts (`periods`, `pay rows`, `new hires`, `as_of_date`), surfaced directly in `admin.companypaisa.com`.
6. **Safety net**: The monthly `full-refresh-pipeline` (`0 3 1 * *`) remains the full reconciliation safety net (new IPO discoveries, delistings, ticker renames, EdgarTools full sweep, non-US markets).
