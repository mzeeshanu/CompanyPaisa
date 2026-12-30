# ADR 0003 — An ingestion API that owns the database, and one installable Windows worker

- **Status:** Accepted, 2026-12-24 (CP-165). Zee: "Approve the design".
- **Epic:** E21 (CP-163). Changes parts of [ADR 0001](0001-ops-control-plane.md) (agent, installation) and [ADR 0002](0002-filing-archive-and-audit.md) (stage 4, publish).

## Context

Zee (2026-12-24): make the system more robust, API first and on SOLID and DI; keep it cheap; and "if I lose my PC today, it
should be just as easy as downloading the jobs on a new PC".

Today:

- The database (`data/companypaisa.db`, 51 MB) is committed to git and copied into the Docker image. **Every data change is
  a commit, a push and a redeploy.** GitHub refuses files over 100 MB.
- The jobs need this repository, git with push rights, the .NET SDK, PowerShell scripts and Python. The agent runs only
  while Zee is signed in.
- Some of what the jobs need exists only on the PC (see "What lives where").

What already helps: every importer builds a finished copy of the database, checks it with the site's own rules
(`DataRules.Check`) and swaps it in. The site reads the whole file into memory and can swap in a new one while running.

### Measured, 2026-12-24

Real versions of the database, compared row by row:

| Update | Rows changed (of 583,563) | Sent, compressed |
|---|---|---|
| Nightly SEC update (a trial covering two weeks) | 1,700 | **48 KB** |
| Monthly refresh of 2 December, every market | 18,804 | **598 KB** |
| The whole database, for comparison | all | 14.5 MB |

So the worker should send **only what changed**. It fits in one request, and one database transaction.

## Decision 1: three parts

```
 Any Windows PC                         Railway: one service (as today)              Cloudflare
 ┌────────────────────────┐   HTTPS    ┌──────────────────────────────────────┐
 │ CompanyPaisa Worker    │  outbound  │ Ingestion module ─▶ SQLite on volume │──▶ R2: backups
 │  schedule, all jobs    │───only────▶│        │ checks, one transaction     │
 │  working copy of the db│◀─snapshot──│        ▼                             │
 └────────────────────────┘            │ Website + public API (reads memory)  │──▶ page cache ─▶ visitors
                                       │ Ops console (as today)               │
                                       └──────────────────────────────────────┘
```

- **Not separate microservices.** A Railway volume attaches to one service, each extra service costs memory all month, and
  one person runs this. The parts are separate projects with their own interfaces, so one can be split out later.
- **SQLite on Railway's volume, not Cloudflare D1.** D1 would save cents, needs a second code base (Workers), and its free
  plan allows 100,000 written rows a day, fewer than one full load.

## Decision 2: the worker works on a copy and sends the difference

1. **Sync:** ask the API for the current revision. Download the snapshot if the local copy is older or missing.
2. **Run** the job on that working copy, exactly as the importers do now, including `--strict` validation.
3. **Compare** the copy before and after. The differences are the batch.
4. **Send** the batch with the revision it started from.

The importers barely change: only the last step does. A new PC needs no setup of its data, because step 1 downloads it.

**Rejected: each importer calls the API for each company.** Many more calls, half-finished updates visible in between, and
every importer rewritten.

**A batch** is compressed JSON lines: a header (schema version, base revision, job, worker version, counts, the reason), then
one line per change: `put` with the whole row, or `delete` with its key. A missing row is **never** taken as a deletion.

**Identity of each fact.** Checked on today's 583,563 rows; no key below has a duplicate.

| Table | Identity |
|---|---|
| companies | company |
| locations | location id |
| financials | market, company, period type, fiscal year, quarter |
| executive_compensation | market, company, person, year |
| people | person, market |
| new_executives | market, company, name, title, date announced |
| worker_pay | market, company, year |
| joining_dates | company, person |
| financial_corrections, filing_figures | company, fiscal year |
| extras, meta | key; market and key |
| **job_salaries** | none: a title can repeat in a city. The unit is **all rows of one company and source**, replaced together |
| filings | not sent. Rows carry the filing's address and the server keeps its own numbering |

