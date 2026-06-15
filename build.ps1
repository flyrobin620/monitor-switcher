# Builds MonitorSwitcher.exe with the in-box .NET Framework C# compiler.
# Requires nothing beyond a normal Windows install: no SDK, NuGet or internet.

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw 'Could not find csc.exe. Is the .NET Framework 4.x installed?'
}

$sources = Get-ChildItem -Path $here -Filter *.cs | ForEach-Object { $_.FullName }
$out = Join-Path $here 'MonitorSwitcher.exe'

& $csc /nologo /target:winexe /optimize+ `
    "/out:$out" `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "Build failed (csc exit code $LASTEXITCODE)."
}
Write-Host "Built $out" -ForegroundColor Green
