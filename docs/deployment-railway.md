# Deploying CompanyPaisa to Railway

CompanyPaisa deploys as **one Railway service**: a Docker image containing the ASP.NET Core API with the
React website in `wwwroot`. Railway builds it from the repo's `Dockerfile` (it uses one whenever it finds it at the top of the repo).

## What's already set up

| File | Purpose |
|---|---|
| `Dockerfile` | 3 stages: Node builds the website → .NET SDK publishes the API (+ data files) → small ASP.NET runtime image |
| `.dockerignore` | Keeps bin/obj/node_modules/tests out of the build |
| `.railway/railway.ts` | The Railway settings in writing: Dockerfile, health check on `/health`, volume, domains ("Railway settings in the repo" below) |
| `appsettings.Production.json` | Data paths inside the container, trusts Railway's proxy headers |
| `Program.cs` | Listens on Railway's `PORT` (IPv4 + IPv6); forwarded headers so rate limits see real visitor IPs and https is detected |
| `CompanyPaisa.Api.csproj` | Workstation GC with conserve mode 9: the heap hands memory back (≈325 MB instead of ≈425 MB). Override with the `DOTNET_GCConserveMemory` variable (0–9) |

## First deployment

1. **Push the repo to GitHub** (needs Git installed).
2. In Railway: **New Project → Deploy from GitHub repo** → pick the repo. Railway finds the `Dockerfile` and builds it.
   Then set the health check and volume from `.railway/railway.ts` (below).
   (Alternative without GitHub: install the Railway CLI and run `railway up` from the repo root.)
3. **Variables** (service → Variables). Double underscore `__` means a nested setting:

   | Variable | Example | Notes |
   |---|---|---|
   | `ASPNETCORE_ENVIRONMENT` | `Production` | Already set in the image |
   | `Api__Keys__0__Name` | `my-other-app` | One entry per external app |
   | `Api__Keys__0__Key` | a long random string (≥ 16 chars) | **Secret** — never commit keys |
   | `Api__CorsAllowedOrigins__0` | `https://myotherapp.com` | Only if another *website* calls the API from the browser |
   | `Api__EnableSwaggerUi` | `true` / `false` | API docs page at `/swagger`; **off** in production (`appsettings.Production.json`). `/openapi/v1.json` stays |

   Any other appsettings value can be overridden the same way (e.g. `Search__DefaultRadiusMiles=25`).
4. **Networking → Generate Domain** (gets `*.up.railway.app`), then **Custom Domain → companypaisa.com**
   and add the DNS record Railway shows. Railway provides the HTTPS certificate.
   Search engines should see one copy of the site: `appsettings.Production.json` sets `Hosting:PublicOrigin` to
   `https://companypaisa.com`, so every page names that address as its canonical one and any request on another host
   (the `*.up.railway.app` address, `www.`) is sent there with a 301 — only `/health` still answers on every host, for
   Railway's health check. If the domain changes, set `Hosting__PublicOrigin` in the Railway variables (or empty it to
   turn the redirect off); with a wrong value the whole site redirects away.

## Railway settings in the repo

Production keeps its settings in Railway. `.railway/railway.ts` is the written copy, to check against and to rebuild from
(CP-174). **A deploy doesn't read it**, so a change here does nothing until it is applied. It replaced `railway.json`, which
Railway stopped reading. Variables and secrets are not in it and are never touched by it.

```powershell
npm --prefix .railway ci --ignore-scripts
railway config plan --verbose
```

- `plan` only compares. "No changes" means the file and production agree.
- `railway config apply` changes production and can redeploy the site. Read the plan first and stop if it mentions
  `volumeAttachments` or says "destructive": that would detach the site's data.
- Don't replace the file with `railway config migrate`: what it wrote on 2026-12-24 left the volume out.

## Updating data

The sample workbook is baked into the image, so today **changing data = commit the new workbook + redeploy**.

When the real data starts changing more often, switch to a **Railway volume** so data can be replaced without a
redeploy (the API reloads the workbook automatically when the file changes):

1. Service → **Volumes → New Volume**, mount path `/data`.
2. Upload the workbook and ZIP table to the volume.
3. Set `DataSource__Excel__Path=/data/companypaisa.xlsx` and `Geo__ZipTablePath=/data/us-zip-centroids.csv`.

