<#
.SYNOPSIS
  Nightly SEC update: refreshes the companies that filed since the last publish, checks everything, then commits the
  database to main and pushes, so Railway redeploys the site with the new figures (CP-147).

.DESCRIPTION
  Run by the jobs agent (daily-sec-feed), or by hand:
      powershell -ExecutionPolicy Bypass -File tools\publish-daily.ps1              # update, commit, push
      powershell -ExecutionPolicy Bypass -File tools\publish-daily.ps1 -NoPush      # commit in the nightly checkout only
      powershell -ExecutionPolicy Bypass -File tools\publish-daily.ps1 -DryRun      # download and check, write nothing

  Safety:
  - It works in a checkout of its own (-Checkout), put back to origin/main at every start. Your working folder, its
    branch and anything uncommitted in it are never touched. Don't keep work in the nightly checkout: it is overwritten.
  - The importer updates a copy of the database and replaces the file only when the strict checks pass.
  - Only data/companypaisa.db is committed, and only when a company's figures changed.
  - If main moved while it ran, the push is refused and nothing is published; the next night goes back as far as needed.
  Downloads are shared with this checkout's data/cache. One SEC client at a time: the agent never runs two "sec" jobs together.
#>
param(
    [ValidateSet(1, 3, 7)][int]$Days = 3,
    [switch]$DryRun,
    [switch]$NoPush,
    [string]$Checkout,
    # What to start from; another branch is only for trying a change to this job, so it needs -DryRun or -NoPush.
    [string]$Ref = 'origin/main'
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
if (-not $Checkout) { $Checkout = Join-Path (Split-Path -Qualifier $repo) '\CompanyPaisa-nightly' }
$database = 'data/companypaisa.db'
$settings = 'tools\CompanyPaisa.Importer\appsettings.Local.json'

# Runs a native command; its output goes to the run's log. Throws if it fails.
function Invoke-Step([string]$name, [string]$exe, [string[]]$arguments) {
    Write-Host "== $name"
    & $exe @arguments | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "$name failed with exit code $LASTEXITCODE." }
}

try {
    if ($Ref -ne 'origin/main' -and -not ($DryRun -or $NoPush)) { throw "-Ref $Ref can't be published: only origin/main is. Add -DryRun or -NoPush." }
    # Windows and git spell the same folder differently, so compare what git says about both.
    $common = git -C $repo rev-parse --path-format=absolute --git-common-dir
    if ($LASTEXITCODE -ne 0) { throw "$repo is not a git checkout." }

    Invoke-Step 'Fetch main' 'git' @('-C', $repo, 'fetch', '--quiet', 'origin', 'main')
    if (Test-Path $Checkout) {
        # Only ever overwrite the folder made below: a checkout of this repository with no branch of its own.
        if (-not (Test-Path (Join-Path $Checkout '.git'))) { throw "$Checkout exists but isn't the nightly checkout. Move it, or pass -Checkout." }
        $theirs = git -C $Checkout rev-parse --path-format=absolute --git-common-dir
        $gitDir = git -C $Checkout rev-parse --path-format=absolute --git-dir
        $branch = git -C $Checkout branch --show-current
        if ($theirs -ne $common -or $gitDir -eq $common -or $branch) { throw "$Checkout isn't the nightly checkout (branch '$branch'). Move it, or pass -Checkout." }
        Invoke-Step "Reset the nightly checkout to $Ref" 'git' @('-C', $Checkout, 'checkout', '--quiet', '--force', '--detach', $Ref)
    }
    else {
        Invoke-Step "Create the nightly checkout in $Checkout" 'git' @('-C', $repo, 'worktree', 'add', '--quiet', '--detach', $Checkout, $Ref)
    }

    # The SEC contact address stays out of git, so it's copied from this checkout.
    if (Test-Path (Join-Path $repo $settings)) { Copy-Item (Join-Path $repo $settings) (Join-Path $Checkout $settings) -Force }
    $env:COMPANYPAISA_CACHE_ROOT = Join-Path $repo 'data\cache'

    Set-Location $Checkout
    $feed = @('run', '--project', 'tools/CompanyPaisa.Importer', '-c', 'Release', '--', '--daily-sec', '--days', "$Days")
    if ($DryRun) { $feed += '--dry-run' }
    Invoke-Step 'Update the companies that filed' 'dotnet' $feed

    if ($DryRun) { Write-Host 'Dry run: nothing written or published.'; exit 0 }
    if (-not (git status --porcelain -- $database)) { Write-Host 'No figures changed; nothing to publish.'; exit 0 }

    Invoke-Step 'git add' 'git' @('add', '--', $database)
    Invoke-Step 'git commit' 'git' @('commit', '--quiet', '-m', ("Nightly SEC update {0:yyyy-MM-dd}" -f (Get-Date)), '-m', 'Automatic run of tools/publish-daily.ps1.', '--', $database)
    if ($NoPush) { Write-Host "Committed in $Checkout; -NoPush given, so not published."; exit 0 }
    Invoke-Step 'git push' 'git' @('push', '--quiet', 'origin', 'HEAD:refs/heads/main')
    Write-Host 'Published; Railway will redeploy with the new data.'
}
catch {
    Write-Host "FAILED: $($_.Exception.Message) Nothing was published."
    exit 1
}
