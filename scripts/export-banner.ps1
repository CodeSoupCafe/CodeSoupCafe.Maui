# launcher-console README banner export. Copied verbatim from ~/.claude/skills/launcher-console/scripts. Do not edit the copy.
# Captures the real console banner and writes it to assets/banner.svg for the README. Run it after a theme change.
# With -MascotOnly it writes only the mascot, cropped tight with no padding, for an app header or splash.
param(
    # Theme file to load. Defaults to the one *-console.ps1 next to this script.
    [string]$Theme,
    # Mode words under the tagline. Defaults to $script:BannerSubtitle from the theme.
    [string[]]$Subtitle,
    # Writes the mascot rows alone instead of the full banner.
    [switch]$MascotOnly,
    # Defaults to assets/banner.svg, or assets/mascot.svg with -MascotOnly.
    [string]$OutputPath
)
if (-not $OutputPath) { $OutputPath = if ($MascotOnly) { "$PSScriptRoot\..\assets\mascot.svg" } else { "$PSScriptRoot\..\assets\banner.svg" } }

if (-not $Theme) {
    $themes = @(Get-ChildItem -Path $PSScriptRoot -Filter '*-console.ps1' | Where-Object { $_.Name -ne 'launcher-console.ps1' })
    if ($themes.Count -ne 1) { throw "Found $($themes.Count) theme files in $PSScriptRoot. Pass -Theme <path>." }
    $Theme = $themes[0].FullName
}
. $Theme
if (-not $Subtitle) { $Subtitle = $script:BannerSubtitle }

# Force color and a wide terminal so the capture uses the side-by-side layout.
$script:UseColor = $true
function Get-ConsoleWidth { return 200 }

$cellWidth = 10
$cellHeight = 20
$stroke = 1.6
$terminalForeground = @(204, 204, 204)
# The console indents every banner line by two cells, so the banner keeps two cells on the right too. The mascot alone has no indent.
$padding = if ($MascotOnly) { 0 } else { 16 }
$indentColumns = if ($MascotOnly) { 0 } else { 2 }

function ConvertTo-HexColor([int[]]$Color) { '#{0:x2}{1:x2}{2:x2}' -f $Color[0], $Color[1], $Color[2] }

# Splits one line of ANSI text into cells of character, foreground and background.
function ConvertFrom-AnsiLine([string]$Line) {
    $foreground = $terminalForeground
    $background = $null
    $index = 0
    while ($index -lt $Line.Length) {
        if ($Line[$index] -eq [char]27 -and $index + 1 -lt $Line.Length -and $Line[$index + 1] -eq '[') {
            $end = $Line.IndexOf('m', $index)
            $codes = @($Line.Substring($index + 2, $end - $index - 2) -split ';' | ForEach-Object { [int]$_ })
            $position = 0
            while ($position -lt $codes.Count) {
                switch ($codes[$position]) {
                    0 { $foreground = $terminalForeground; $background = $null; $position += 1 }
                    38 { $foreground = $codes[($position + 2)..($position + 4)]; $position += 5 }
                    48 { $background = $codes[($position + 2)..($position + 4)]; $position += 5 }
                    default { $position += 1 }
                }
            }
            $index = $end + 1
            continue
        }
        $codePoint = [int]$Line[$index]
        if ([char]::IsHighSurrogate($Line[$index]) -and $index + 1 -lt $Line.Length) { $codePoint = [char]::ConvertToUtf32($Line[$index], $Line[$index + 1]); $index++ }
        [pscustomobject]@{ Character = $codePoint; Foreground = $foreground; Background = $background }
        $index++
    }
}

function Add-Rect($Builder, [double]$X, [double]$Y, [double]$Width, [double]$Height, [string]$Fill) {
    [void]$Builder.AppendLine(('  <rect x="{0}" y="{1}" width="{2}" height="{3}" fill="{4}"/>' -f $X, $Y, $Width, $Height, $Fill))
}

# Thin strokes for box-drawing lines, in cell-relative units.
function Add-HorizontalLine($Builder, $X, $Y, [double]$From, [double]$To, [double]$At, $Fill) {
    Add-Rect $Builder ($X + $From - $stroke / 2) ($Y + $At - $stroke / 2) ($To - $From + $stroke) $stroke $Fill
}
function Add-VerticalLine($Builder, $X, $Y, [double]$At, [double]$From, [double]$To, $Fill) {
    Add-Rect $Builder ($X + $At - $stroke / 2) ($Y + $From - $stroke / 2) $stroke ($To - $From + $stroke) $Fill
}

