<#
.SYNOPSIS
  Gets the site's published data into this checkout, or publishes a change made here by hand (CP-20).

.DESCRIPTION
      powershell -ExecutionPolicy Bypass -File tools\data.ps1 get                 # data\companypaisa.db as the site has it
      powershell -ExecutionPolicy Bypass -File tools\data.ps1 get -Overwrite      # also when the local one holds changes
      powershell -ExecutionPolicy Bypass -File tools\data.ps1 publish             # strict checks, then send what changed
      powershell -ExecutionPolicy Bypass -File tools\data.ps1 get -Files          # the lists jobs find and the reports too

  It uses the installed agent, which has this PC's key. Publishing is refused when the data moved on since "get": get it
  again and redo the change. Visitors see it at once; the ops console can go back (Data Health).
#>
param(
    [Parameter(Mandatory, Position = 0)][ValidateSet('get', 'publish')][string]$Action,
    [switch]$Overwrite,
    [switch]$Files,
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'CompanyPaisa\agent')
)

$exe = Join-Path $InstallDir 'CompanyPaisa.Agent.exe'
$settings = @()
$service = Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Services\CompanyPaisaWorker' -ErrorAction SilentlyContinue
if ($service -and -not $PSBoundParameters.ContainsKey('InstallDir')) {
    # The installed worker (CompanyPaisaSetup.exe): only administrators may read its settings.
    $admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole('Administrators')
    if (-not $admin) { Write-Host 'The worker is installed as a service: run this in PowerShell opened as administrator.'; exit 1 }
    $exe, $settingsFile = [regex]::Matches($service.ImagePath, '"([^"]+)"') | ForEach-Object { $_.Groups[1].Value }
    $settings = @('--settings', $settingsFile)
    $InstallDir = Split-Path -Parent $exe
}
if (-not (Test-Path $exe)) { Write-Host "The agent isn't installed in $InstallDir. Run tools\install-agent.ps1 first."; exit 1 }
$arguments = $settings + @('data', $Action, '--folder', (Split-Path -Parent $PSScriptRoot))
if ($Overwrite) { $arguments += '--overwrite' }
if ($Files) { $arguments += '--files' }
Push-Location $InstallDir   # where its settings are
try { & $exe @arguments; $code = $LASTEXITCODE } finally { Pop-Location }
exit $code