Quarter is empty for annual figures, and SQLite treats empty values as different from each other, so the unique index uses
0 in its place. Company and person ids compare without regard to case, as now. The unique indexes are enforced in the
database itself, so a bug can't slip a duplicate past the code. Stable ids across products stay with CP-90.

## Decision 3: how a batch is applied

`PUT /ops/ingest/v1/batches/{batchId}`; the worker makes the id once and reuses it for every retry.

1. **Seen this id?** Same content: return the first result and change nothing. Different content: refuse (409).
2. **Based on the current revision?** If not, refuse (409). The worker syncs and runs again, so two PCs can't overwrite
   each other's work.
3. **Apply to a copy** of the database file, in one transaction.
4. **Check** the copy: the site's data rules, the unique indexes, the row counts in the header, and the **removal guard**.
5. **Swap:** the copy becomes the next revision, and the data loaded for step 4 becomes what the site serves. Then the
   Cloudflare pages are cleared.

If anything fails before step 5, the copy is thrown away: **a batch is saved completely or not at all**. The live file is
never written in place. One batch is applied at a time.

If the connection drops after step 5, the worker retries with the same id and gets the first answer.

**Removal guard.** Refuse a batch that removes more than 2% of a table's rows in a market, or more than 25 companies, unless
Zee allows that batch in the ops console. The December refresh removed 0.4% of the financials and 13 companies, so normal
updates pass. The list of new executives covers the last 18 months, so rows leave it every month: only its shrinking counts.
The nightly job's own, finer guard (CP-147) stays in the worker.

**Going back (CP-194).** The console lists the kept revisions and can publish one again. It becomes a new revision with the older
data: numbers never go back, so work that started from the data being left is refused, and workers download the new one like any
other. The older file is upgraded and checked like a batch, and the data being left is kept, so going back can be undone. A
revision is written under another name first, so a crash can't leave half of one.

**Record.** Each batch: time, worker, job, rows added, changed, unchanged and removed, and the result. Shown in the console.

### The API

All under `/ops/ingest/v1`, described with OpenAPI:

| Call | For |
|---|---|
| `GET /status` | Current revision, schema version, last batch per market |
| `GET /snapshot` | The current database, compressed |
| `GET /revisions`, `POST /revisions/{revision}/go-back` | The console, not a worker: the kept revisions, and going back to one |
| `PUT /batches/{id}`, `GET /batches/{id}` | Send a batch; ask what became of one |
| `GET /files`, `GET` and `PUT /files/{name}` | The worker's other files (Decision 5); a `PUT` names the version it replaces |
| `POST /leases/{group}`, `POST /leases/{group}/release` | Permission to run a kind of job, so two PCs never run it together |

Errors use the standard problem format with a fixed code. The worker retries on connection errors and 5xx, never on a
rejected batch. A batch is limited to 50 MB compressed, with a limit on its unpacked size, and is read as a stream; Cloudflare's
free plan stops at 100 MB.

**Schema changes.** The server upgrades the database when it starts and accepts the current and the previous batch version.
An older worker is told to update, and loses nothing: its batch stays on disk.

## Decision 4: one connection code per PC

- The API sits on `admin.companypaisa.com`, where the agent already connects. Two locks stay in place: Cloudflare Access at
  the edge, then a key for each PC that signs every request (ADR 0001).
- The console's **Add a PC** button shows one **connection code**, once. It holds the address, the PC's id, its key and the
  Cloudflare service token. Setup asks for that code: one paste, not four values.
- **Remove PC** cancels its key at once. A lost PC never had a database connection, a git login or a Railway login.
- The Cloudflare token is shared by all PCs, so after a loss it should be replaced as well. The runbook will say how.
- Signing must cover the compressed bytes and work on a stream. Today the server reads the whole body as text.
- **Correction to ADR 0001:** it says the server stores only a hash of each key. As built, `ops.db` stores the key itself,
  because checking a signature needs it. So `ops.db` stays private to Railway: R2 gets a copy without the keys, and a
  restore means making new ones.