# Draws one glyph as shapes. Returns $false when the glyph is plain text.
function Add-Glyph($Builder, [int]$Character, [double]$X, [double]$Y, [string]$Fill) {
    $w = $cellWidth; $h = $cellHeight; $middle = $h / 2
    $near = 3; $far = 7; $upper = 8; $lower = 12
    if ($Character -ge 0x1FB00 -and $Character -le 0x1FB3B) {
        # Sextant: bits 1 top-left, 2 top-right, 4 middle-left, 8 middle-right, 16 bottom-left, 32 bottom-right.
        $bits = $Character - 0x1FB00 + 1
        if ($bits -ge 21) { $bits++ }
        if ($bits -ge 42) { $bits++ }
        for ($index = 0; $index -lt 6; $index++) {
            if ($bits -band (1 -shl $index)) { Add-Rect $Builder ($X + ($index % 2) * $w / 2) ($Y + [Math]::Floor($index / 2) * $h / 3) ($w / 2) ($h / 3) $Fill }
        }
        return $true
    }
    switch ($Character) {
        0x2588 { Add-Rect $Builder $X $Y $w $h $Fill }
        0x2580 { Add-Rect $Builder $X $Y $w ($h / 2) $Fill }
        0x2584 { Add-Rect $Builder $X ($Y + $h / 2) $w ($h / 2) $Fill }
        0x258C { Add-Rect $Builder $X $Y ($w / 2) $h $Fill }
        0x2590 { Add-Rect $Builder ($X + $w / 2) $Y ($w / 2) $h $Fill }
        0x2598 { Add-Rect $Builder $X $Y ($w / 2) ($h / 2) $Fill }
        0x259D { Add-Rect $Builder ($X + $w / 2) $Y ($w / 2) ($h / 2) $Fill }
        0x2596 { Add-Rect $Builder $X ($Y + $h / 2) ($w / 2) ($h / 2) $Fill }
        0x2597 { Add-Rect $Builder ($X + $w / 2) ($Y + $h / 2) ($w / 2) ($h / 2) $Fill }
        0x259A { Add-Rect $Builder $X $Y ($w / 2) ($h / 2) $Fill; Add-Rect $Builder ($X + $w / 2) ($Y + $h / 2) ($w / 2) ($h / 2) $Fill }
        0x259E { Add-Rect $Builder ($X + $w / 2) $Y ($w / 2) ($h / 2) $Fill; Add-Rect $Builder $X ($Y + $h / 2) ($w / 2) ($h / 2) $Fill }
        0x259B { Add-Rect $Builder $X $Y $w ($h / 2) $Fill; Add-Rect $Builder $X ($Y + $h / 2) ($w / 2) ($h / 2) $Fill }
        0x259C { Add-Rect $Builder $X $Y $w ($h / 2) $Fill; Add-Rect $Builder ($X + $w / 2) ($Y + $h / 2) ($w / 2) ($h / 2) $Fill }
        0x2599 { Add-Rect $Builder $X $Y ($w / 2) ($h / 2) $Fill; Add-Rect $Builder $X ($Y + $h / 2) $w ($h / 2) $Fill }
        0x259F { Add-Rect $Builder ($X + $w / 2) $Y ($w / 2) ($h / 2) $Fill; Add-Rect $Builder $X ($Y + $h / 2) $w ($h / 2) $Fill }
        0x2500 { Add-HorizontalLine $Builder $X $Y 0 $w $middle $Fill }
        0x2502 { Add-VerticalLine $Builder $X $Y ($w / 2) 0 $h $Fill }
        0x2550 { Add-HorizontalLine $Builder $X $Y 0 $w $upper $Fill; Add-HorizontalLine $Builder $X $Y 0 $w $lower $Fill }
        0x2551 { Add-VerticalLine $Builder $X $Y $near 0 $h $Fill; Add-VerticalLine $Builder $X $Y $far 0 $h $Fill }
        0x2554 {
            Add-HorizontalLine $Builder $X $Y $near $w $upper $Fill; Add-VerticalLine $Builder $X $Y $near $upper $h $Fill
            Add-HorizontalLine $Builder $X $Y $far $w $lower $Fill; Add-VerticalLine $Builder $X $Y $far $lower $h $Fill
        }
        0x2557 {
            Add-HorizontalLine $Builder $X $Y 0 $far $upper $Fill; Add-VerticalLine $Builder $X $Y $far $upper $h $Fill
            Add-HorizontalLine $Builder $X $Y 0 $near $lower $Fill; Add-VerticalLine $Builder $X $Y $near $lower $h $Fill
        }
        0x255A {
            Add-HorizontalLine $Builder $X $Y $near $w $lower $Fill; Add-VerticalLine $Builder $X $Y $near 0 $lower $Fill
            Add-HorizontalLine $Builder $X $Y $far $w $upper $Fill; Add-VerticalLine $Builder $X $Y $far 0 $upper $Fill
        }
        0x255D {
            Add-HorizontalLine $Builder $X $Y 0 $far $lower $Fill; Add-VerticalLine $Builder $X $Y $far 0 $lower $Fill
            Add-HorizontalLine $Builder $X $Y 0 $near $upper $Fill; Add-VerticalLine $Builder $X $Y $near 0 $upper $Fill
        }
        0x25CF { [void]$Builder.AppendLine(('  <circle cx="{0}" cy="{1}" r="4" fill="{2}"/>' -f ($X + $w / 2), ($Y + $middle), $Fill)) }
        default { return $false }
    }
    return $true
}