Later, a database (Railway Postgres) plugs in through `DataSource__Provider` + `DataSource__ConnectionString`
once the SQL repository exists.

## Which database the site reads

One Railway variable decides. Changing it redeploys the site: a few seconds' downtime.

| `DataSource__Provider` | The site reads | New data shows |
|---|---|---|
| not set, or `Sqlite` | `data/companypaisa.db` in the image | with a deploy |
| `Published` | the ingestion API's database on the volume (`Ingestion:DatabasePath`) | when an update is applied; no commit, deploy or restart |

- **Switching over** (stage C of [ADR 0003](adr/0003-ingestion-api-and-worker.md)): only after one full refresh and five
  nightly updates came out identical by both routes, and with Zee's OK. The start-up log then says
  `Loaded … companies … from /data-volume/ingest/companypaisa.db`.
- **Going back:** remove the variable. The site then shows the data of the last deploy.
- An update that can't be loaded is refused, and the site keeps the data it has.
- The nightly job commits at 9:30 pm; the update is sent at 1:00 am. With `Published`, visitors see it at 1:00 am.

## Changing the data by hand

For corrections, reviews and the Pakistan import, on a PC with the installed agent (it has the key):

1. `tools\data.ps1 get` downloads the published database into `data/companypaisa.db`. It won't replace one that may hold unpublished
   changes; `-Overwrite` does. `-Files` also gets the lists jobs find and the reports.
2. Make the change.
3. `tools\data.ps1 publish` runs the strict checks and sends what changed. Visitors see it at once. It is refused when the data moved
   on since step 1: get it again and redo the change.

Publishing works only once the agent has a data folder (ADR 0003, stage D, step 3). Until then the database is committed as before.

**A site without any data** (nothing on the volume, no backup, no copy in the image) answers `/health` with 503 and names the
cause in its log, so Railway keeps the version that was live.

## Visitor analytics (Postgres)

The site records its own analytics (visits, areas searched, companies and executives opened, a few clicks) into a
**Railway Postgres** database and shows them on a private page, `/admin`. Until the variables below are set it records
nothing and the site works as before.

1. **Create the database:** in the project, **+ Create → Database → PostgreSQL**. Railway names the service `Postgres`.
2. **Connect the website:** website service → **Variables**:

   | Variable | Value | Notes |
   |---|---|---|
   | `Analytics__ConnectionString` | `${{Postgres.DATABASE_URL}}` | A reference: Railway fills in the private address and password |
   | `Analytics__DashboardKey` | a long random string | **Secret.** The key for `/admin`. Make one with the PowerShell line below |

   ```powershell
   $b = New-Object byte[] 24; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); -join ($b | ForEach-Object { $_.ToString('x2') })
   ```
3. **Deploy.** The log shows `Analytics recording to Postgres`; the tables are created on first start.
4. **Cities (Cloudflare):** Cloudflare dashboard → companypaisa.com → **Rules → Transform Rules → Managed Transforms** → turn on
   **Add visitor location headers**. Country works without it; city and region need it. Free.
5. **Open the dashboard:** `https://companypaisa.com/admin` → paste the key → tick **Don't count this browser** on each of
   your own phones and computers.
6. **Usage alert:** Workspace → Usage → add an email alert (e.g. $7) below your usage limit. A hard limit stops the whole site.

**What is stored:** event name, what it was about (ticker, person id, area label), the search point rounded to ~1 km, city /
region / country from Cloudflare, device / browser / OS family, the referring site's host, and a visitor code that changes
every day (a hash of IP + browser with a random daily salt that is deleted after two days). No IP addresses, and no cookies
except the owner's "don't count me" cookie.

**Download / back up:** `/admin` has CSV downloads (each table, and every event for a range). A full copy needs `pg_dump` on
your PC (`winget install PostgreSQL.PostgreSQL.17`) and the database's **public** URL (Postgres service → Variables →
`DATABASE_PUBLIC_URL`):

```bash
pg_dump "<DATABASE_PUBLIC_URL>" --format=custom --file=companypaisa-analytics.dump
```