## Decision 5: what lives where

| What | Today | After |
|---|---|---|
| Published database | git | Railway volume; copies in R2; a working copy on each PC |
| Lists found by jobs (company sites, positions, categories, job boards, market lists, postcodes) | git, changed by the jobs | Server `files`; copies in R2 |
| Hand-made lists (corrections, audit decisions, overrides, aliases) | git | **Stay in git**, reviewed, and shipped inside the worker |
| Run reports, validation report, audit worklist | git; the console reads them from the image | Server `files` |
| **Job-ad history** (49 MB, 9 MB compressed) | This PC only | Server `files` after each run; copies in R2 |
| Console decisions and run history (`ops.db`), analytics | Railway volume | Same, plus copies in R2 |
| SEC archive, `facts.db`, `audit.db` | `E:\CompanyPaisa` | Same. Can be downloaded and rebuilt; backup is CP-118 |
| Figures read from the annual reports (`data/cache/edgar`) | This PC only | Server `files`; copies in R2 |
| Download caches | The project folder, inside OneDrive | The worker's data folder; can be downloaded again |
| Agent run history (`agent.db`) | This PC | Same; the console keeps a summary |
| SEC contact email, PC key | Settings on this PC | Typed or pasted at setup |

Lists that people also edit by hand (company sites, job boards) are a mix. Their hand edits move to an overrides file in
git, so a job can never undo one.

**Backups to R2:** the database once a day, after the nightly update: 7 daily, 4 weekly and 6 monthly copies. At
14.5 MB each, that is about 250 MB of the free 10 GB. A failed or old backup raises an alert in the console. Railway's own
snapshots stay, but they disappear with the volume.

## Decision 6: one Windows worker

- One program with its own scheduler and every job inside it: no git, .NET SDK or PowerShell scripts. The job list, options,
  one-SEC-client rule, catch-up of missed runs and console reporting carry over from the agent.
- **It runs as a Windows service, so nobody has to be signed in.** ADR 0001 chose a sign-in task because the jobs used Zee's
  account and its git login. The worker needs neither, so it can use a restricted built-in account with no password.
- **Settings** are in one file: data folder, schedules, markets, job options. Secrets are encrypted by Windows for that PC.
- **Setup** asks for the connection code, SEC contact email and data folder, tests all three, and starts the service. It
  can also read a settings file, for an unattended install.
- **Python:** the monthly refresh needs EdgarTools, so the installer carries its own Python until CP-115 replaces it.
- If the server can't be reached, finished batches wait on disk. If the revision has moved on by then, the job runs again
  from the new one.

**Code shape**, following the rules in `architecture.md`:

| Project | Holds |
|---|---|
| `CompanyPaisa.Ingestion` | Batch format, fact identities, results and refusals; ports `IDataSetIngestor`, `IBatchJournal`. Shared by both sides, no storage |
| `CompanyPaisa.Ingestion.Sqlite` | Compare two copies into a batch; apply a batch all or nothing; revisions and journal |
| `CompanyPaisa.Worker` | Host, scheduler, jobs behind one `IJob` interface, API client |
| `CompanyPaisa.Backups` | Daily backups, proven by reading them back, and how long they are kept |
| `CompanyPaisa.Archive.S3` | The bucket behind `IBlobStore` (Cloudflare R2) |
| Existing `Api`, `Data.Sqlite` | Endpoints; snapshot swap |

Jobs publish through one port, `IDataSetPublisher`, with two adapters: today's local file, and the ingestion API.

## Moving over, with a way back at each stage

