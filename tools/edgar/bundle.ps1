<#
.SYNOPSIS
  Puts the annual-report reader, with a Python of its own, in a folder: for the worker, whose PC has no Python (CP-171).

.DESCRIPTION
  Copies the pinned environment that run.ps1 uses, and the Python it was made with, so the worker reads reports with exactly
  the versions tested here. Part of publishing the worker (CompanyPaisa.Agent.csproj). By hand:
      powershell -ExecutionPolicy Bypass -File tools\edgar\bundle.ps1 -Out C:\somewhere\edgar
#>
param([Parameter(Mandatory)][string]$Out, [string]$Venv = $env:COMPANYPAISA_EDGAR_VENV)

$ErrorActionPreference = 'Stop'
if (-not $Venv) {
    $Venv = Join-Path $PSScriptRoot '.venv'
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'run.ps1') --help | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not set up the Python environment (tools/edgar/run.ps1).' }
}
# Line by line: git may give the two copies different line endings.
if (Compare-Object @(Get-Content (Join-Path $Venv 'requirements.installed')) @(Get-Content (Join-Path $PSScriptRoot 'requirements.txt'))) {
    throw "$Venv does not hold what requirements.txt asks for."
}
$base = (Get-Content (Join-Path $Venv 'pyvenv.cfg') | Where-Object { $_ -match '^home\s*=' }) -replace '^home\s*=\s*', ''

# robocopy answers below 8 when all went well.
function Copy-Folder([string]$from, [string]$to, [string[]]$options) {
    & robocopy $from $to /E /NFL /NDL /NJH /NJS /NP /R:2 /W:1 /MT:16 @options | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copying $from failed (robocopy $LASTEXITCODE)." }
}
if (Test-Path $Out) { Remove-Item -Recurse -Force $Out }
$python = Join-Path $Out 'python'
New-Item -ItemType Directory -Force $python | Out-Null
Copy-Item (Join-Path $base 'python.exe'), (Join-Path $base '*.dll'), (Join-Path $base 'LICENSE.txt') $python
Copy-Folder (Join-Path $base 'DLLs') (Join-Path $python 'DLLs') @('/XF', 'tcl*.dll', 'tk*.dll', '_tkinter.pyd')
Copy-Folder (Join-Path $base 'Lib') (Join-Path $python 'Lib') @('/XD', '__pycache__', 'site-packages', 'test', 'tkinter', 'idlelib', 'turtledemo', 'ensurepip')
Copy-Folder (Join-Path $Venv 'Lib\site-packages') (Join-Path $python 'Lib\site-packages') @('/XD', '__pycache__', 'pip', 'pip-*')
# Only these folders: not another Python's packages, the registry's or PYTHONPATH's.
Set-Content -Path (Join-Path $python 'python313._pth') -Value "Lib`r`nDLLs`r`nLib\site-packages" -Encoding ascii
Copy-Item (Join-Path $PSScriptRoot 'extract.py') $Out

& (Join-Path $python 'python.exe') -I -B -c 'import edgar, pyarrow, sys; assert sys.prefix.lower() in edgar.__file__.lower(), edgar.__file__; print(edgar.__version__)'
if ($LASTEXITCODE -ne 0) { throw 'The bundled Python does not start.' }
exit 0