**Moving to another host (e.g. Azure Database for PostgreSQL):** `pg_restore --no-owner --dbname "<new url>" companypaisa-analytics.dump`,
then change `Analytics__ConnectionString`. Nothing in the code changes; `Analytics:Provider` also accepts `Sqlite` (a file) or `None`.

**Adding another provider:** each store is an adapter project (`CompanyPaisa.Analytics.Sqlite`, `CompanyPaisa.Analytics.Postgres`) implementing
`IAnalyticsAdapter`. Add a project, reference it from the API, add it in `AddAnalyticsAdapters` (`ApiServiceCollectionExtensions`), and set
`Analytics__Provider` to its name. A name the build doesn't have stops the app at startup with the list it does have.

## Moving analytics from Postgres to SQLite (one service fewer)

At a few visits a day, a whole Postgres service for analytics costs more than it earns. The SQLite adapter keeps the same
tables in one file on a Railway volume, and `Analytics:ImportFrom` copies the history across on the first start.

1. **Back up Postgres first.** Done 2026-11-29 the simple way: the Postgres service was kept running as the backup, because it has no public address for `pg_dump`. Zee checked `/admin` the same day and the service was deleted then (see step 5). Otherwise, on your PC: `pg_dump "<DATABASE_PUBLIC_URL>" --format=custom --file=companypaisa-analytics.dump`
   (Postgres service → Variables → `DATABASE_PUBLIC_URL`).
2. **Add a volume:** website service → **Volumes → New Volume**, mount path `/data-volume` (1 GB is plenty; about $0.25 a month).
3. **Variables** on the website service:

   | Variable | Value | Notes |
   |---|---|---|
   | `Analytics__Provider` | `Sqlite` | Was `Postgres` (from `appsettings.Production.json`) |
   | `Analytics__SqlitePath` | `/data-volume/analytics.db` | On the volume, so it survives deploys |
   | `Analytics__ImportFrom__Provider` | `Postgres` | One-off: where the history is |
   | `Analytics__ImportFrom__ConnectionString` | `${{Postgres.DATABASE_URL}}` | One-off: Railway fills in the private address |

   Leave `Analytics__ConnectionString` for now; nothing reads it once the provider is Sqlite.
4. **Deploy and check the log** for `Analytics recording to Sqlite` and then `Copied N analytics events from Postgres into Sqlite`.
   Open `/admin` and compare the 90-day totals with what Postgres showed. If the log says
   `unable to open database file` / permission denied, the volume is owned by root while the app runs as a normal user:
   add `RAILWAY_RUN_UID=0` to the variables and deploy again.
5. **Clean up:** delete `Analytics__ImportFrom__Provider`, `Analytics__ImportFrom__ConnectionString` and `Analytics__ConnectionString`,
   then delete the Postgres service (keep the dump). Done 2026-11-30 (UTC). Deleting the service leaves its volume behind,
   detached and still billed: delete `postgres-volume` too (**Volumes**, or `railway volume delete`). Railway keeps a
   deleted volume for 48 hours before removing it for good.