if ($MascotOnly) {
    if (-not $script:MascotRows -and -not $script:MascotPixelRows) { throw "The theme $Theme has no MascotRows or MascotPixelRows." }
    $lines = @(Get-MascotLines)
} else {
    $lines = @(Show-LaunchBanner -Subtitle $Subtitle 6>&1 | ForEach-Object { [string]$_ })
}
$grid = @($lines | ForEach-Object { , @(ConvertFrom-AnsiLine $_) })
$columns = ($grid | ForEach-Object { $_.Count } | Measure-Object -Maximum).Maximum
$width = ($columns + $indentColumns) * $cellWidth + $padding * 2
$height = $grid.Count * $cellHeight + $padding * 2

$builder = New-Object Text.StringBuilder
[void]$builder.AppendLine("<svg xmlns=`"http://www.w3.org/2000/svg`" width=`"$width`" height=`"$height`" viewBox=`"0 0 $width $height`" shape-rendering=`"crispEdges`">")
[void]$builder.AppendLine("  <g font-family=`"Consolas, 'Cascadia Mono', Menlo, monospace`" font-size=`"16`" xml:space=`"preserve`">")

for ($row = 0; $row -lt $grid.Count; $row++) {
    $cells = $grid[$row]
    for ($column = 0; $column -lt $cells.Count; $column++) {
        $cell = $cells[$column]
        $x = $padding + $column * $cellWidth
        $y = $padding + $row * $cellHeight
        if ($cell.Background) { Add-Rect $builder $x $y $cellWidth $cellHeight (ConvertTo-HexColor $cell.Background) }
        if ($cell.Character -eq 32) { continue }
        $fill = ConvertTo-HexColor $cell.Foreground
        if (-not (Add-Glyph $builder $cell.Character $x $y $fill)) {
            $text = [Security.SecurityElement]::Escape([char]::ConvertFromUtf32($cell.Character))
            [void]$builder.AppendLine(('  <text x="{0}" y="{1}" fill="{2}">{3}</text>' -f $x, ($y + 15), $fill, $text))
        }
    }
}

[void]$builder.AppendLine('  </g>')
[void]$builder.AppendLine('</svg>')
$fullPath = [IO.Path]::GetFullPath($OutputPath)
$directory = Split-Path -Parent $fullPath
if (-not (Test-Path $directory)) { New-Item -ItemType Directory -Path $directory | Out-Null }
[IO.File]::WriteAllText($fullPath, $builder.ToString(), (New-Object Text.UTF8Encoding $false))
Write-Success "$(if ($MascotOnly) { 'Mascot' } else { 'Banner' }) written to $fullPath"
