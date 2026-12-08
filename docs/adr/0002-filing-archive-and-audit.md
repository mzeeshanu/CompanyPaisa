# ADR 0002 — Services, a local SEC filing archive, and an audit engine that proves every number

- **Status:** Accepted, 2026-12-02 (CP-104). Zee chose the archive on E:, annual reports first, report-only, and building it alongside Sprint 2 (see "Decisions taken" at the end).
- **Epics:** E04 data quality (CP-4), E03 data refresh and storage (CP-3), E12 SEC filings feed (CP-55), E09 jobs agent (CP-52).

## Context

Zee (2026-12-02): re-audit every company against its SEC filings, so that no number is **ballooned** (ours bigger than
the filing) and no number is **taken away** (ours smaller, or a year the filing has and we don't). Build an engine that
downloads the filings and keeps them archived on the PC; EdgarTools and our own readers run on that archive; then audit.
Design the application as services on SOLID and DI, unit- and functionally testable, with data anyone can verify.

What we have today:

- **One importer process does everything**: it downloads, caches, parses, decides and publishes
  (`tools/CompanyPaisa.Importer`, ~20 singletons in one `Program.cs`). Parsing and downloading are mixed, so a reader
  can't be tested on a filing without the HTTP client behind it.
- **The "archive" is an HTTP cache**: `data/cache/sec` holds ~56,700 files named by a hash of the URL. Nothing records
  which company, filing or form a file is, when it was fetched, or its checksum. Company facts are cached for
  `IndexCacheHours` and then overwritten, so the input a published number came from is gone after the next refresh.
- **It sits in OneDrive** (`F:\OneDrive\…\data\cache`), which syncs tens of thousands of small files, and EdgarTools'
  own cache is a second copy in another format. Drive C: has 3 GB free.
- **A cross-check exists and already finds problems**: `data/edgar-crosscheck.md` (2026-12-02) compares 9,453 revenue
  and 10,215 net-income years with each company's latest annual report. 401 revenue years and 132 net-income years
  differ by more than 10%. Roughly:

  | Gap over 10% | Ours higher (ballooned?) | Ours lower (taken away?) |
  |---|---|---|
  | Revenue, banks and other financials | ~105 companies | ~5 |
  | Revenue, everyone else | ~32 companies | ~9 |
  | Net income | a handful | ~36 companies |

  Plus 73 companies with years only the report has, and 108 not read. Some gaps are our error (bank gross revenue,
  Tigo's 1,000× scale), some are EdgarTools' error (Camden Property Trust read at $13M against $1.57bn). **Today no one
  decides which side is right except by hand**, and the cross-check covers only the latest three years of one form.

## Decision 1: four stages, each its own service, each reading only the previous stage's output

```
 SEC EDGAR ──▶ ① Archive ──▶ ② Extract ──▶ ③ Audit ──▶ ④ Publish ──▶ companypaisa.db ──▶ API / site
  (network)     raw filings    facts with    verdict per   only verified
                immutable,     provenance,   number, with  numbers, each
                checksummed    3 readers     evidence      with its source
```

| Stage | Project (new or reshaped) | Only it may… | Reads | Writes |
|---|---|---|---|---|
| ① Archive | `CompanyPaisa.Archive` | talk to the SEC | the network | the archive (blobs + `catalog.db`) |
| ② Extract | `CompanyPaisa.Extraction` (our XBRL reader moved here) + `tools/edgar` | parse filings | the archive, **network blocked** | `facts.db`: one row per figure per reader, with provenance |
| ③ Audit | `CompanyPaisa.Audit` (the validator and cross-check moved here) | decide what is true | `facts.db`, the published db, `audit-decisions.csv` | `audit.db` + `data/audit-report.md` |
| ④ Publish | `CompanyPaisa.Importer` (shrinks to this) | write the site's db | verified facts | `data/companypaisa.db` |

Why this shape:

- **Reproducible.** Extract and Audit never touch the network, so running them twice on the same archive gives the same
  answer. A wrong number can always be replayed from the exact bytes it came from.
- **Testable at every seam.** Each stage is a pure-ish function of files. Unit tests feed a reader one archived filing;
  functional tests run the whole chain on a small frozen archive in `tests/fixtures`.
- **Each stage is a job in the agent's catalog** (ADR 0001): `archive-sec`, `extract`, `audit`, `publish`, with "one SEC
  client at a time" only on `archive-sec`. The daily filings feed (CP-80/81) becomes "archive what landed today", and
  everything after it is unchanged.
- **Other markets later** (UK, EU, ANZ, PK) plug in as more archive sources and readers; nothing in stages ③–④ is
  SEC-specific.

## Decision 2: the archive

**Where:** `E:\CompanyPaisa\archive` (2.7 TB free; not OneDrive, and not C:, which has 3 GB free). Set by `Archive:Root`, so it can move.
Like the monthly jobs, it lives on the PC only and is never committed. Off-site backup is a later decision (open
question 3).

**Layout:** human-browsable, by company and filing, so Zee can open any file in Explorer:

```
E:\CompanyPaisa\archive\
  catalog.db                                   index: every file, its source URL, sha256, size, fetched time
  sec\
    bulk\2026-12-02\companyfacts.zip           SEC nightly bulk files, one dated snapshot per refresh, kept
    bulk\2026-12-02\submissions.zip
    cik\0000320193\                            Apple
      company\facts-2026-12-02.json.gz         company facts as of that day (they change; every snapshot kept)
      filings\0000320193-25-000079\            one folder per accession number
        index.json                             the filing index (form, period, filed date, file list)
        aapl-20250927.htm.gz                   primary document
        aapl-20250927_htm.xml.gz               XBRL instance
        FilingSummary.xml.gz                   which statement is which (R2.htm = income statement, …)
        R2.htm.gz, R4.htm.gz                   the rendered statements the SEC shows
```

**Rules:**
- **Immutable.** A filing's files never change once fetched; write to a temp file, verify, rename. Re-fetching an
  existing accession is a no-op. Snapshots (facts, bulk zips) are new dated files, never overwrites.
- **Checksummed.** sha256 in the catalog; a `verify` command re-hashes everything and reports rot.
- **Gzip** for text files (5–10× smaller), as `CompressCache` already does.
- **Bulk first.** Company facts and submissions for every filer come from the SEC's two nightly zips: 2 requests instead
  of ~8,000. Individual filings are fetched only for the forms we read.
- **What we keep, per company, 10 years back:** 10-K, 10-K/A, 10-Q, 20-F, 40-F, DEF 14A, and 8-K item 5.02; primary
  document, XBRL instance, FilingSummary and the statement R pages. Not exhibits, images or the full submission `.txt`.
- **Polite.** Same identity (sec.gov only), the importer's pace (8 requests a second, under the SEC's 10), retries, one SEC client at a time.

**Size and time (estimates; the first run measures them):** ~4,000 companies × 10 years × ~6 filings × ~4 files ≈
1M files, roughly 100–200 GB gzipped. At 8 requests a second the first full fetch is ~2–3 days of running time,
done in resumable batches (annual reports first, which is all the audit needs: ~10 hours, measured below). After that a month adds
only what was filed that month.

## Decision 3: the audit engine — three independent readers and a verdict per number

Every published figure (company, year, measure) is checked against what the archive says, by readers that don't share
code:

| Reader | Source in the archive | Strength |
|---|---|---|
| **A — Company facts** (our current extractor) | the facts snapshot, **filtered to the fact's own accession** (as filed, not as later restated) | covers 10 years |
| **B — The statement as presented** | the filing's XBRL + FilingSummary: the line the company itself calls total revenue / net income | sees what the reader of the 10-K sees; fixes bank-style formulas |
| **C — EdgarTools** | the same archived filing, read offline | an outside opinion with its own mapping |

Then **rules** that need no reader: a 1,000× scale jump, sign flips, four quarters ≠ the year, revenue below net
income for a non-bank, a year that vanished since the last publish. (As built, the quarters rule was dropped: see "As
built: audit".)

**Verdicts**, per figure:

| Verdict | Meaning | Published? |
|---|---|---|
| Verified | ours equals B (or A and C agree with ours) within 0.5% | yes |
| Ballooned | ours is more than 10% above the filing's own statement | yes, reported (Zee chose report-only) |
| Shrunk | ours is more than 10% below it | yes, reported |
| Missing | the filing has the year, we don't | listed; added once verified |
| Unsupported | we have a year no archived filing supports | no |
| Disputed | readers disagree with each other and no rule decides | yes, flagged, goes to the worklist |
| Decided | a human ruled on it (`audit-decisions.csv`, with the filing link) | as decided |

Every verdict carries **evidence**: accession, form, the line's label and XBRL concept, the period, the value each
reader saw, and the sec.gov link. `data/audit-report.md` lists every non-verified figure; the site can show "Source:
10-K filed 2025-10-31" for each year.

**Publish gate: report only (Zee, 2026-12-02).** Stage ④ keeps publishing every figure. Ballooned, Shrunk, Missing
and Unsupported figures go to `data/audit-report.md` and the worklist. Blocking them stays a switch
(`Audit:BlockOnGap`, off) for when the backlog is cleared.

## Decision 4: how the code is built

- **SOLID.** One reason to change per class: `IFilingSource` (fetch), `IArchiveStore` (keep bytes), `IArchiveCatalog`
  (index), `IFactReader` (one per reader A/B/C), `IAuditRule` (one class per rule), `IVerdictPolicy` (turns readings into
  a verdict), `IPublisher`. New readers and rules are added by registering a class, not by editing a switch (open/closed).
- **DI everywhere**, composed in one place per host (`AddArchive()`, `AddExtraction()`, `AddAudit()` extension
  methods), options bound and validated at startup, as the API already does.
- **Functional core, imperative shell.** Readers, rules and verdicts are pure functions over immutable records
  (`Filing`, `Fact`, `Reading`, `Verdict`): no I/O, no clock, no statics. I/O lives only in the store, the source and the
  hosts. This is what makes them unit-testable without mocks.
- **Ports and adapters.** `IArchiveStore` has a local-disk adapter now; R2/S3 later is another adapter behind the same
  contract tests (like analytics and edge cache, E02).
- **Stable ids and provenance** as the platform rule (platform vision): CIK + accession + concept + period identify
  every fact, so investment engines and the /v1 API can cite them later.

**Tests:**

| Kind | What | Where |
|---|---|---|
| Unit | each reader on real archived filings (a bank, a REIT, a 20-F filer, a 1,000× scale error, a restatement); each rule; the verdict policy | `tests/CompanyPaisa.Audit.Tests`, `…Extraction.Tests` |
| Contract | any `IArchiveStore` adapter: immutability, checksum, resume after a crash | `tests/CompanyPaisa.Archive.Tests` |
| Functional | the whole chain, offline, on a frozen mini-archive of ~15 companies committed in `tests/fixtures/archive` | same projects |
| Golden set | ~50 companies whose figures Zee or Claude checked by hand against the 10-K page, with the link; the audit must reproduce every one | `tests/CompanyPaisa.Audit.Tests/Fixtures/golden.csv` (as built: 56 figures, 42 companies) |
| Network-free proof | stages ②–④ run with outbound network blocked in tests; any request fails the test | test host |

## Plan (each line becomes a CP ticket once agreed)

1. Archive skeleton: `IArchiveStore` (local disk), catalog, contract tests. **3**
2. SEC source: bulk zips, filing index, forms list; resumable `archive-sec` job; first run on annual reports. **5**
3. Reader A on the archive (move the extractor; as-filed by accession). **3**
4. Reader B: statement-as-presented from FilingSummary/XBRL. **5**
5. Reader C: EdgarTools offline on the archive (confirm its local mode in a spike; else parse the archived XBRL with its `XBRL` class). **3**
6. Audit engine: readings, rules, verdict policy, evidence, report; golden set. **5**
7. **The re-audit itself:** run it on all ~4,000 SEC companies, triage every Ballooned / Shrunk / Missing, fix or decide each, ticket each group. **8**
8. Provenance on the site ("Source: 10-K …"); the blocking switch exists but stays off. **3**
9. Move the remaining importer pieces behind the same seams (compensation, new hires); then other markets. later

## As built: the archive (CP-105, CP-106, 2026-12-02)

| Piece | What it does |
|---|---|
| `src/CompanyPaisa.Archive` | `IBlobStore` (port) + `LocalDiskBlobStore` (temp file, flush, rename without overwrite); `SqliteArchiveCatalog` (files, filings, filing_companies, scans); `FileArchive` (gzip for text, sha256 of the bytes as sent, refuses changed bytes under a known key, adopts a blob left by a crash, `VerifyAsync`); `Sec/SecFetcher` (sec.gov over HTTPS only, follows redirects itself and only within sec.gov, paced, backoff); `Sec/SecIndexes` (pure readers: submissions and older pages, filing folder index, XBRL instance, FilingSummary, income statement pages); `Sec/SecArchiver` (the shell); `AddFilingArchive()` (the composition root). |
| `tools/CompanyPaisa.Archiver` | `sec [--tickers A,B] [--limit N]`, `verify`, `stats`. Companies: every SEC company in `data/companypaisa.db`. Identity: `Archive:Sec:UserAgent`, else the importer's. Run log: `E:\CompanyPaisa\logs`. Ctrl+C is safe. |
| `tests/CompanyPaisa.Archive.Tests` (70) | Blob store contract (local disk and in-memory), archive behaviour, key safety, SEC index readers on real index files from the first run, and the archiver end to end offline (layout, a same-day rerun asks nothing, next month only new snapshots, a failed filing retried, a joint filing listed for both companies; the fetcher's redirect and timeout handling). |

Per filing it keeps: `index.json`, the primary document, the XBRL instance, `FilingSummary.xml` and the income statement
page(s). Per company and run day: the submissions index (plus older pages the first time; Goldman Sachs has 39) and
company facts.

Measured on the first four (Apple, Goldman Sachs, Camden Property Trust, First Citizens): 42 annual reports, 248 files,
248 requests in 39 s (6.4 a second), 520 MB as fetched, ~30 MB on disk. A same-day rerun made no requests; `verify`
found all 248 intact. These four are large filers, so the full run should be roughly 4,000 × 60 requests ≈ 10 hours
and 10–20 GB on disk.

Full run (2026-12-03): 4,029 of 4,029 filers, 0 problems; 36,279 annual reports (all complete) from 3,942 filers;
187,652 files; 266.8 GB as fetched, 16.4 GB on disk; 87 filers have no annual report in 10 years.

**Joint filings.** One 10-K can cover two companies (Eversource and NSTAR Electric, Entergy and its utilities, PG&E,
Edison, CMS). It is kept once, in the folder of the company archived first (`ArchivedFiling.Cik`), and
`filing_companies` lists it for each company, so `Filings(source, cik)` returns it for both. Five published companies
had 48 such reports; all are linked. Readers must take the folder from the filing's `Cik`, not from the company asked for.

**Statement files (added with CP-107).** Reader C needs what EdgarTools builds a statement from, so each filing now
also keeps its XBRL schema (`.xsd`) and its presentation, calculation and label linkbases (`_pre`, `_cal`, `_lab`; the
definition linkbase isn't needed). A rerun visits finished filings too and fetches only the files they lack. The SEC's
renderer files some income statements under "Uncategorized" (about 1% of filings, mostly 2022: Coca-Cola's sits beside
a comprehensive income page under "Statements"); those count after the "Statements" menu's own.

**Holding-company CIKs.** A reorganisation gives a company a new CIK (Exxon 34088 → 2115436; also CLBK, DMRC, NVRI,
NAVI). The archiver now archives every CIK the published data cites for a company, not only the newest.

## As built: extraction (CP-107, 2026-12-03)

| Piece | What it does |
|---|---|
| `src/CompanyPaisa.Extraction` | Pure readers behind `IFactReader.Read(FilingInput) → readings`. **A** (`CompanyFactsReader`): the company-facts snapshot kept to the filing's own accession and full years; every revenue and net income concept is a reading, the headline is the largest value in the first tier that has one (totals; then sales, contract revenue and rent; then a bank's interest income). **B** (`StatementReader`): the archived R page of the income statement (`RPage`: title, currency, scale, period columns, lines with their concepts; footnote cells and segment breakdowns left out) — the line the company prints as its revenue total and as net income, with the exact value from the XBRL instance (`XbrlInstance`, consolidated facts only) when it rounds to the printed one. `ArchiveFilings` + `Extractor` are the shell; `SqliteFactsStore` writes facts.db. `AddExtraction()` registers no HTTP client. |
| `tools/CompanyPaisa.Extractor` | `extract [--tickers] [--limit]`, `show TICKER` (A and B per year, restatements marked), `stats`. Composed from `AddArchiveStore()` + `AddExtraction()`: no SEC client exists in the process. |
| `tools/edgar/read_archive.py` | **C**: `run.ps1 read-archive [--ciks] [--limit] [--workers] [--force]`. Unpacks each filing's instance, schema and linkbases to a temp folder, `XBRL.from_files` + EdgarTools' own `Financials` revenue and net income per year, the line's concept and label, the fact's start and currency. Every non-loopback socket is refused before EdgarTools loads. Resumes by accession (`reader_c_progress`); a filing whose statement files aren't archived yet stays unread. |
| `DataSets/` (reader **D**, CP-121) | The SEC's quarterly Financial Statement Data Sets, archived as `sec/datasets/financial-statements/YYYYqN.zip` by the archiver's `datasets` command. `StatementDataSet` streams sub, pre and num (columns by header name; consolidated amounts in a currency only); `DataSetReader` takes the filing's first income statement and picks by its own rules, shared with no other reader: revenue = a general revenue total if printed, else the largest revenue or sales line, else a bank's interest and dividend income; net income = NetIncomeLoss, then the IFRS owners' share, then ProfitLoss, then what is left for common. An element named for an expense, cost, gain or loss is never revenue ("Sales and marketing"), and revenue net of excise taxes wins over revenue including them. The extractor's `datasets` command writes "D" rows. Independent of A–C because the SEC did the extraction. The data sets round period ends to the month end (Apple's 27 September is 30 September), so comparisons match D's periods within 7 days. First run: 40 quarters (2016q4–2026q3, 3.8 GB), 33,038 filings, 172,000 readings for 3,924 companies in 13 minutes; filings not yet in a published quarter have no D row. |
| `E:\CompanyPaisa\facts.db` | `readings`: reader, cik, accession, form, filed, measure, period, value, unit, concept, label, headline, note. A filing shared by two companies is read for each. Never published. |
| `tests/CompanyPaisa.Extraction.Tests` (61) | On real archived files: Apple (with its instance), Goldman Sachs 2016 (a bank's net revenues below a partial total), Camden Property Trust (a REIT: rent, not its sliver of contract revenue; footnote cells), Stratasys (segment breakdown), Canada Goose (IFRS 20-F in CAD), Tigo Energy (a fact tagged 1,000× too big kept as filed but not the headline; only the filing's own facts), Goldman's 2017 restatement kept as each filing reported it; the extraction host has no HTTP client; an archived filing end to end into facts.db; reader D on a hand-built data set (segments, co-registrants and quarters left out; the pre-2024 layout) and on `datasets-2025.zip`, cut from the SEC's 2025 quarters to five annual reports (Goldman's net revenues, not its gross interest income; Camden's property revenues; Tigo's net loss; Canada Goose's owners' share in CAD; Apple). |

**First full run (2026-12-04, 4,034 companies).** facts.db holds 774,000 readings: A 272,000, B 172,000, C 158,000,
D 172,000. Per fiscal year of a filing every reader attempted (D's periods matched within 7 days, values within 0.5%):

| Measure | Years | All four agree | At least three agree | Two or fewer agree |
|---|---|---|---|---|
| Revenue | 79,920 | 67,315 (84%) | 76,080 (95%) | 3,840 (5%) |
| Net income | 82,806 | 76,478 (92%) | 80,499 (97%) | 2,307 (3%) |

Most revenue disputes are banks: the statement's interest and dividend income (D, often B) against fee revenue
(C, sometimes A). Reader C reads 32,926 filings. Since about 2024 many filers embed their linkbases in the schema
instead of separate `_pre`/`_cal`/`_lab` files; reader C takes those, and strips whitespace around an instance's
period dates (five filings wrote "
2015-12-31", which EdgarTools can't parse). The 1,453 filings no reader can use
have no XBRL at the SEC at all: 1,033 amendments (mostly Part III only) and 420 original reports (older 20-F and 40-F,
a few small or late filers). A later filing's comparatives cover 305 of those years; 115 company-years have no
machine-readable figures anywhere and need the document itself read (CP-124).

Where B can differ from A for a good reason, and the audit (CP-108) must not call it an error: a statement that
prints no revenue total (Camden 2016–2018 prints rental and other property revenues only), a statement that prints
only the line attributable to common shareholders or only the consolidated net loss (no NetIncomeLoss line), and an
IFRS filer whose statement shows profit before the owners' share.

## As built: audit (CP-108, 2026-12-07)

| Piece | What it does |
|---|---|
| `src/CompanyPaisa.Audit` | Pure. `YearEvidence` keeps full-year readings (330–395 days) in the currency the site shows, files each under the fiscal year the site would label it, and marks a filing's own year apart from its comparatives; a year is *covered* between the first and last own year the archive has. `VerdictPolicy` (`IVerdictPolicy`) gives the verdict; `IAuditRule` classes give causes; `Auditor` runs both per company and applies `audit-decisions.csv`; `AuditReport` writes the markdown; `SqliteAuditStore` keeps every run in `E:\CompanyPaisa\audit.db` (`runs`, `findings`), which is how "years gone since the last audit" is found. `AddAudit()` registers no HTTP client. |
| `tools/CompanyPaisa.Auditor` | `run` (all SEC companies: audit.db + `data/audit-report.md`), `run --tickers A,B` (console only), `show TICKER` (every year's verdict and what each reader saw), `fixture --tickers … --out` (freezes companies for the golden test). Reads `data/companypaisa.db` exactly as the API loads it (hand corrections and load-time cleanup applied), so it audits what visitors see. |
| `tests/CompanyPaisa.Audit.Tests` (102) | The policy, each rule, the auditor, decisions, report and store on hand-made cases; the golden set below. |

**The policy as built.** A filing's figure counts when reader B prints it or two readers agree on it (0.5% of the
larger, plus one unit). Ours is compared with every filing that has the year, so a later restatement verifies it
(Wells Fargo 2021: $21,548m as first filed, $22,109m restated in the 2024 10-K). Three verdicts were added to the
table above: **OtherLine** (ours is in the filing on a line the readers didn't take as headline, and the readers don't
agree among themselves), **Differs** (0.5–10% from the readers' agreed figure), **NotCovered** (a year before the
company's first archived annual report). When two readers agree, the gap to their figure is the verdict even if ours
appears on another line: Mastercard 2020 shows revenue before rebates ($23.6bn), the statement's net revenue is
$15.3bn. A revenue of 0 in a year that has net income but no revenue line is verified (decided 2026-11-28). Missing is
reported only from 2016 (`Audit:FirstYear`), where the site's SEC history starts.

**Rules as built.** A 1,000× or 1,000,000× units slip; a turned sign; revenue below net income for a non-lender (asked
of every figure, verified or not). Two rules recognise **our own decided policies** and mark the gap *by design*,
listed apart in the report: a lender's revenue (net interest plus non-interest income, decided 2026-11-09; any filing
tagging interest income makes a lender; a revenue of 0 or below is never by design), and net income as the
shareholders' share when the readers took the group's profit (decided 2026-11-28; ours below a profit, or a smaller
loss: a minority above the group's profit is no minority's doing). "Four quarters ≠ the year" was dropped: off-calendar
years made it flag correct figures, and the validator already checks quarters properly.

**First full run (2026-12-07, 3,934 companies).** Revenue: 30,230 of 33,497 published years inside the archive
verified (90.2%); net income: 32,899 of 33,499 (98.2%). Of the gaps, most revenue ones are by design (lenders): left
unexplained are revenue 111 Ballooned, 64 Shrunk, 132 Differs, 19 Disputed; net income 107 Ballooned, 62 Shrunk, 209
Differs, 5 Disputed; plus 642 Missing years and 26 Unsupported. These are the re-audit's worklist (CP-109).

**The golden set** (`Fixtures/golden.csv`): 56 figures of 42 companies, each checked by hand against the income
statement page in the archive, with what it prints; their readings and published figures are frozen in
`golden-companies.json.gz` (88 KB) so the test needs neither E: nor the network. 36 verified (Apple, Microsoft,
Amazon, JPMorgan, Goldman, Bank of America, Wells Fargo restated, Exxon, Walmart, Costco, Philip Morris, Tesla, Nvidia,
Coca-Cola, Home Depot, UnitedHealth, Pfizer, Netflix, Deere, Take-Two, Plexus, Under Armour, Camden, Canada Goose in
CAD, Tigo, a no-sales year), and 20 that are not: real errors in our data (Coherus 2023 and Bakkt 2022 revenue a
fraction of the statement's, INFQ, ENHA and QETA net income, Mastercard 2020 revenue and net income, Canada Goose 2025
net income being the group's profit against the 2026-11-28 decision, Capitol Federal's negative revenue), by-design
gaps (Sunstone, Acadia, Occidental, 1st Source, Riverview), Missing (Tigo 2021, Aurora 2026), Disputed (DDC 2023) and
Unsupported (Descartes 2022: that 40-F's XBRL tags only its cover page). Two are **known false flags**, kept so a fix
shows: Instil Bio 2025 (readers A and D take sublease income, printed below the operating loss, as revenue; ours 0 is
right) and L3Harris 2025 revenue (B and C read the full year with a quarter's start date, A has none; ours is right).

## As built: re-audit and stage 4 (CP-109, 2026-12-07)

Zee: "Start CP-109", then "go with stage 4, publish the readers' figure".

**Stage 4, publish.** `Auditor publish` reads companypaisa.db without filing figures, audits it, and writes the
`filing_figures` table (company, year, revenue and/or net income, the filing's sec.gov folder, a note naming the line,
the readers and what the import had). `SqliteDataStore.Read` applies the table as the data loads, after the hand
corrections (which win), and drops that year's four quarters only when they added up to the old figure and don't add up
to the new one. A re-import leaves the table alone. A gap is published only when:

- it is Ballooned, Shrunk or Differs, and the support is B plus one more reader (on a standard us-gaap or ifrs-full
  line), or any three readers (Instil Bio 2025, where A and D read sublease income, and Vroom 2024, where B and D read
  its own "CarStory revenue" line, stay out);
- it isn't by design, a lender's revenue, or ruled on in `audit-decisions.csv`;
- ours doesn't come from a filing that is no annual report. An 8-K or 10-Q recasting the year after a sale or spin-off
  is something the readers never read (DuPont 2018, Exelon 2019, Coherus 2023, Bakkt 2022, INFQ 2024): the finding is
  flagged *Recast* and kept for review;
- no later annual report gives the year another figure (Sphere 2021: $180.4m as filed, $814.2m after the MSG Networks
  merger, $647.5m after the 2023 spin-off). Which version a series shows is a decision, not a reading;
- for net income, the readers' line isn't the common shareholders' share after preferred dividends (UMH, Summit
  Hotels). Net income is the company's share before them (2026-11-28).

**Fixes found by the re-audit.**

- **IFRS net income** is now the owners' share (`ProfitLossAttributableToOwnersOfParent`) where the filing tags it:
  Canada Goose 2025 is C$94.8m, not the group's C$103.6m.
- **Company address:** since 2026-12-07 the SEC's submissions give an empty state for Canadian filers, with the province
  in `countryCode`. The importer had dropped Royal Bank, RBA, Ero and others; it now falls back to `countryCode`.
- **The audit window** is the last 10 years each company publishes (`Audit:HistoryYears`), not every year back to
  2016.
- **Lenders:** a company with SEC industry code 6000–6199 (Synchrony) or a non-interest income line (Arbor, TPG RE
  Finance) also counts as a lender. A broker whose statement prints revenue net of interest expense (Raymond James)
  matches that line by design.
- **The shareholders' share rule** also covers ours lying between the group's profit and the common shareholders' line,
  using headline readings only.

**Run 18 (2026-12-07, 3,932 companies).** Revenue 30,331 of 33,477 years verified (90.6%); net income 33,057 of
33,479 (98.7%). Stage 4 shows the filing's figure for 129 company-years (121 revenue, 9 net income). 77 findings are
flagged Recast. Still unexplained: revenue 22 Ballooned, 51 Shrunk, 56 Differs and 19 Disputed; net income 19
Ballooned, 34 Shrunk, 29 Differs and 5 Disputed; plus 562 Missing years.

## Decided: a recast year shows its latest version (CP-128, 2026-12-08)

Zee chose "Latest recast" over "as first filed" and "case by case". When a company recasts a year after a spin-off,
a sale or a merger, the site shows the newest version of that year, so recent years compare like for like. This was
mostly the site's behaviour already, because the importer takes the SEC's newest figure for each year. Older years
outside the recast window stay as filed, so a series can have a step.

- **Audit.** Our figure may come from an 8-K or 10-Q recast filed in the year of the latest annual report that gives
  the year, or later. Such a gap is *by design*, with the cause "a recast … (decided 2026-12-08)". This covers Coherus
  2023, Bakkt 2022, and INFQ, ENHA and QETA after their reverse mergers. The golden set now expects these as by design.
  If a later annual report gives the year again, the recast was superseded, and the gap stays open for review.
- **Stage 4.** When a later annual report restates the year, the site publishes the figure the readers agree on in the
  newest annual report that gives the year, with the same agreement rule (B plus one more reader on a standard line,
  or three readers). Sphere 2021 becomes $647.5m. The note says "the latest version (restated)".
- **Guards.** Nothing is published when the newest line has lost its scale (ours is 1,000× it: SUNation 2021's
  comparative is tagged $38,162 for $38.2m). Nor when the line is after preferred dividends, which now also covers
  `UndistributedEarnings…` (Summit Hotels 2022).
- **Run 20.** Revenue 30,407 of 33,477 years verified (90.8%); net income 33,065 of 33,479 (98.8%). Stage 4 shows
  the filing's figure for 211 company-years (197 revenue, 17 net income). Still unexplained: revenue 40 gaps and net
  income 59, plus 562 Missing years.

## Decisions taken (Zee, 2026-12-02)

1. **Archive location:** `E:\CompanyPaisa\archive` (setting `Archive:Root`).
2. **Depth:** annual reports first (10-K, 10-K/A, 10-KT, 20-F, 40-F, 10 years) plus company facts. 10-Q, DEF 14A and
   8-K 5.02 come in later batches.
3. **Publish gate:** report only. Gaps are listed, nothing is blocked.
4. **Order:** alongside Sprint 2 (the agent and console work).

Still open: **backup of the archive.** Until decided, none: every file can be downloaded again from the SEC, and the
catalog's checksums show if a re-download differs.