If the copy fails (Postgres asleep or unreachable for about a minute), the log says so, nothing is copied, and the site records
new events without the history. To try again: fix the variables, delete `/data-volume/analytics.db` and redeploy — the copy only
runs while the file has no events, so it never doubles up. With a volume attached, each deploy has a few seconds of downtime
(Railway can't attach one volume to two containers at once).

**Backups:** `/admin` → **Download events (CSV)** for any range, or copy the file off the volume.
Since 2026-11-30 (CP-100) Railway also snapshots the volume: website service → **Backups**, schedules **Daily** (kept 6 days),
**Weekly** (kept 27 days) and **Monthly** (kept 89 days), plus a first manual backup taken 2026-11-29 20:20 (Mountain time).
Billed as volume storage ($0.15 per GB per month) for data not shared with other snapshots. Railway lists that first
snapshot as 799 MB although the file is about 8 MB, probably the empty filesystem's own overhead on a 50 GB volume
(not yet checked), so expect roughly $0.12 a month. **Restore:** **Backups → Restore** on a snapshot creates a new volume
from it, mounted at `/data-volume` in place of the current one (which stays in the project, detached); review the staged
change and **Deploy**. Not yet tried. Limits: the snapshots go when the volume is deleted, so they don't protect against
losing the volume or the project (a copy off Railway would); Railway calls the feature still under development; it doesn't
say whether a snapshot taken mid-write is consistent for SQLite.

## Backups to Cloudflare R2

Once a day (from 09:00 UTC, after the nightly update) the site copies its databases to an R2 bucket, outside Railway:
`database` (companies, pay, financials), `ops` (console history, **without the PCs' keys**) and `analytics` (when it is on
SQLite). Each copy is read back, unpacked and compared table by table before it counts. Kept: 7 days, 4 weeks, 6 months.
That is about 440 MB with the workers' files (11 MB a copy) of R2's free 10 GB. State: ops console → **Data Health → Backups**; a failed or old backup raises an alert.

**Turn on (once):**

1. Cloudflare → **R2** → **Create bucket**, name `companypaisa-backups`, not public.
2. R2 → **Manage API tokens** → **Create API token**: permission **Object Read & Write**, for that bucket only.
3. Railway → website service → **Variables**. The two keys are secrets: paste them only here.

   | Variable | Value |
   |---|---|
   | `Backups__Enabled` | `true` |
   | `Backups__Store__ServiceUrl` | `https://<account id>.r2.cloudflarestorage.com` (shown with the token) |
   | `Backups__Store__Bucket` | `companypaisa-backups` |
   | `Backups__Store__AccessKeyId` | from the token |
   | `Backups__Store__SecretAccessKey` | from the token |

4. Deploy. The first backup is made about two minutes after the start, whatever the hour.

**A server without its data** (new, or its volume was lost) does this by itself for `database` and `files`: before it opens
them, it puts back the newest backup that opens. Its log says `wasn't there: restored from the backup of …`. If it can't read any,
it doesn't start. `ops` and `analytics` are restored by hand.

**Restore by hand:**

1. Cloudflare → R2 → `companypaisa-backups` → the folder → download the newest `yyyy-MM-dd.db.gz`
   (it is saved as `database_yyyy-MM-dd.db.gz`). Tried 2026-12-24: identical to the site's database in all 14 tables.
2. Unpack it (7-Zip, or `gzip -d`). It is an ordinary SQLite file.
3. Put it where the setting points: `data/companypaisa.db` in the repository while the site is served from there; on the
   volume after the switch-over (`Ingestion:DatabasePath`), `Ops__DbPath` or `Analytics__SqlitePath`, with the site stopped.
4. `files` holds what the jobs found and need again (annual-report figures, job-ad history, lists, reports). It goes
   beside the database, under the same name with `.files` added.
5. After restoring `ops`, make a new key for each PC (PCs & Install): the old ones are deliberately not in the backup.

## Who can use the API

The API isn't open to the public. A call gets in when it carries either:

- **An API key** (`X-Api-Key` header), for other apps. Keys live in Railway variables, one pair per app:
  `Api__Keys__0__Name` = `partner-name`, `Api__Keys__0__Key` = a long random string (the PowerShell line above makes one).
  Set `Api__Keys__0__Enabled` = `false` to switch a key off without deleting it.
- **The website's pass**, a cookie the site gets from `/api/session` when it starts (HttpOnly, sent only to `/api`,
  signed by the server, holding nothing but its expiry — no visitor id). Pages themselves set no cookie, so Cloudflare
  can cache them (below). Calls from another website's pages, and from scripts and scrapers
  (curl, python-requests, headless Chrome… — `Api:BlockedUserAgents`), are refused.

One Railway variable to set, so passes survive a redeploy (otherwise open pages quietly fetch a new one):

| Variable | Value |
|---|---|
| `Api__SiteSession__Secret` | a long random string (the PowerShell line above). **Secret.** |

Limits per visitor IP without a key: 120 API calls a minute and 2,000 an hour; 1,200 server-rendered pages an hour
(`Api:RateLimits`). With a key: 1,200 a minute.

**Cloudflare (dashboard, free plan)** — the bot defences in front of the app:

1. **Security → Bots → Bot Fight Mode: On.** Challenges known bad bots before they reach Railway.
2. **Security → Bots → Block AI bots: On** if you don't want AI crawlers copying the pages (your call: it also keeps
   the site out of some AI answers).
