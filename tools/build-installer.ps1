<#
.SYNOPSIS
  Builds CompanyPaisaSetup.exe: the worker with everything in it, in one file to install on any Windows PC (CP-172).

.DESCRIPTION
      powershell -ExecutionPolicy Bypass -File tools\build-installer.ps1
      powershell -ExecutionPolicy Bypass -File tools\build-installer.ps1 -Out C:\somewhere

  Takes a few minutes. It holds no keys and none of this PC's settings; the build stops if any got in. Build it from main:
  the hand-kept lists inside are this checkout's. The version is the date and time (UTC), so a later build is a higher one.
#>
param([string]$Out = (Join-Path (Split-Path -Parent $PSScriptRoot) 'artifacts\installer'))

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$now = (Get-Date).ToUniversalTime()
$version = '{0}.{1}.{2}' -f $now.Year, [int]$now.ToString('MMdd'), [int]$now.ToString('HHmm')
$work = Join-Path ([IO.Path]::GetTempPath()) ('cp-installer-' + [guid]::NewGuid().ToString('N'))
$app = Join-Path $work 'app'

function Invoke-Dotnet { & dotnet @args; if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed (exit code $LASTEXITCODE)." } }
try {
    $setup = Join-Path $repo 'tools\CompanyPaisa.Setup\CompanyPaisa.Setup.csproj'
    Write-Host "Building version $version ..."
    Invoke-Dotnet publish (Join-Path $repo 'tools\CompanyPaisa.Agent\CompanyPaisa.Agent.csproj') -c Release -r win-x64 -p:Worker=true "-p:Version=$version" -v quiet -nologo -o $app
    # The setup without a version in it goes along: it uninstalls.
    Invoke-Dotnet build $setup -c Release "-p:Version=$version" -v quiet -nologo -o (Join-Path $work 'stub')
    New-Item -ItemType Directory -Force (Join-Path $app 'setup'), $Out | Out-Null
    Copy-Item (Join-Path $work 'stub\CompanyPaisaSetup.exe') (Join-Path $app 'setup')

    $private = Get-ChildItem $app -Recurse -File -Filter '*.Local.json'
    if ($private) { throw "Private settings ended up in the installer: $($private.FullName -join ', ')" }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $payload = Join-Path $work 'payload.zip'
    # Windows PowerShell's own zip writer puts backslashes in the names; tar doesn't, and is part of Windows.
    & "$env:SystemRoot\System32\tar.exe" -a -c -f $payload -C $app .
    if ($LASTEXITCODE -ne 0) { throw 'Packing failed.' }
    Invoke-Dotnet build $setup -c Release "-p:Version=$version" "-p:Payload=$payload" --no-incremental -v quiet -nologo -o (Join-Path $work 'full')

    $target = Join-Path $Out "CompanyPaisaSetup-$version.exe"
    Copy-Item (Join-Path $work 'full\CompanyPaisaSetup.exe') $target
    $hash = (Get-FileHash $target -Algorithm SHA256).Hash.ToLowerInvariant()
    Write-Host ("{0}  {1:N0} MB`nSHA-256 {2}" -f $target, ((Get-Item $target).Length / 1MB), $hash)
}
finally {
    if (Test-Path $work) { Remove-Item -Recurse -Force $work }
}
