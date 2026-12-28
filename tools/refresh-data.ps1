<#
.SYNOPSIS
  Scheduled data refresh: rebuilds the US + Canada (SEC), UK (Main Market) and European (ESEF) workbooks, then commits
  and pushes them so Railway redeploys the site with fresh data.

.DESCRIPTION
  Run by the jobs agent (full-refresh-pipeline, see tools/install-agent.ps1), or by hand:
      powershell -ExecutionPolicy Bypass -File tools\refresh-data.ps1            # import, commit, push
      powershell -ExecutionPolicy Bypass -File tools\refresh-data.ps1 -NoPush    # import and commit only

  Safety:
  - Nothing is committed unless all three importers finish and verify their workbooks (they only swap a workbook in after
    reading it back with the API's own loader).
  - It refuses to run if you have uncommitted changes outside data/, so it never sweeps your work into a data commit.
  - Only data files are staged.
  Logs: %LOCALAPPDATA%\CompanyPaisa\logs\refresh-<date>.log (the last 12 are kept).
#>
param([switch]$NoPush)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$logDir = Join-Path $env:LOCALAPPDATA 'CompanyPaisa\logs'
New-Item -ItemType Directory -Force $logDir | Out-Null
$log = Join-Path $logDir ("refresh-{0:yyyy-MM-dd-HHmm}.log" -f (Get-Date))

function Write-Log([string]$message) {
    $line = "{0:yyyy-MM-dd HH:mm:ss}  {1}" -f (Get-Date), $message
    Add-Content -Path $log -Value $line -Encoding utf8
    Write-Host $line
}

# Runs a native command, appending its output to the log; throws if it fails.
function Invoke-Step([string]$name, [string]$exe, [string[]]$arguments) {
    Write-Log "== $name"
    $out = Join-Path $logDir 'step.out'
    $err = Join-Path $logDir 'step.err'
    $p = Start-Process -FilePath $exe -ArgumentList $arguments -WorkingDirectory $repo -NoNewWindow -Wait -PassThru `
        -RedirectStandardOutput $out -RedirectStandardError $err
    Get-Content $out, $err -ErrorAction SilentlyContinue | Add-Content -Path $log -Encoding utf8
    if ($p.ExitCode -ne 0) { throw "$name failed with exit code $($p.ExitCode). See $log" }
}

$dataFiles = @(
    'data/companypaisa.db',
    'data/import-report.md', 'data/import-report-uk.md', 'data/import-report-eu.md', 'data/reference/eu-postcodes.csv', 'data/curated/eu-companies.csv', 'data/reference/anz-postcodes.csv', 'data/import-report-pk.md', 'data/reference/pk-postcodes.csv',
    'data/reference/company-sites.csv', 'data/reference/geocoded-locations.csv', 'data/import-report-enrichment.md',
    'data/reference/employer-aliases.csv', 'data/import-report-salaries.md', 'data/reference/job-boards.csv', 'data/import-report-postings.md',
    'data/reference/us-zip-centroids.csv', 'data/reference/ca-postal-areas.csv', 'data/reference/uk-postcode-districts.csv',
    'data/curated/uk-ftse350.csv', 'data/curated/uk-main-market.csv', 'data/validation-report.md', 'data/edgar-crosscheck.md',
    'data/curated/anz-companies.csv', 'data/import-report-anz.md',
    'data/reference/company-categories.csv', 'data/audit-worklist.csv', 'data/removed-companies.csv'
)

try {
    Set-Location $repo
    Write-Log "CompanyPaisa data refresh started in $repo"

    # Don't mix someone's unfinished work into a data commit.
    $dirty = git status --porcelain | Where-Object { $_ -notmatch '^\s*\S+\s+"?data/' }
    if ($dirty) { throw "Uncommitted changes outside data/ - commit or stash them first:`n$($dirty -join "`n")" }

    Invoke-Step 'git checkout main' 'git' @('checkout', 'main')
    # main gets a new database most nights (tools/publish-daily.ps1). One changed here by a job that doesn't publish, such
    # as import-salaries, would stop the pull; it's rebuilt below, so it's set aside in git's stash rather than lost.
    Invoke-Step 'git fetch' 'git' @('fetch', 'origin', 'main')
    $database = 'data/companypaisa.db'
    if ((git status --porcelain -- $database) -and (git diff --name-only HEAD origin/main -- $database)) {
        Invoke-Step 'Set the local database aside (git stash)' 'git' @('stash', 'push', '--message', 'database-before-refresh', '--', $database)
    }
    Invoke-Step 'git pull' 'git' @('pull', '--ff-only')

    # Every market (US/Canada/Australia SEC filers, UK, Europe) publishes into data/companypaisa.db, then the data-quality
    # checks run with --strict: a failed market or any error-level finding stops the run before anything is published.
    # Pakistan is left out until it has a source that allows automated access: since October 2026 the exchange's portal
    # answers its company list and announcements only to its own pages, and we don't work around that. Its last import stays.
    Invoke-Step 'Import every market except Pakistan' 'dotnet' @('run', '--project', 'tools/CompanyPaisa.Importer', '-c', 'Release', '--',
        '--market', 'sec', '--market', 'uk', '--market', 'eu', '--market', 'anz', '--refresh-lists')
    # EdgarTools reads each company's newest annual report, for the company list the import above just wrote (so a new
    # listing is checked in its first month). The SEC market is then imported again to use those statements: that pass
    # reads what the first one downloaded (Sec:IndexCacheHours), so it's short. A failure in either stops the run before
    # anything is committed. Never side by side: one SEC client at a time.
    Invoke-Step 'EdgarTools: annual reports' 'powershell' @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', 'tools\edgar\run.ps1')
    Invoke-Step 'SEC again, with the annual reports' 'dotnet' @('run', '--project', 'tools/CompanyPaisa.Importer', '-c', 'Release', '--',
        '--market', 'sec')
    # When people joined, from the proxies the SEC import downloaded: the Executive moves page calls a stay short only with that.
    Invoke-Step 'Joining dates' 'dotnet' @('run', '--project', 'tools/CompanyPaisa.Importer', '-c', 'Release', '--', '--joining-dates')
    # Websites, careers pages, street positions (for companies that are new or due a recheck) and every listing's category from its exchange.
    Invoke-Step 'Websites, careers pages, street positions' 'dotnet' @('run', '--project', 'tools/CompanyPaisa.Importer', '-c', 'Release', '--', '--enrich')
    # Named markets don't validate on their own (only --all does): any error-level finding stops the run here. After
    # --enrich, so the categories it reads from the exchanges are checked too; reviewed findings (data/curated/audit-decisions.csv)
    # don't count, the open ones go to data/audit-worklist.csv.
    Invoke-Step 'Validate the data' 'dotnet' @('run', '--project', 'tools/CompanyPaisa.Importer', '-c', 'Release', '--', '--validate', '--strict')
    # Salaries by job title from the Department of Labor's H-1B wage filings (a new quarter's file is downloaded once).
    Invoke-Step 'Salaries by job title' 'dotnet' @('run', '--project', 'tools/CompanyPaisa.Importer', '-c', 'Release', '--', '--salaries')
    # Pay ranges from the companies' own job ads; each run adds the ads open that day to the history kept in data/cache.
    Invoke-Step 'Salaries from job ads' 'dotnet' @('run', '--project', 'tools/CompanyPaisa.Importer', '-c', 'Release', '--', '--postings')

    $existing = $dataFiles | Where-Object { Test-Path (Join-Path $repo $_) }
    Invoke-Step 'git add' 'git' (@('add', '--') + $existing)
    git diff --cached --quiet
    if ($LASTEXITCODE -eq 0) { Write-Log 'No data changed; nothing to commit.'; exit 0 }

    $message = "Data refresh {0:yyyy-MM-dd}`n`nAutomatic run of tools/refresh-data.ps1: SEC EDGAR (US + Canada), UK Main Market and European ESEF reports." -f (Get-Date)
    $msgFile = Join-Path $logDir 'commit-message.txt'
    Set-Content -Path $msgFile -Value $message -Encoding utf8
    Invoke-Step 'git commit' 'git' @('commit', '-F', $msgFile)

    if ($NoPush) { Write-Log 'Committed; -NoPush given, so not pushing.' }
    else { Invoke-Step 'git push' 'git' @('push', 'origin', 'main'); Write-Log 'Pushed; Railway will redeploy with the new data.' }
    Write-Log 'Done.'
}
catch {
    Write-Log "FAILED: $($_.Exception.Message)"
    exit 1
}
finally {
    Get-ChildItem $logDir -Filter 'refresh-*.log' | Sort-Object LastWriteTime -Descending | Select-Object -Skip 12 | Remove-Item -Force -ErrorAction SilentlyContinue
}