| Stage | Tickets | The live site | Way back |
|---|---|---|---|
| A. Build the API, keys, volume storage and backups | CP-166, 119, 167, 168 | Unchanged; the API is off | Leave it off |
| B. Send every update both ways and compare | CP-169, 158 | Still uses git | Turn off the second route |
| C. The site reads the volume | CP-170 | Switched, after Zee's OK | One setting returns to the copy in the image |
| D. Database leaves git | CP-20 | No change | Restore from R2 |
| E. Worker and installer | CP-171, 172 | No change | The old agent still works |
| F. Lost-PC drill, retire the old setup | CP-173 | No change | — |

- Stage C starts after one full refresh and five nightly updates gave identical data by both routes. The git route keeps
  running for two weeks after it, so the copy in the image never falls far behind.
- Stage C is one setting, `DataSource:Provider` = `Published` (steps in `deployment-railway.md`). Measured on 24 December
  2026 in the Linux image with real data: 339 MB after an update and 300 pages, against 351 MB reading the image's copy;
  no page failed during an update; 2,500 pages were identical.
- **One pull request per stage**, not one for the whole epic: each has to be live before the next can start. This is an
  exception to `development-workflow.md`.
- **First start:** if the volume has no database, the server fills it from the newest R2 copy, or from the image when there is none.
  Built 27 December 2026 (`DatabaseRestore`), for the workers' files too.

## Cost

About 25 cents a month at most: volume space, and a few minutes of extra CPU and memory a month. That holds only if the
server gives back the memory an update and a backup use: kept until the next restart, 200 MB would cost about $2 a month
at Railway's $10 per GB (CP-176, under stage B). R2 stays inside its free allowance. Data updates stop causing deploys, and with them the few
seconds of downtime each one has.

## Risks

| Risk | Answer |
|---|---|
| Memory while two copies of the data are loaded (about 100 MB more for a moment, estimated) | Load the new copy once and use it for both the check and the site. Measure in CP-166 before going live |
| Volume fills up | Keep the last 3 revisions (about 150 MB); alert on free space. Check the volume's real size first |
| The volume is lost | R2 copies; the restore is tried before stage C, not after |
| A worker sends bad data | Strict checks on the PC, rules and removal guard on the server, and one click back to an earlier revision |
| Railway is down | Batches wait on the PC; Cloudflare keeps serving the pages it has |
| Two PCs | Leases stop double runs; the revision check protects the data even if a lease fails |

## Stage D in detail: the database leaves git (CP-20)

**Approved 29 December 2026** (Zee: "Approve the plan").

**The switch already exists.** `tools/install-agent.ps1 -DataFolder <folder>` turns today's agent into the worker of CP-171: its jobs
download the published data, change the copy, check it and publish through the ingestion API. `send-data` is not among them, so
nothing makes the server equal to `main` any more. Visitors see an update when its job ends, about 9:35 pm instead of 1:00 am.

| Step | What | When | Way back |
|---|---|---|---|
| 1 | Code for what is missing (below). Nothing changes yet | Before the switch | — |
| 2 | Trial on Zee's PC, publishing nothing: a nightly update and a full refresh by the worker, compared with today's | After the refresh of 31 December is checked | — |
| 3 | Switch Zee's agent to the worker. The copy in git stays, but stops changing | Zee's OK, once step 2 matches | Get the published data, commit it, then `-DataFolder ""` |
| 4 | Take the database, found lists and reports out of git and the image; remove the old scripts and `send-data` | Zee's OK, after a week of good nightly updates | Restore from R2, or go back in the console |

**Changes the rule above** that the git route runs for two weeks after stage C. Its purpose was a fresh copy to fall back on. The
server now keeps its last versions (CP-194) and R2 has daily copies, both tried.

**To build in step 1**

- **A command to get and publish the data by hand,** for work done in the repository: reviews, corrections, the Pakistan import and
  `Auditor publish`. It uses the publisher the jobs use, with the same strict checks, and refuses if the data moved on since it was
  downloaded. The local `data/companypaisa.db` is then a download that git ignores.