3. **Security → WAF → Rate limiting rules → Create rule**: *URI Path starts with `/api/`*, *same IP*, *more than 100
   requests in 10 seconds* → *Block for 10 seconds*. Catches floods before they cost anything.

**Only believe Cloudflare's visitor address from Cloudflare.** The app reads each visitor's IP from Cloudflare's
`CF-Connecting-IP` header (`Api:ClientIpHeader`). Someone who sends requests straight to Railway, skipping Cloudflare,
can fake that header — with a Google crawler's address, to skip the hourly caps. `Api:ClientIpHeaderOnlyFromCloudflare`
ignores the header unless the request proves it came through Cloudflare.

The connection's address can't be that proof here. Railway's edge sits between Cloudflare and the app, with CDN77
(AS60068) in front of it on some routes, so the app sees a CDN77 address, never a Cloudflare one (checked 2026-12-07, CP-125:
every warning over three days came from CDN77). The proof is instead a shared secret that Cloudflare adds to every
request it forwards (`Api:CloudflareOriginHeader`, default `X-Origin-Secret`, holding `Api:CloudflareOriginSecret`).
Nobody going around Cloudflare knows it. To set it up:

1. Make a secret: `[Convert]::ToBase64String((1..32 | % { Get-Random -Max 256 }) -as [byte[]])` in PowerShell.
2. **Cloudflare → companypaisa.com → Rules → Transform Rules → Modify Request Header → Create rule**: name *Origin
   secret*, *All incoming requests*, **Set static** header `X-Origin-Secret` = the secret. Deploy the rule.
3. **Railway → the service → Variables**: `Api__CloudflareOriginSecret` = the same secret. **Secret.** Railway redeploys.
4. A few minutes later, check Railway → **Logs** for `without Cloudflare's origin secret`. **No such line** (or only
   rare ones from odd addresses): add `Api__ClientIpHeaderOnlyFromCloudflare` = `true`. **Lines every ten minutes**:
   the rule isn't reaching the app; check its header name and value before turning enforcement on (turned on without
   the proof, every visitor would share the proxy's address and the hourly caps).

Lines that appear later, with enforcement on, are someone going around Cloudflare; the setting already ignores them.
To change the secret, update Cloudflare's rule and Railway's variable one right after the other. In between, requests
are logged and, with enforcement on, counted by the proxy's address.

## Page caching (Cloudflare)

Rendered pages (`/`, `/company/…`, `/executive/…`, `/near/…`) are the same for every visitor and set no cookie, so the
app marks them `Cache-Control: public, max-age=300, s-maxage=86400`: Cloudflare may keep a page for a day, a browser for
five minutes (`Hosting:PageEdgeCacheSeconds`, `Hosting:PageBrowserCacheSeconds`; 0 turns caching off). Repeat visits and
Google's crawls are then answered by Cloudflare without waking the app. After every start the app
waits a minute, for Railway to switch visitors to the new copy, then empties Cloudflare's cache. It does so again a few
seconds after each data update, once the site reads the published database (below).

The website's built files under `/assets/` are named after their content (`index-DaqpULkU.js`), so they never change:
they're sent `public, max-age=31536000, immutable` and browsers and Cloudflare keep them a year without asking again.
A deploy brings new names. `index.html` and `og-image.png` keep Cloudflare's default.

Cloudflare doesn't cache HTML until told to. Two things to set up, once:

1. **Cache rule.** Cloudflare dashboard → companypaisa.com → **Caching → Cache Rules → Create rule**, name *Pages*:
   *Custom filter*: `URI Path` *does not start with* `/api/` **and** `URI Path` *does not start with* `/admin`
   **and** `URI Path` *does not start with* `/health` **and** `URI Path` *does not start with* `/ops` **and** `Hostname`
   *does not equal* `poweruser.companypaisa.com` → **Eligible for cache** (set up 2026-11-29); *Edge TTL*: **Use cache-control header
   if present, bypass cache if not**; *Browser TTL*: **Respect origin**. Deploy.
2. **Purge token.** **My Profile → API Tokens → Create Token → Custom token**: permission *Zone → Cache Purge → Purge*,
   zone resources *Include → Specific zone → companypaisa.com*. Copy the token. The zone ID is on the domain's
   **Overview** page (right-hand column, *API*). Then in Railway → **Variables** (set up 2026-11-29, token
   *CompanyPaisa cache purge*):

