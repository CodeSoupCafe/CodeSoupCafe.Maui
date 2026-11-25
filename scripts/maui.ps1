# Windows entry to the maui-build skill. It starts the shared bash driver in Git Bash, so bash gets this shell's environment.
# Verbatim copy of ~/.claude/skills/maui-build/assets/maui.ps1. Do not edit the copy. Example: .\scripts\maui.ps1 run android --mode release

$driver = Join-Path $HOME '.claude\skills\maui-build\scripts\maui.sh'
if (-not (Test-Path $driver)) {
    Write-Host "The maui-build skill is not installed. Unzip tools\maui-build.zip into $HOME\.claude\skills." -ForegroundColor Red
    exit 1
}

# "bash" alone can resolve to WSL, so Git Bash is called by its full path.
$gitBash = Join-Path $env:ProgramFiles 'Git\bin\bash.exe'
if (-not (Test-Path $gitBash)) {
    Write-Host "Git Bash was not found at $gitBash. Install Git for Windows." -ForegroundColor Red
    exit 1
}

$repository = (Split-Path -Parent $PSScriptRoot) -replace '\\', '/'
$verb = if ($args.Count -gt 0) { $args[0] } else { 'help' }
$rest = @($args | Select-Object -Skip 1)
# --repo goes right after the verb, so it never lands behind a "--" pass-through marker.
& $gitBash ($driver -replace '\\', '/') $verb --repo $repository @rest
exit $LASTEXITCODE
