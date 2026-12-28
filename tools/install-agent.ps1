<#
.SYNOPSIS
  Installs (or updates) CompanyPaisa.Agent on this PC as a scheduled task that starts when you sign in.

.DESCRIPTION
      powershell -ExecutionPolicy Bypass -File tools\install-agent.ps1 -SigningKey "<key>"    # first time
      powershell -ExecutionPolicy Bypass -File tools\install-agent.ps1                        # update; keeps its settings
      powershell -ExecutionPolicy Bypass -File tools\install-agent.ps1 -DataFolder "F:\CompanyPaisa-data"
      powershell -ExecutionPolicy Bypass -File tools\install-agent.ps1 -DataFolder ""         # back to the repository's scripts
      powershell -ExecutionPolicy Bypass -File tools\install-agent.ps1 -Uninstall

  With a data folder the agent is the worker of ADR 0003: its jobs need no source code, work in that folder and publish
  through the ingestion API. Only once the site reads that database (DataSource:Provider "Published"): the other mode's
  send-data makes it equal to main again.

  The agent runs as you, only while you're signed in, so no Windows password is stored. Windows starts it again if it
  stops. A run missed while the PC was off, or you were signed out, runs once when the agent is back.

  The agent encrypts its keys in appsettings.Local.json when it starts, for your Windows account on this PC. A copy of that
  file is useless elsewhere, so a new PC (or going back to an agent from before 27 December 2026) needs new keys.

  One agent per PC: a second copy, or one running as SYSTEM, refuses to start (CP-146). An earlier version installed a
  Windows service; if that is still here, this script stops and says how to remove it.
#>
param(
    [string]$ControlPlaneUrl,
    [string]$SigningKey,
    [string]$CfAccessClientId,
    [string]$CfAccessClientSecret,
    [string]$DataFolder,
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'CompanyPaisa\agent'),
    [switch]$Uninstall
)

$ErrorActionPreference = 'Stop'
$name = 'CompanyPaisaAgent'
$repo = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $InstallDir 'CompanyPaisa.Agent.exe'

if (Get-Service -Name $name -ErrorAction SilentlyContinue) {
    throw "The old '$name' Windows service is still installed. In PowerShell opened as administrator, run: Stop-Service $name; sc.exe delete $name. Then run this script again."
}

# Stops the task and waits for the agent to exit, so its files can be replaced. Never in the middle of a job: that would
# cut an import short, or leave it running where the next agent can't see it. A job is a child process of the agent.
function Stop-Agent {
    if (-not (Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue)) { return }
    $running = @(Get-Process -Name 'CompanyPaisa.Agent' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe })
    $jobs = @(Get-CimInstance Win32_Process | Where-Object { $running.Id -contains $_.ParentProcessId -and $_.Name -ne 'conhost.exe' })
    if ($jobs) { throw "The agent is running a job ($($jobs.Name -join ', ')). Let it finish, or cancel it in the console, then run this script again." }
    Stop-ScheduledTask -TaskName $name
    $running | Wait-Process -Timeout 30 -ErrorAction Stop
}

if ($Uninstall) {
    Stop-Agent
    Unregister-ScheduledTask -TaskName $name -Confirm:$false -ErrorAction SilentlyContinue
    Write-Host "Removed the '$name' task. Its settings and run history are still in $(Split-Path -Parent $InstallDir)."
    return
}

Stop-Agent
# Once a worker, always built as one: its .NET files would confuse the smaller build in the same folder. DataFolder decides the mode.
$build = @('-c', 'Release', '-o', $InstallDir)
if ($DataFolder -or (Test-Path (Join-Path $InstallDir 'importer'))) { $build += '-r', 'win-x64', '-p:Worker=true' }
Write-Host "Publishing CompanyPaisa.Agent to $InstallDir ..."
dotnet publish (Join-Path $repo 'tools\CompanyPaisa.Agent\CompanyPaisa.Agent.csproj') @build
if ($LASTEXITCODE -ne 0) { throw "The build failed (exit code $LASTEXITCODE); the agent is stopped." }

# Settings: what's there already stays, unless it was passed this time.
$configPath = Join-Path $InstallDir 'appsettings.Local.json'
$agent = [ordered]@{ ControlPlaneUrl = 'https://admin.companypaisa.com' }
if (Test-Path $configPath) {
    $saved = (Get-Content $configPath -Raw | ConvertFrom-Json).Agent
    if ($saved) { foreach ($p in $saved.PSObject.Properties) { $agent[$p.Name] = $p.Value } }
}
foreach ($key in 'ControlPlaneUrl', 'SigningKey', 'CfAccessClientId', 'CfAccessClientSecret', 'DataFolder') {
    if ($PSBoundParameters.ContainsKey($key)) { $agent[$key] = $PSBoundParameters[$key] }
}
$agent['RepoRoot'] = $repo
if ($agent['DataFolder'] -and -not $agent['SecUserAgent']) {
    # The importer's own setting on this PC: who the SEC is told is calling.
    $importer = Join-Path $repo 'tools\CompanyPaisa.Importer\appsettings.Local.json'
    if (Test-Path $importer) { $agent['SecUserAgent'] = (Get-Content $importer -Raw | ConvertFrom-Json).Importer.Sec.UserAgent }
    if (-not $agent['SecUserAgent']) { Write-Warning "Agent:SecUserAgent is empty in $configPath; the SEC jobs won't run without it." }
}
@{ Agent = $agent } | ConvertTo-Json -Depth 4 | Set-Content -Path $configPath -Encoding utf8

$user = "$env:USERDOMAIN\$env:USERNAME"
# Windows can refuse to replace a task that was registered with administrator rights. The task only says which program to
# run and when, so an existing one for the same program is still right: keep it, rather than leave the agent stopped.
$existing = Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue
try {
    Register-ScheduledTask -TaskName $name -Force `
    -Description 'Runs CompanyPaisa data jobs on schedule and from the ops console. Outbound connections only.' `
    -Action (New-ScheduledTaskAction -Execute $exe -WorkingDirectory $InstallDir) `
    -Trigger (New-ScheduledTaskTrigger -AtLogOn -User $user) `
    -Principal (New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited) `
    -Settings (New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew `
        -ExecutionTimeLimit ([TimeSpan]::Zero) -RestartCount 999 -RestartInterval (New-TimeSpan -Minutes 1)) | Out-Null
}
catch {
    if (-not $existing -or $existing.Actions[0].Execute -ne $exe) { throw }
    Write-Host "Kept the existing scheduled task ($($_.Exception.Message.Trim()))"
}
Start-ScheduledTask -TaskName $name

# The agent encrypts the keys as it starts; say so if it didn't.
function Test-PlainKey {
    $saved = (Get-Content $configPath -Raw | ConvertFrom-Json).Agent
    @($saved.SigningKey, $saved.CfAccessClientSecret | Where-Object { $_ -and -not $_.StartsWith('windows-protected:') }).Count -gt 0
}
for ($i = 0; $i -lt 15 -and (Test-PlainKey); $i++) { Start-Sleep -Seconds 1 }
if (Test-PlainKey) { Write-Warning "The keys in $configPath are still plain text; the agent should have encrypted them." }

Write-Host "Installed and started '$name'. Open $($agent['ControlPlaneUrl']) to see it online."
