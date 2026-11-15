<#
.SYNOPSIS
    Packs CodeSoupCafe.Maui into a local NuGet feed for the platforms you name.

.DESCRIPTION
    Windows counterpart of pack.sh. Platforms: ios, maccatalyst, android, windows, all.
    The default is android and ios. net10.0 is always packed.
    PACK_OUT sets the output folder (default: ~\Projects\LocalNuGetPackages).

.EXAMPLE
    .\scripts\pack.ps1
.EXAMPLE
    .\scripts\pack.ps1 ios android windows
#>
param(
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$Platforms = @('android', 'ios')
)
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$outDir = if ($env:PACK_OUT) { $env:PACK_OUT } else { Join-Path $HOME 'Projects\LocalNuGetPackages' }

$map = @{
    ios         = @('net10.0-ios')
    maccatalyst = @('net10.0-maccatalyst')
    android     = @('net10.0-android')
    windows     = @('net10.0-windows10.0.19041.0')
    all         = @('net10.0-ios', 'net10.0-maccatalyst', 'net10.0-android', 'net10.0-windows10.0.19041.0')
}

# net10.0 is always packed: it has no platform code and the unit tests use it.
$frameworks = @('net10.0')
foreach ($platform in $Platforms) {
    $key = $platform.ToLowerInvariant()
    if (-not $map.ContainsKey($key)) {
        throw "Unknown platform '$platform'. Use: ios, maccatalyst, android, windows, all"
    }
    $frameworks += $map[$key]
}
$tfmList = ($frameworks | Select-Object -Unique) -join ';'
Write-Host "Packing: $tfmList"

New-Item -ItemType Directory -Force -Path $outDir | Out-Null
# MSBuild reads %3B as a semicolon. Windows PowerShell 5.1 drops inner quotes, so a quoted list splits into switches.
$escapedTfmList = ($frameworks | Select-Object -Unique) -join '%3B'
dotnet pack (Join-Path $repoRoot 'CodeSoupCafe.Maui.csproj') -c Release -o $outDir "-p:TargetFrameworks=$escapedTfmList"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