- **The site without a database in the image:** the server uses its volume, then R2. With neither it is unhealthy and says why, so
  Railway doesn't put it live. In a fresh clone the message names both ways on: download the data, or use the sample workbook.
- **The worker's names for the lists it fetches** can't come from the shipped files once those are gone from git.

**Built 29 December 2026 (step 1):** `tools/data.ps1 get` and `publish` (`LocalData` in the agent), the message above, and the list names
in `JobFiles`. A worker that finds one of the found lists neither here nor on the server refuses to publish. Tried locally with the full
data: get in 5 s; one changed company checked, published and on the site in 56 s; work from an older revision refused; the site
built without the database, lists and reports loaded all 5,964 companies from its own file.

**What leaves git in step 4**

| Leaves | Stays |
|---|---|
| `companypaisa.db` | Everything kept by hand: corrections, audit decisions, category overrides, related companies, offices, aliases, tax rules |
| Lists jobs find: websites, positions, categories, job boards | Company lists in `data/curated`, as a start for a new server |
| Import, validation and audit reports | Postcode tables: the site reads them from the image. A refresh that changes one says so, and it is committed by hand |
| | The sample workbook |

No overrides file is needed yet: on 29 December 2026 no row of the websites or job boards lists was marked as set by hand.

**Downloads.** The worker needs its own cache: about 24 GB, copied to its data folder on E:, which has 2.7 TB free. Without the copy the
first refresh would download it all again. This also takes the cache out of the OneDrive folder; the old one stays until Zee says otherwise.

**The history stays as it is.** 34 versions of the database take 118 MB of the repository's 190 MB. Removing them means rewriting
`main` and every old link to a commit, to save space that no longer grows. It wouldn't make the data private either: the
repository has been public.

## Still open

1. **Should the repository become private?** It holds the full database today. Stage D stops adding data, but the old
   versions stay in its history. Recommendation: decide at stage D, together with cleaning the history. Going private
   sooner protects the data sooner, but first check that the GitHub plan then still covers branch protection and enough
   minutes for the checks.

## As built: the ingestion API (CP-166)

Off by default (`Ingestion:Enabled`); the addresses don't exist until it is on. Files and leases come with their own tickets.

- **Record of batches:** applied batches are recorded inside the database file, so data and record change together. Every
  attempt, refused ones too, is in `companypaisa.db.journal` beside it.
- **Signing a large body:** the worker sends the body's SHA-256 in `X-Agent-Content-SHA256` and signs that. A stranger is
  turned away before uploading; the server then checks the body against the hash.
- **Removals:** more than 2% of a table's rows in one market (at least 25), or more than 25 companies, waits for
  `POST /batches/{id}/allow-removals` by a signed-in person. The OK covers that exact batch only.
- **Measured** on Zee's PC with the full refresh of 2 December 2026: 7,684 changes, 2.8 MB sent, 21 s to apply, every table
  equal row for row afterwards, a repeat answered in 0.2 s. The applying process peaked at 313 MB on its own, mostly from
  loading the result to check it. On Railway that comes on top of the site's own memory, so measure it there before
  switching on.
- The unique indexes add 19 MB to the 50 MB file.

## As built: sending both ways (CP-169, stage B)

