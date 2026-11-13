#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Uploads CodeSoupCafe.Maui package to NuGet.org

.DESCRIPTION
    This script uploads the CodeSoupCafe.Maui NuGet package to NuGet.org.
    Requires a valid NuGet API key.

.PARAMETER ApiKey
    NuGet API key for authentication. If not provided, will use NUGET_API_KEY environment variable.

.EXAMPLE
    .\upload-to-nuget.ps1 -ApiKey "your-api-key-here"

.EXAMPLE
    $env:NUGET_API_KEY = "your-api-key-here"
    .\upload-to-nuget.ps1

.NOTES
    Get your API key from: https://www.nuget.org/account/apikeys
#>

param(
    [Parameter(Mandatory=$false)]
    [string]$ApiKey
)

. "$PSScriptRoot\scripts\codesoupcafe-console.ps1"

# Package configuration: the version comes from the csproj, so the path never goes stale.
$ProjectPath = Join-Path $PSScriptRoot "CodeSoupCafe.Maui.csproj"
$PackageVersion = ([xml](Get-Content $ProjectPath -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$NuGetSource = "https://api.nuget.org/v3/index.json"

Show-LaunchBanner -Subtitle "push", "v$PackageVersion", "nuget.org"

if ([string]::IsNullOrWhiteSpace($PackageVersion)) {
    Write-Failure "No <Version> in $ProjectPath"
    exit 1
}
$PackagePath = Join-Path $PSScriptRoot "..\LocalNuGetPackages\CodeSoupCafe.Maui.$PackageVersion.nupkg"

# Get API key from parameter or environment variable
if ([string]::IsNullOrWhiteSpace($ApiKey)) {
    $ApiKey = $env:NUGET_API_KEY
}

if ([string]::IsNullOrWhiteSpace($ApiKey)) {
    Write-Failure "NuGet API key not provided"
    Write-Host ""
    Write-Note "Usage:  .\upload-to-nuget.ps1 -ApiKey YOUR_API_KEY"
    Write-Note "Or set: `$env:NUGET_API_KEY = 'YOUR_API_KEY'"
    Write-Note "Get your API key from: https://www.nuget.org/account/apikeys"
    exit 1
}

# Verify package exists
if (-not (Test-Path $PackagePath)) {
    Write-Failure "Package not found at $PackagePath"
    exit 1
}

$package = Get-Item $PackagePath
Write-LaunchDetail "Package" $package.FullName
Write-LaunchDetail "Size" ("{0:N1} MB" -f ($package.Length / 1MB))
Write-LaunchDetail "Source" $NuGetSource
Write-Host ""
Write-Step "Uploading CodeSoupCafe.Maui $PackageVersion to NuGet.org"
Write-Host ""

$stopwatch = [Diagnostics.Stopwatch]::StartNew()
dotnet nuget push $PackagePath --api-key $ApiKey --source $NuGetSource
$exitCode = $LASTEXITCODE

Write-Host ""
if ($exitCode -ne 0) {
    Write-Failure "Upload failed with exit code $exitCode after $(Format-Elapsed $stopwatch.Elapsed)."
    exit 1
}
Write-Success "Package uploaded to NuGet.org in $(Format-Elapsed $stopwatch.Elapsed)."
Write-LaunchDetail "View" "https://www.nuget.org/packages/CodeSoupCafe.Maui/"
