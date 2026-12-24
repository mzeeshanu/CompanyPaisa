# CompanyPaisa architecture overview

One page for the whole system. The decisions behind it are in the ADRs; this page only shows where each part runs, in
which language, and why. Updated 2026-12-03.

## Where things run: lean cloud, heavy work off the cloud

![Hosting](diagrams/hosting-architecture.svg)

| Layer | Runs on | Cost | Language / technology | Job |
|---|---|---|---|---|
| Edge | Cloudflare | free tier | configuration only | Caches pages, signs Zee in to the console (Access), challenges scrapers |
| Website + API | Railway, one small service | paid, kept small | C# (ASP.NET Core, .NET 10); React + TypeScript built into it | Serves pages and the /v1 API from a read-only SQLite file |
| Ops control plane | same Railway service, under `/ops` | none extra | C# | Holds job status and commands only; never imported data (ADR 0001) |
| Jobs agent | Zee's PC, or any box later | free | C# (.NET Worker Service) | Runs every job on its schedule; calls out only, never accepts connections (ADR 0001) |
| Data pipeline | wherever the agent runs | free | C#; one Python reader (EdgarTools) | Archive → Extract → Audit → Publish (ADR 0002) |
| Other importers | wherever the agent runs | free | C# | UK, EU, Australia/NZ, salaries, job ads |
| Filing archive | `E:\CompanyPaisa\archive` | free | files + SQLite catalog | Every SEC filing we read, immutable and checksummed |

Why it can move off the PC: the agent only calls out, and storage sits behind `IBlobStore`. A rented server or an object
store (for example Cloudflare R2) is a new host or a new adapter, not a redesign.

## How a number reaches the site: the verified data pipeline

![Pipeline](diagrams/data-pipeline.svg)

1. **Archive** (`src/CompanyPaisa.Archive`) is the only part that talks to the SEC. Files are never changed once stored.
2. **Extract** reads the archive with the network blocked, through three readers that share no code.
3. **Audit** gives every published figure a verdict, with the filing as evidence. Report only, for now.
4. **Publish** writes `data/companypaisa.db`, which ships to Railway by `git push`.

## Code rules (everywhere)

- SOLID; dependency injection composed once per host (`AddFilingArchive()` and the like).
- Functional core, imperative shell: readers, rules and verdicts are pure functions; files and network only at the edges.
- Ports and adapters for anything swappable (storage, analytics, edge cache), each adapter proven by shared contract tests.
- Unit tests for each pure piece, functional tests on frozen real samples, and no test touches the network.

## Records

- [ADR 0001: ops control plane, agent, sign-in](adr/0001-ops-control-plane.md) (epics E09–E11)
- [ADR 0002: filing archive and audit engine](adr/0002-filing-archive-and-audit.md) (epic E18)
- [ADR 0003: ingestion API and one Windows worker](adr/0003-ingestion-api-and-worker.md) (epic E21) — **accepted, being built**; this page shows the system as it runs today
- Hosting split and moving work off the PC (epic E19)
- [Functional requirements and decisions log](functional-requirements.md)
