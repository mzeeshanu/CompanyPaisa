<#
.SYNOPSIS
  Publishes and installs CompanyPaisa.Agent as a Windows Service running under your own user account (not SYSTEM).

.DESCRIPTION
  Examples:
    powershell -ExecutionPolicy Bypass -File tools\install-agent-service.ps1 -ControlPlaneUrl "https://admin.companypaisa.com" -SigningKey "<key>"
    powershell -ExecutionPolicy Bypass -File tools\install-agent-service.ps1 -Uninstall
#>
param(
    [string]$ControlPlaneUrl = "https://admin.companypaisa.com",
    [string]$SigningKey = "",
    [string]$CfAccessClientId = "",
    [string]$CfAccessClientSecret = "",
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA "CompanyPaisa\agent"),
    [switch]$Uninstall
)

$ErrorActionPreference = "Stop"
$serviceName = "CompanyPaisaAgent"
$repo = Split-Path -Parent $PSScriptRoot

if ($Uninstall) {
    if (Get-Service -Name $serviceName -ErrorAction SilentlyContinue) {
        Stop-Service -Name $serviceName -Force -ErrorAction SilentlyContinue
        sc.exe delete $serviceName | Out-Null
        Write-Host "Removed Windows service '$serviceName'."
    } else {
        Write-Host "Service '$serviceName' is not installed."
    }
    exit 0
}

Write-Host "Publishing CompanyPaisa.Agent to $InstallDir ..."
dotnet publish (Join-Path $repo "tools\CompanyPaisa.Agent\CompanyPaisa.Agent.csproj") -c Release -o $InstallDir

$localConfig = @{
    Agent = @{
        ControlPlaneUrl = $ControlPlaneUrl
        SigningKey = $SigningKey
        CfAccessClientId = $CfAccessClientId
        CfAccessClientSecret = $CfAccessClientSecret
        RepoRoot = $repo
    }
} | ConvertTo-Json -Depth 4
Set-Content -Path (Join-Path $InstallDir "appsettings.Local.json") -Value $localConfig -Encoding utf8

$exePath = Join-Path $InstallDir "CompanyPaisa.Agent.exe"
$cred = Get-Credential -UserName "$env:USERDOMAIN\$env:USERNAME" -Message "Enter your Windows password so CompanyPaisaAgent runs under your account (not SYSTEM)."

if (Get-Service -Name $serviceName -ErrorAction SilentlyContinue) {
    Stop-Service -Name $serviceName -Force -ErrorAction SilentlyContinue
    sc.exe delete $serviceName | Out-Null
    Start-Sleep -Seconds 2
}

New-Service -Name $serviceName `
    -BinaryPathName "`"$exePath`"" `
    -DisplayName "CompanyPaisa Jobs Agent" `
    -Description "Outbound-only scheduled and ad-hoc data jobs agent for CompanyPaisa." `
    -StartupType Automatic `
    -Credential $cred | Out-Null

Start-Service -Name $serviceName
Write-Host "Installed and started '$serviceName'. Open $ControlPlaneUrl to see it online!"