- **One job, `send-data`** (daily at 08:00 UTC, before the server's backup), instead of a second publish step in each
  importer. It reads `data/companypaisa.db` from `origin/main`, which is where every update ends up, and never from the
  working folder. It runs after the git route and apart from it, so its failures can't hold up the live site.
- **No list of unsent batches.** Unsent changes are still a difference the next day, so they go then. During a run it
  retries for about 8 minutes on lost connections and 5xx answers, never on a refusal.
- **The batch id comes from the content**, so the same changes keep their id in a later run and an OK given in the
  console still counts.
- **The comparison:** after sending, it downloads the new revision and compares it with `main` table by table. Any
  difference fails the run.
- `IDataSetPublisher` is the port. The importers still write a local file; they move to the port in stage E.
- **Measured** on Zee's PC against a local server, 2 to 24 December 2026: 4,245 changes, 221 KB, 57 s in all; 13 s when
  nothing changed. The server peaked at 463 MB.
- **Row order differs** between the two databases, because changed rows keep their place. The site read
  rows in stored order, which decided ties: which id a merged person kept, which filing a year came from, how equal rows
  were listed. Settled (CP-175): every table is read in the order of what identifies its rows, and merging has its own
  rules for ties. Checked on the 24 December data with 42,197 addresses of the site and its API: identical from `main`'s
  database and from a copy with every table shuffled.
- **Switching on, in this order:** `Ingestion__Enabled=true` on Railway, then the new agent on the PC. The other way
  round, `send-data` fails every day saying the API is off.
- **Switched on** in production on 24 December 2026, with the new agent on Zee's PC the same evening.
- **Memory (CP-176).** Checking an update loads a second copy of the data, and .NET kept that space: Railway went from 303
  to about 536 MB and stayed there. The server now gives it back when the work ends. Measured in Linux containers with the
  December changes: 461 MB before the fix, 270 MB after, against 335 MB just after starting.
  Railway still rose from 327 to 460 MB with the first scheduled update. Two causes were left: Linux keeps the files it
  copied (`FileCache` now lets them go), and the daily backup kept its packed copies. Measured in Linux containers after one
  update and one backup: 417 MB before, 222 MB after, against about 215 MB just after starting. Not yet seen on Railway.

## As built: a worker without the source code (CP-171, first part)

- **The agent became the worker**, instead of a new `CompanyPaisa.Worker` project: scheduler, catch-up, console reporting and
  one-SEC-client rule are already there. `Agent:DataFolder` decides: set, the jobs are `WorkerJobs` and publish through the
  ingestion API; blank, they are `RepositoryJobs`, today's scripts. Ids, schedules and options are the same.
- **The importer stays a program of its own**, shipped inside the worker's folder, rather than running inside the worker:
  cancelling it is certain and its memory is gone when it ends. `COMPANYPAISA_DATA_ROOT` tells it where `data/` is.
- **Each job starts from the published data:** download it, run the importer on that copy, run the strict checks, send what
  changed. If the published data moved on meanwhile, sending would undo the newer change, so it is refused (on the PC and on
  the server) and the job runs once more from the newer revision.
- **Lists:** the ones kept by hand (corrections, audit decisions, categories, related companies, offices) always come from the
  worker's version. The ones the importer adds to (websites, postcodes, job boards) come from the server's `files`; the
  shipped ones are only a start for when the server has none.
- **Not a cache after all:** `data/cache/edgar` holds the figures EdgarTools read from the annual reports (4,030 files,
  0.3 MB compressed). The nightly job prefers them, so without them it would publish other numbers. A worker that lacks
  them refuses to publish SEC figures. They are in the server's `files` now (CP-179), next to the job-ad history.
- **Building it:** `dotnet publish tools/CompanyPaisa.Agent -c Release -r win-x64 -p:Worker=true -o <folder>`. About 195 MB,
  with .NET inside. The build leaves out this PC's private settings, and stops if any got in.
- **Tried on 25 December 2026** on this PC, in a folder without the source code and with an empty SEC cache, against a local
  server holding the data from before that night's update: 183 companies read in under 6 minutes, 1,469 changes published, and
  no difference in any table from what the nightly job had published. `data/cache/edgar` was copied in by hand.
- **Don't switch it on before stage D.** Until then `send-data` makes the server the same as `main` every day, and would undo
  what a worker published.
- **All of it is built now,** below: the monthly refresh, two PCs taking turns (CP-180), encrypted keys, and running as a service (CP-172).

## As built: the server's files (CP-179)

- **One SQLite file beside the database** (`{DatabasePath}.files`) holds them all, whole, the latest version of each. The
  daily backup takes and proves it like the others, as `files`; earlier versions are in those backups. The server doesn't
  look inside, except that the console shows a stored report instead of the one in the image.
- **Which:** `annual-reports` (`data/cache/edgar`, one zip), `job-ads` (`postings.db`), the lists the importer writes, and
  the reports. `JobFiles` names them. Lists kept by hand never go there.
- **A version is the hash of the bytes.** A new one names the version it replaces and is refused if that isn't the stored
  one. It is also refused if it is less than half the size of the stored one (`Ingestion:MinFilePercent`; 0 lets one through).
- **Before a job** the worker downloads what is newer, so what a failed job left in a list is gone. **After it** the
  worker sends what changed. What couldn't be sent stays and goes after the next job. A check sends only its reports,
  also when it finds errors; a trial sends nothing.
- **Job ads can't be read again once they close.** So the history is also sent after a failed job, and if it changed both
  here and on the server, this PC's copy is set aside instead of overwritten.
- **Before stage D**, `send-data` also sends the two things that are on Zee's PC only: the annual reports and the job ads.
  That PC makes them, so its version always counts. This starts once the server and then the agent are updated.
- **Hand edits of mixed lists** (company sites, job boards) get their overrides file in stage D, when those lists leave git.
  Until then git has them.
- **Tried on 25 December 2026** against a local server: this PC's two things sent in 7 s (10.6 MB), 1 s when nothing changed.
  Then the nightly update on a worker with an empty data folder: 1,469 changes published and no difference in any table from
  what the nightly job had published. A second empty folder then had the same data and lists.
- **In production since 25 December 2026:** the 1:00 am run of 26 December stored both, and the backup an hour later has them.

## As built: keys encrypted by Windows (CP-171)

- **The agent does it itself when it starts:** a signing key or Cloudflare secret that is still plain text in
  `appsettings.Local.json` is replaced by `windows-protected:…`. So setup, a hand edit and an older file need nothing special,
  and today's agent gets it too. Other settings, the SEC contact email among them, stay readable.
- **For the account, not only the PC** (DPAPI, current user): a copy of the file is useless on another PC or to another account.
  It doesn't stop a program that runs as the same account; nothing on the PC could.
- **Only the one agent that may run does it** (`SingleAgent`), or another account's copy would encrypt the keys for itself.
- **Never a lost key:** each is decrypted again before the file is replaced, whole. If that fails, the file stays as it was, the
  log says so and the jobs run on.
- **A key that can't be decrypted** counts as missing: the agent says so in its log and runs its schedule without the console.
- **Consequences:** a new PC, a reset of the Windows password by an administrator, or going back to an older agent needs new keys.
  So does moving to the service, which has an account of its own: its setup (CP-172) has to take the connection code again.

## As built: the monthly refresh in the worker (CP-171)

- **Python comes along:** publishing the worker copies the pinned environment of `tools/edgar/run.ps1` and the Python it was made
  with into `edgar/` (`tools/edgar/bundle.ps1`, 256 MB). It loads nothing from outside that folder, so the PC needs no Python.
- **Same steps and order as `refresh-data.ps1`,** with one strict check at the end instead of one before the salaries. Without
  Pakistan, as there.
- **`edgar-annual-reports`** fills the server's `annual-reports` if it ever has none. It changes no figures itself.
- **Time limit 10 hours,** for today's agent too. It was 4 hours, and the refresh of 2 December took 4 h 16 min outside the agent: the
  first one run by the agent, on 31 December, would have been stopped before it published.

## As built: two PCs take turns (CP-180)

- **A worker asks the server before each job** and says every 2 minutes that it is still busy. While another PC has the turn it
  asks again every 30 seconds. One turn for all jobs that change the data (`sec`), as on one PC.
- **A scheduled run is done once.** Both PCs keep the same schedule; the second finds the run done and skips it. If the first
  failed or was cancelled, the second does it. Runs a person starts are never skipped, and don't stand in for a scheduled one.
- **A PC that goes silent** loses its turn after 10 minutes (`Ingestion:LeaseMinutes`). When it is back and another PC took over, it
  stops its job. Should both have run for a moment, the check on the revision still protects the data.
- **The turn belongs to a run, not to a PC,** so two PCs with the same settings by mistake take turns too. The price: after a crash
  the same PC waits up to 10 minutes.
- **After days off** the run that is due is the last one missed, not the first; otherwise it could look done.
- Kept in `{DatabasePath}.leases`, so a deploy in the middle of a job changes nothing. No backup: it is worth nothing a day later.
- Only for the worker without the source code. Today's agent doesn't ask, and there must be only one of it.

## As built: the installer and the Windows service (CP-172, rest of CP-171)

- **One file, `CompanyPaisaSetup-<version>.exe`,** with the worker, the importer, the lists and the annual-report reader in it.
  Built by `tools/build-installer.ps1` with what the repository already needs: no installer product, nothing to license.
- **Setup only asks and unpacks.** It is a small .NET Framework program, which every Windows 10 and 11 has. The work is
  `CompanyPaisa.Agent.exe setup install` of the version it holds, so it is tested with the rest of the worker. Answers go in
  over standard input: a command line can be read by every program on the PC.
- **It asks three things:** the connection code, the contact email for the SEC, and the data folder. All are tried before
  anything is installed: a signed request to the server, the free space (at least 5 GB; a note below 40), and that the folder is
  on a disk of this PC and not in OneDrive. An update asks nothing and keeps the settings.
- **The connection code** (`cp1.…`) holds the address, the PC's name and key, and the Cloudflare token when the server knows it
  (`Ops__WorkerAccess__ClientId` and `ClientSecret`). Without those two, setup asks for the token. The console shows the code
  once, where it makes a key. It is a secret. Setup refuses one that points to an address without https.
- **A service under an account of its own,** `NT SERVICE\CompanyPaisaWorker`: no password, no administrator rights, nobody has to
  be signed in. It may read its settings and change its data folder. Windows restarts it a minute after it stops by itself.
- **Keys are encrypted for the PC** instead of one account, as setup writes them and the service reads them. Only
  administrators and the service can open the file, `C:\ProgramData\CompanyPaisa\CompanyPaisaWorker\appsettings.Local.json`.
- **Everything the worker makes is in the data folder:** downloads, `agent.db` with the run history, the copy of the database.
- **Each version has a folder of its own** in `C:\Program Files\CompanyPaisa\CompanyPaisaWorker`. An update points the service to
  the new one, waits until it has run for 10 seconds, and otherwise goes back to the version before it, with its settings. The
  previous version stays; older ones are removed.
- **It never stops a running job.** The worker holds a file (`job-running`) open while one runs, and setup refuses until it ends.
- **The installer is private (CP-210).** It is in the backups' bucket and only comes out through the console, for somebody signed
  in: no public link, no GitHub release. Each download is in the audit log. Uploading takes the sign-in too, not a PC's key, so a
  lost PC can't leave a changed installer for the next one.
- **It is stored in parts of 8 MB,** because Cloudflare takes no upload over 100 MB and the server shouldn't hold 157 MB in memory.
  A version is offered only once all of it was read back with the right SHA-256, and never changes. The newest three are kept.
- **One worker per PC still holds.** Setup finds the sign-in agent of `install-agent.ps1`, also when it is stopped, and removes it
  only if asked. It is switched off while the worker is installed, put back if that fails, and never stopped during a job. Its
  settings and run history stay.
- **Removing it** (Installed apps, or *Remove* in a newer setup) takes the key with it and leaves the data folder, unless asked. The key still has to be
  cancelled in the console.
- **Not signed:** Windows shows "Windows protected your PC" for a file downloaded with a browser; More info, Run anyway. A
  certificate costs a few hundred dollars a year, for one user. The build prints the file's SHA-256 to compare.
- **Trying a setup beside the real worker:** `/instance <name>` gives it a service, folders and settings of its own.
