# ADR 0001 — Ops: a control plane on Railway, an outbound-only agent on Zee's PC, and Cloudflare Access sign-in

- **Status:** Accepted, 2026-11-29 (CP-61). Zee: "go with your recommendations".
- **Epics:** E09 jobs agent (CP-52), E10 console (CP-53), E11 ops security (CP-54). Later feeds: E12–E14 (CP-55..57).

## Context

Data jobs run on Zee's PC. The SEC, UK, EU, ANZ and salaries imports take minutes to hours and need the local caches.
Today one Windows scheduled task runs `tools/refresh-data.ps1` monthly. It imports, validates, commits `data/` and pushes,
and Railway redeploys. Nobody can see what ran or when the next run is, or start a job without a terminal.

Zee wants:
- a private console, at poweruser.companypaisa.com, that shows the last run, the next run and the logs, and starts jobs ad hoc;
- room for more services later: SEC filings as they land, company news, political and geopolitical news;
- a platform whose data later feeds investment engines and a career portal;
- strong protection: "so that not anyone on internet can steal this info and start spamming our APIs".

Constraints:
- The PC is often off or asleep.
- It sits behind a home router.
- It must never accept inbound connections.
- Hosting stays lean (E01), so no new paid services unless they're needed.

## Decision 1: the console talks to a control plane on Railway; the agent calls out

```
 Zee's browser ──HTTPS──▶ Cloudflare Access ──▶ Railway: CompanyPaisa.Api  (/ops/*, host poweruser.companypaisa.com)
                          (email login,             │  ops.db on /data-volume: agents, jobs, runs,
                           only Zee's address)      │  commands, audit log
                                                    ▲
 Zee's PC: CompanyPaisa.Agent (sign-in task) ───────┘  outbound HTTPS only: heartbeat, fetch commands, report runs
   ├─ job catalog (the only things it will run)
   ├─ scheduler (owns the schedules; runs with or without the internet)
   └─ agent.db: run history and full logs (the source of truth)
```

**Control plane**
- It is a module of the existing API, so there's no new Railway service. A separate service is possible later, without
  changing the protocol.
- Its endpoints sit under `/ops/` and answer only on the host `poweruser.companypaisa.com`. Any other host gets a 404,
  including companypaisa.com and the `*.up.railway.app` address.
- State lives in its own SQLite file, `ops.db`, on the volume the analytics file already uses.
- It holds only status: agents, the catalog each agent reported, runs, a capped log tail per run (last 200 lines),
  pending commands and the audit log. Imported data never passes through it; publishing stays git push → deploy, for
  now (see CP-20).

**Agent**
- A .NET Worker Service (CP-62) running under Zee's own user account, not SYSTEM. *Changed 2026-12-22 (CP-146):* it is
  installed as a scheduled task that starts at sign-in (`tools/install-agent.ps1`), not as a Windows service. A service
  under a user account needs that account's password stored; the task doesn't. The cost is that jobs run only while Zee
  is signed in; a missed run is caught up at the next sign-in.
- One agent runs per PC. A second copy, or one running as SYSTEM, logs why and stops (`SingleAgent`). Each account has
  its own `agent.db`, so two copies could otherwise run the same job, and two SEC clients, at once.
- Every 20 seconds it sends a heartbeat (version, catalog hash, running jobs, next run of each schedule) and collects
  pending commands. It reports each run's start, progress, log tail and result.
- If the control plane is unreachable, it keeps running its schedules and catches up on the reports later.

**Job catalog, with no free-form commands (CP-63)**
- Each agent declares its jobs: id, the command it runs, the options it allows (typed, with allowed values),
  a concurrency group (for example "one SEC client at a time") and a timeout.
- The only commands the control plane can send are "run job X with these options", "cancel run Y", and later "pause or
  resume schedule Z".
- The agent checks every command against its own catalog. If the control plane were taken over, the worst it could do
  is start or stop catalogued jobs. It could never run a shell command on the PC.