| Variable | Value |
|---|---|
| `EdgeCache__Provider` | `Cloudflare` |
| `EdgeCache__Cloudflare__ZoneId` | the zone ID |
| `EdgeCache__Cloudflare__ApiToken` | the token. **Secret.** |

After the next deploy the log says `Purged the Cloudflare cache…` about a minute after start. If it says it couldn't,
the message names Cloudflare's reason; meanwhile **Caching → Configuration → Purge Everything** does the same by hand.
`EdgeCache__PurgeDelaySeconds` changes the one-minute wait.

**Another CDN:** each provider is an adapter project (`CompanyPaisa.EdgeCache.Cloudflare`) implementing `IEdgeCacheAdapter`, the same way analytics stores work. Add a project, reference it from the API, add it in `AddEdgeCacheAdapters` (`ApiServiceCollectionExtensions`), and set `EdgeCache__Provider` to its name. A name the build doesn't have stops the app at startup with the list it does have; a known one with missing settings only logs a warning.

**Check it:** run the line below twice. The second answer should include `cf-cache-status: HIT`.

```powershell
curl.exe -sI https://companypaisa.com/company/AAPL | Select-String cf-cache-status
```

## Checks before and after deploying

Every push to `main` and every pull request runs the tests and the website build on GitHub
(`.github/workflows/ci.yml`; the **Actions** tab). Railway deploys `main` regardless, so look for a green tick there.


- `https://<domain>/health` → `Healthy`
- `https://<domain>/` → the website; enter 84043
- `https://<domain>/company/AAPL` → view the page source: the figures are in the HTML (what search engines read);
  opened twice, its `cf-cache-status` header says `HIT` (after the cache rule above)
- `https://<domain>/api/v1/companies/near?near=84043` in a new private window → `401 API key required` (the API is closed)
- `https://<domain>/swagger` → 404 (off in production; `Api__EnableSwaggerUi=true` turns it on). `/openapi/v1.json` → the API description

## Local rehearsal (without Docker)

```bash
dotnet publish src/CompanyPaisa.Api -c Release -o publish
```

Then run `publish/CompanyPaisa.Api.dll` with `PORT=8099` and `ASPNETCORE_ENVIRONMENT=Production`.
(`dotnet publish` without `-p:SkipSpaBuild=true` also builds the website into `publish/wwwroot`.)

## Installing the worker on a PC

All of it is under *PCs & Install* in the ops console, on the PC that gets the worker.

1. **Download for Windows.** Only somebody signed in to the console can.
2. Type a **new** name for the PC and copy its connection code. An existing name's key stops working at once.
3. Run `CompanyPaisaSetup-<version>.exe` on the PC. Windows warns that it isn't signed: More info, Run anyway. Paste the code,
   type the SEC contact email, choose a folder with 40 GB free outside OneDrive.
4. The PC shows up in the console within a minute. Its first refresh downloads about 24 GB again.

- **A new version:** on an up-to-date `main`, run `powershell -ExecutionPolicy Bypass -File tools\build-installer.ps1`, then
  *Upload a new version* and pick the file from `artifacts\installer`. It holds no keys. The server keeps the newest three, in
  the bucket of the backups, under `installers/`. It needs `Backups__Enabled`.
- **Update:** run a newer setup; it asks nothing. It refuses while a job runs.
- **Remove:** Windows' Installed apps, or *Remove* in the setup. Then cancel the PC's key in the console.
- **A PC with the old agent** (`install-agent.ps1`): tick *Remove the old agent*, or `"replaceOldAgent": "true"` in the JSON file.
  To go back: remove the worker, then run `tools\install-agent.ps1`.
- **Without a window:** `CompanyPaisaSetup.exe /quiet /settings answers.json /log setup.log`, with `connectionCode`, `contactEmail` and
  `dataFolder` in the JSON file. Delete that file afterwards: it holds the key.
- **To put the Cloudflare token in every code,** set `Ops__WorkerAccess__ClientId` and `Ops__WorkerAccess__ClientSecret` on Railway.
- **A lost PC:** cancel its key in the console, and replace the Cloudflare token, which all PCs share.