**Schedules (CP-64)**
- They live in the agent's configuration, not on Railway, so they run while the internet or Railway is down.
- The console shows each schedule's next run as the agent reports it.
- A run missed because the PC was off runs once when the PC comes back.
- The agent replaces the Task Scheduler entry (CP-67).

**Run history (CP-65)**
- `agent.db` (`%LOCALAPPDATA%\CompanyPaisa\agent.db`) keeps every run and its full log, and is the source of truth.
- The control plane mirrors runs and log tails for the console.
- The console shows "agent offline since …" when heartbeats stop.

**Rejected: (B) a Cloudflare Tunnel to an API on the PC.** It needs less code, but the console is dead whenever the PC is
off, and the thing exposed to the internet is an API on the home PC rather than a status store.

## Decision 2: Cloudflare Access for people, separate credentials for agents

**Zee (the console)**
- A Cloudflare Access application covers all of `poweruser.companypaisa.com`. Its one policy allows only Zee's email
  address, which signs in with a one-time code by email or with Google.
- The session lasts 24 hours.
- Cloudflare stops everyone else before Railway sees the request, so there is no password to leak, phish or brute-force.

**Behind Cloudflare, so a request that skips it is refused**
- The API checks the `Cf-Access-Jwt-Assertion` token on every `/ops/` request from a person. It checks the signature
  against the team's published keys, the audience (the application's AUD tag), the expiry and the email.
- A request without a valid token gets a 403, even if it reaches Railway directly.

**Actions that change things (run, cancel, pause): a passkey step**
- Zee registers a passkey once (WebAuthn). Each changing action needs a fresh passkey approval, valid for 10 minutes.
- So a stolen Access session cookie can look but can't run anything.
- This needs a WebAuthn library (for example Fido2NetLib). Installing it needs Zee's permission when that ticket starts.

**Agents (not people)**
- An agent can't do the email sign-in, so it gets a Cloudflare Access **service token** (`CF-Access-Client-Id` /
  `-Secret`). That gets it past the edge.
- It also has its own key in the app. Each request is signed with HMAC-SHA256 over the method, path, timestamp,
  nonce and body hash. Requests older than 5 minutes, or with a nonce already used, are refused.
- The control plane stores each agent's key itself, because checking a signature needs it (corrected by ADR 0003, decision 4),
  so `ops.db` must stay private to the server. Keys can be rotated and cancelled from the console.
- Each agent sees only its own commands.

**Everything else (E11)**
- `/ops/` has its own rate limits.
- Every action by a person or an agent goes into the audit log (who, what, when, from where), which the console shows.
- Secrets live in Railway variables and in the agent's user-protected config (Windows DPAPI), never in git.
- The existing `/admin` analytics page, which uses `X-Admin-Key`, moves behind the same Access application later.

**Rejected: a password stored by the app.** It is one more secret to protect, it can be phished, and it needs lockout logic.

## How this grows

- **More agents.** Each agent (another PC, a small cloud box for news polling) has its own id, key, catalog and
  schedules. The control plane is keyed by agent id and job id, and the console lists agents, then jobs.
- **New services (E12–E14).**
  - A new feed (SEC filings as they land, company news, geopolitical news) becomes a job, or a set of jobs, in a catalog.
  - Its output goes to the data platform (E15), not to the control plane.
  - Near-real-time feeds can run as long-running jobs that report progress like any other.
- **Data for other products (E15–E17).** Investment engines and the career portal read through the versioned public
  data API, with its own keys. They don't go through `/ops/`, which stays a private operations surface.

## Consequences

- One app now serves the public site and a private surface. Requests are split by host and by the Access check. Tests
  must show that `/ops/` returns 404 on the public hosts and 403 without a valid token.
- Zee has to set up Cloudflare once: the Access application, the email policy, a service token for the agent and a DNS
  record for `poweruser` pointing at Railway (CP-75). Zee also installs the agent service.
- If Railway is down, the jobs still run. Only the console is blind until it returns.
- Ops data lives in its own file, so it can't disturb the public data or analytics.
