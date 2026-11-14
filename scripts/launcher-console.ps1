# launcher-console engine. Copied verbatim from ~/.claude/skills/launcher-console/scripts. Do not edit the copy.
# A project theme file sets $script:Console* and $script:Mascot* and then dot-sources this file.
# A mascot is either MascotRows (one palette cell per character) or MascotPixelRows (two rows and two columns per cell, plain colors).
# The source stays ASCII so Windows PowerShell 5.1 reads it without a BOM. Glyphs come from code points.

if (-not $script:ConsoleTitle)   { $script:ConsoleTitle = 'LAUNCHER' }
if (-not $script:ConsoleTagline) { $script:ConsoleTagline = '' }
if (-not $script:GradientStops)  { $script:GradientStops = @(@(0, 229, 255), @(124, 92, 255), @(255, 64, 200)) }
if (-not $script:Accent)  { $script:Accent  = @(0, 229, 255) }
if (-not $script:Success) { $script:Success = @(80, 250, 123) }
if (-not $script:Failure) { $script:Failure = @(255, 85, 85) }
if (-not $script:Warning) { $script:Warning = @(255, 200, 0) }
if (-not $script:Muted)   { $script:Muted   = @(150, 160, 185) }
if (-not $script:Dim)     { $script:Dim     = @(95, 105, 130) }
if (-not $script:MascotPalette) { $script:MascotPalette = @{} }
if (-not $script:MascotRows)    { $script:MascotRows = @() }
if (-not $script:MascotPixelRows) { $script:MascotPixelRows = @() }
if (-not $script:MascotRowsPerCell) { $script:MascotRowsPerCell = 2 }
if (-not $script:TargetNoun)    { $script:TargetNoun = 'device' }

$script:Esc = [char]27
$script:UseColor = -not $env:NO_COLOR

# Title cells: '#' full block, '[' ']' '{' '}' corners, '=' and '|' edges, 'v' '^' half blocks.
$script:TitleMap = @{ '#' = 0x2588; '[' = 0x2554; ']' = 0x2557; '{' = 0x255A; '}' = 0x255D; '=' = 0x2550; '|' = 0x2551; 'v' = 0x2584; '^' = 0x2580 }
$script:TitleGlyphs = @{
    'A' = @(' #####] ', '##[==##]', '#######|', '##[==##|', '##|  ##|', '{=}  {=}')
    'B' = @('######] ', '##[==##]', '######[}', '##[==##]', '######[}', '{=====} ')
    'C' = @(' ######]', '##[====}', '##|     ', '##|     ', '{######]', ' {=====}')
    'D' = @('######] ', '##[==##]', '##|  ##|', '##|  ##|', '######[}', '{=====} ')
    'E' = @('#######]', '##[====}', '#####]  ', '##[==}  ', '#######]', '{======}')
    'F' = @('#######]', '##[====}', '#####]  ', '##[==}  ', '##|     ', '{=}     ')
    'G' = @(' ######] ', '##[====} ', '##|  ###]', '##|   ##|', '{######[}', ' {=====} ')
    'H' = @('##]  ##]', '##|  ##|', '#######|', '##[==##|', '##|  ##|', '{=}  {=}')
    'I' = @('##]', '##|', '##|', '##|', '##|', '{=}')
    'J' = @('     ##]', '     ##|', '     ##|', '##   ##|', '{#####[}', ' {====} ')
    'K' = @('##]  ##]', '##| ##[}', '#####[} ', '##[=##] ', '##|  ##]', '{=}  {=}')
    'L' = @('##]     ', '##|     ', '##|     ', '##|     ', '#######]', '{======}')
    'M' = @('###]   ###]', '####] ####|', '##[####[##|', '##|{##[}##|', '##| {=} ##|', '{=}     {=}')
    'N' = @('###]   ##]', '####]  ##|', '##[##] ##|', '##|{##]##|', '##| {####|', '{=}  {===}')
    'O' = @(' ######] ', '##[===##]', '##|   ##|', '##|   ##|', '{######[}', ' {=====} ')
    'P' = @('######] ', '##[==##]', '######[}', '##[===} ', '##|     ', '{=}     ')
    'Q' = @(' ######] ', '##[===##]', '##|   ##|', '##|vv ##|', '{######[}', ' {==^^=} ')
    'R' = @('######] ', '##[==##]', '######[}', '##[==##]', '##|  ##|', '{=}  {=}')
    'S' = @('#######]', '##[====}', '#######]', '{====##|', '#######|', '{======}')
    'T' = @('########]', '{==##[==}', '   ##|   ', '   ##|   ', '   ##|   ', '   {=}   ')
    'U' = @('##]   ##]', '##|   ##|', '##|   ##|', '##|   ##|', '{######[}', ' {=====} ')
    'V' = @('##]   ##]', '##|   ##|', '##|   ##|', '{##] ##[}', ' {####[} ', '  {===}  ')
    'W' = @('##]    ##]', '##|    ##|', '##| #] ##|', '##|###]##|', '{###[###[}', ' {==}{==} ')
    'X' = @('##]  ##]', '{##]##[}', ' {###[} ', ' ##[##] ', '##[} ##]', '{=}  {=}')
    'Y' = @('##]   ##]', '{##] ##[}', ' {####[} ', '  {##[}  ', '   ##|   ', '   {=}   ')
    'Z' = @('#######]', '{==###[}', '  ###[} ', ' ###[}  ', '#######]', '{======}')
    '0' = @(' ######] ', '##[=####]', '##|##[##|', '####[}##|', '{######[}', ' {=====} ')
    '1' = @(' ##]', '###|', '{##|', ' ##|', ' ##|', ' {=}')
    '2' = @('######] ', '{====##]', ' #####[}', '##[===} ', '#######]', '{======}')
    '3' = @('######] ', '{====##]', ' #####[}', ' {===##]', '######[}', '{=====} ')
    '4' = @('##]  ##]', '##|  ##|', '#######|', '{====##|', '     ##|', '     {=}')
    '5' = @('#######]', '##[====}', '#######]', '{====##|', '#######|', '{======}')
    '6' = @(' ######] ', '##[====} ', '#######] ', '##[===##]', '{######[}', ' {=====} ')
    '7' = @('#######]', '{====##|', '    ##[}', '   ##[} ', '   ##|  ', '   {=}  ')
    '8' = @(' #####] ', '##[==##]', '{#####[}', '##[==##]', '{#####[}', ' {====} ')
    '9' = @(' #####] ', '##[==##]', '{######|', ' {===##|', ' #####[}', ' {====} ')
    '-' = @('      ', '      ', '#####]', '{====}', '      ', '      ')
    '.' = @('   ', '   ', '   ', '   ', '##]', '{=}')
    ',' = @('   ', '   ', '   ', '   ', '##]', '#[}')
    ' ' = @('  ', '  ', '  ', '  ', '  ', '  ')
}

try { [Console]::OutputEncoding = [Text.Encoding]::UTF8 } catch { }

function Format-Color {
    param([string]$Text, [int[]]$Foreground, [int[]]$Background)
    if (-not $script:UseColor) { return $Text }
    $code = "$Esc[38;2;$($Foreground[0]);$($Foreground[1]);$($Foreground[2])m"
    if ($Background) { $code += "$Esc[48;2;$($Background[0]);$($Background[1]);$($Background[2])m" }
    return "$code$Text$Esc[0m"
}

function Get-GradientColor([double]$Position) {
    $stops = $script:GradientStops
    $scaled = [Math]::Min([Math]::Max($Position, 0), 1) * ($stops.Count - 1)
    $index = [Math]::Min([int][Math]::Floor($scaled), $stops.Count - 2)
    $fraction = $scaled - $index
    $from = $stops[$index]
    $to = $stops[$index + 1]
    return @(
        [int]($from[0] + ($to[0] - $from[0]) * $fraction),
        [int]($from[1] + ($to[1] - $from[1]) * $fraction),
        [int]($from[2] + ($to[2] - $from[2]) * $fraction))
}

# Unknown characters print as a space so a typo in the title never throws.
function Get-TitleRows([string]$Word) {
    $rows = @('', '', '', '', '', '')
    foreach ($letter in $Word.ToUpperInvariant().ToCharArray()) {
        $glyph = $script:TitleGlyphs[[string]$letter]
        if (-not $glyph) { $glyph = $script:TitleGlyphs[' '] }
        for ($row = 0; $row -lt 6; $row++) { $rows[$row] += $glyph[$row] }
    }
    return $rows
}

# Blocks take the gradient. Edges take a darker copy, which gives the letters depth.
function Format-TitleRow([string]$Row) {
    $builder = New-Object Text.StringBuilder
    for ($column = 0; $column -lt $Row.Length; $column++) {
        $cell = [string]$Row[$column]
        if ($cell -eq ' ') { [void]$builder.Append(' '); continue }
        $color = Get-GradientColor ($column / [Math]::Max($Row.Length - 1, 1))
        if ($cell -ne '#') { $color = @([int]($color[0] * 0.45), [int]($color[1] * 0.45), [int]($color[2] * 0.45)) }
        [void]$builder.Append((Format-Color ([string][char]$script:TitleMap[$cell]) $color))
    }
    return $builder.ToString()
}

function Format-MascotRow([string]$Row) {
    $builder = New-Object Text.StringBuilder
    foreach ($cell in $Row.ToCharArray()) {
        $style = $script:MascotPalette[[string]$cell]
        if (-not $style) { [void]$builder.Append($cell); continue }
        [void]$builder.Append((Format-Color ([string][char]$style.Glyph) $style.Foreground $style.Background))
    }
    return $builder.ToString()
}

# Quadrant glyphs by sub-pixel bits: 8 top-left, 4 top-right, 2 bottom-left, 1 bottom-right.
$script:QuadrantGlyphs = @{ 15 = 0x2588; 12 = 0x2580; 3 = 0x2584; 10 = 0x258C; 5 = 0x2590; 8 = 0x2598; 4 = 0x259D; 2 = 0x2596; 1 = 0x2597; 9 = 0x259A; 6 = 0x259E; 14 = 0x259B; 13 = 0x259C; 11 = 0x2599; 7 = 0x259F }

# Sextant glyph for a 2 x 3 cell. Bits: 1 top-left, 2 top-right, 4 middle-left, 8 middle-right, 16 bottom-left, 32 bottom-right.
function Get-SextantGlyph([int]$Bits) {
    switch ($Bits) {
        63 { return [string][char]0x2588 }
        21 { return [string][char]0x258C }
        42 { return [string][char]0x2590 }
    }
    $index = $Bits - 1
    if ($Bits -gt 21) { $index-- }
    if ($Bits -gt 42) { $index-- }
    return [char]::ConvertFromUtf32(0x1FB00 + $index)
}

# Pixel mascots: MascotRowsPerCell pixel rows (2 or 3) and two columns make one cell. The first color draws the glyph, a second fills the rest.
function Format-MascotPixelRows([string[]]$Rows) {
    $builder = New-Object Text.StringBuilder
    $perCell = $Rows.Count
    for ($column = 0; $column -lt $Rows[0].Length; $column += 2) {
        $cells = @(foreach ($row in $Rows) { $row[$column]; $row[$column + 1] })
        $colors = @($cells | Where-Object { $script:MascotPalette.ContainsKey([string]$_) } | Select-Object -Unique)
        if ($colors.Count -eq 0) { [void]$builder.Append(' '); continue }
        $background = if ($colors.Count -gt 1) { $script:MascotPalette[[string]$colors[1]] } else { $null }
        $foreground = $script:MascotPalette[[string]$colors[0]]
        if ($perCell -eq 3) {
            $bits = 0
            for ($index = 0; $index -lt 6; $index++) { if ($cells[$index] -eq $colors[0]) { $bits = $bits -bor (1 -shl $index) } }
            [void]$builder.Append((Format-Color (Get-SextantGlyph $bits) $foreground $background))
        } else {
            $bits = 0
            for ($index = 0; $index -lt 4; $index++) { if ($cells[$index] -eq $colors[0]) { $bits = $bits -bor (8 -shr $index) } }
            [void]$builder.Append((Format-Color ([string][char]$script:QuadrantGlyphs[$bits]) $foreground $background))
        }
    }
    return $builder.ToString()
}

# Mascot width in cells: pixel rows when the theme has them, cell rows otherwise.
function Get-MascotWidth {
    if ($script:MascotPixelRows.Count -gt 0) { return [int][Math]::Ceiling(($script:MascotPixelRows | Measure-Object -Property Length -Maximum).Maximum / 2) }
    if ($script:MascotRows.Count -eq 0) { return 0 }
    return [int](($script:MascotRows | Measure-Object -Property Length -Maximum).Maximum)
}

# The mascot as colored console lines, one per cell row.
function Get-MascotLines {
    $width = Get-MascotWidth
    if ($script:MascotPixelRows.Count -gt 0) {
        $perCell = [Math]::Max(2, [Math]::Min(3, [int]$script:MascotRowsPerCell))
        return @(for ($index = 0; $index -lt $script:MascotPixelRows.Count; $index += $perCell) {
            $group = @(for ($offset = 0; $offset -lt $perCell; $offset++) {
                $row = if ($index + $offset -lt $script:MascotPixelRows.Count) { $script:MascotPixelRows[$index + $offset] } else { '' }
                $row.PadRight($width * 2)
            })
            Format-MascotPixelRows $group
        })
    }
    return @($script:MascotRows | ForEach-Object { Format-MascotRow $_.PadRight($width) })
}

function Get-ConsoleWidth {
    try {
        $width = $Host.UI.RawUI.WindowSize.Width
        if ($width -gt 0) { return $width }
    } catch { }
    return 120
}

function Write-GradientRule([int]$Length) {
    $line = [string][char]0x2500
    $builder = New-Object Text.StringBuilder
    for ($column = 0; $column -lt $Length; $column++) {
        [void]$builder.Append((Format-Color $line (Get-GradientColor ($column / [Math]::Max($Length - 1, 1)))))
    }
    Write-Host ("  " + $builder.ToString())
}

# Subtitle words print under the tagline joined by dots, for example "run", "Debug", "net10.0-android".
function Show-LaunchBanner {
    param([string[]]$Subtitle, [string]$Title = $script:ConsoleTitle, [string]$Tagline = $script:ConsoleTagline)

    $width = Get-ConsoleWidth
    $mascotWidth = Get-MascotWidth
    $mascot = @(Get-MascotLines)
    $dot = " $([char]0x00B7) "
    $information = @('')
    if ($Tagline) { $information += (Format-Color $Tagline $script:Muted) }
    if ($Subtitle) { $information += (Format-Color ($Subtitle -join $dot) $script:Accent) }
    $wideTitle = Get-TitleRows $Title

    # Without color every mascot cell is the same block, so the mascot needs color.
    if (-not $script:UseColor) { $mascot = @() }

    Write-Host ''
    if ($mascot.Count -gt 0 -and $width -ge $mascotWidth + $wideTitle[0].Length + 8) {
        $panel = @($wideTitle | ForEach-Object { Format-TitleRow $_ }) + $information
        $offset = [Math]::Max(0, [Math]::Floor(($mascot.Count - $panel.Count) / 2))
        for ($row = 0; $row -lt $mascot.Count; $row++) {
            $right = if ($row -ge $offset -and $row - $offset -lt $panel.Count) { $panel[$row - $offset] } else { '' }
            Write-Host ("  " + $mascot[$row] + "    " + $right)
        }
        $ruleLength = $mascotWidth + 4 + $wideTitle[0].Length
    } else {
        foreach ($line in $mascot) { Write-Host ("  " + $line) }
        if ($mascot.Count -gt 0) { Write-Host '' }
        $titleRows = if ($width -ge $wideTitle[0].Length + 2) { $wideTitle } else { @($Title -split ' ' | ForEach-Object { Get-TitleRows $_ }) }
        foreach ($line in $titleRows) { Write-Host ("  " + (Format-TitleRow $line)) }
        foreach ($line in $information) { Write-Host ("  " + $line) }
        $ruleLength = [Math]::Min($width - 4, $wideTitle[0].Length)
    }
    Write-Host ''
    Write-GradientRule ([Math]::Min($ruleLength, $width - 4))
    Write-Host ''
}

function Write-Step([string]$Message)    { Write-Host ("  " + (Format-Color ([string][char]0x25B6) $script:Accent) + " " + $Message) }
function Write-Success([string]$Message) { Write-Host ("  " + (Format-Color ([string][char]0x2714 + " " + $Message) $script:Success)) }
function Write-Failure([string]$Message) { Write-Host ("  " + (Format-Color ([string][char]0x2716 + " " + $Message) $script:Failure)) }
function Write-Note([string]$Message)    { Write-Host ("  " + (Format-Color ([string][char]0x2022 + " " + $Message) $script:Warning)) }

function Write-LaunchDetail([string]$Label, [string]$Value) {
    Write-Host ("  " + (Format-Color ($Label.PadRight(9)) $script:Muted) + $Value)
}

function Format-Elapsed([TimeSpan]$Elapsed) {
    if ($Elapsed.TotalMinutes -ge 1) { return "{0}m {1:00}s" -f [Math]::Floor($Elapsed.TotalMinutes), $Elapsed.Seconds }
    return "{0:0.0}s" -f $Elapsed.TotalSeconds
}

# ----- Target picker -------------------------------------------------------------------------
# Get-LaunchTarget returns objects with Model (display name), Serial (the value the command needs),
# Connection (short kind), State ('device' = ready), HardwareSerial (one per physical target), Aliases.
# The default lists adb devices. A theme file defines its own Get-LaunchTarget after dot-sourcing
# this file to pick simulators, ports, stages, or anything else.

function Get-LaunchTarget {
    foreach ($line in (& adb devices -l 2>$null)) {
        if (-not $line -or $line -like 'List of devices*' -or $line -like '`**') { continue }
        if ($line -notmatch '^(?<serial>\S+)\s+(?<state>no permissions|\S+)(?<details>.*)$') { continue }
        $serial = $Matches['serial']
        $state = $Matches['state']
        $details = $Matches['details']
        $model = if ($details -match 'model:(\S+)') { $Matches[1] -replace '_', ' ' } else { $serial }
        $connection = if ($serial -match '^\d{1,3}(\.\d{1,3}){3}(:\d+)?$' -or $serial -like '*_adb-tls-connect*') { 'Wi-Fi' }
                      elseif ($serial -like 'emulator-*') { 'Emulator' }
                      else { 'USB' }
        $hardwareSerial = if ($state -eq 'device') { (& adb -s $serial shell getprop ro.serialno 2>$null | Select-Object -First 1) }
        if (-not $hardwareSerial) { $hardwareSerial = $serial }
        [pscustomobject]@{ Serial = $serial; State = $state; Model = $model; Connection = $connection; HardwareSerial = $hardwareSerial; Aliases = @($serial) }
    }
}

# Lower rank wins: the preferred host, then IP, then USB or emulator, then mDNS. List order breaks ties.
function Get-ConnectionRank($Target, [string]$PreferredHost) {
    if ($PreferredHost -and (Test-TargetMatch $Target $PreferredHost)) { return 0 }
    if ($Target.Serial -like '*_adb-tls-connect*') { return 3 }
    if ($Target.Connection -eq 'Wi-Fi') { return 1 }
    return 2
}

# One phone can show as IP:port, an mDNS name and USB. Keep one entry per phone. It keeps every name as an alias.
function Get-UniqueLaunchTarget($Targets, [string]$PreferredHost) {
    foreach ($group in ($Targets | Group-Object HardwareSerial)) {
        $kept = $null
        foreach ($target in $group.Group) {
            if (-not $kept -or (Get-ConnectionRank $target $PreferredHost) -lt (Get-ConnectionRank $kept $PreferredHost)) { $kept = $target }
        }
        $kept.Aliases = @($group.Group | ForEach-Object { $_.Serial })
        $kept
    }
}

# A target matches by any of its serials, or by its IP address without the port.
function Test-TargetMatch($Target, [string]$Name) {
    foreach ($alias in $Target.Aliases) {
        if ($alias -eq $Name -or $alias -like "${Name}:*") { return $true }
    }
    return $false
}

function Show-TargetMenu($Targets, [int]$Selected, [int]$PreferredIndex, [string]$Footer, [switch]$Redraw) {
    if ($Redraw) { Write-Host -NoNewline "$Esc[$($Targets.Count + 1)F" }
    $modelWidth = ($Targets | ForEach-Object { $_.Model.Length } | Measure-Object -Maximum).Maximum
    $serialWidth = ($Targets | ForEach-Object { $_.Serial.Length } | Measure-Object -Maximum).Maximum
    for ($index = 0; $index -lt $Targets.Count; $index++) {
        $target = $Targets[$index]
        $text = "{0}  {1}  {2}  {3}" -f ($index + 1), $target.Model.PadRight($modelWidth), $target.Serial.PadRight($serialWidth), $target.Connection.PadRight(8)
        if ($index -eq $PreferredIndex) { $text += "  preferred" }
        $line = if ($index -eq $Selected) { "  " + (Format-Color ([string][char]0x25B6 + " " + $text) $script:Accent) } else { "    " + (Format-Color $text $script:Muted) }
        Write-Host "$Esc[2K$line"
    }
    Write-Host ("$Esc[2K    " + (Format-Color $Footer $script:Dim))
}

# Returns the chosen target, or $null when none is ready or the user cancels.
function Select-LaunchTarget {
    param([string]$PreferredHost, [string]$Serial, [int]$AutoSelectSeconds = 5)

    $noun = $script:TargetNoun
    $targets = @(Get-LaunchTarget)
    $ready = @(Get-UniqueLaunchTarget @($targets | Where-Object { $_.State -eq 'device' }) $PreferredHost)
    foreach ($target in ($targets | Where-Object { $_.State -ne 'device' })) {
        Write-Note "Skipped $($target.Serial): the $noun is $($target.State)."
    }
    if ($ready.Count -eq 0) {
        Write-Failure "No $noun is connected."
        return $null
    }

    if ($Serial) {
        $match = $ready | Where-Object { Test-TargetMatch $_ $Serial } | Select-Object -First 1
        if (-not $match) { Write-Failure "The $noun $Serial is not connected." }
        return $match
    }

    $preferredIndex = -1
    for ($index = 0; $index -lt $ready.Count; $index++) {
        if ($PreferredHost -and (Test-TargetMatch $ready[$index] $PreferredHost)) { $preferredIndex = $index; break }
    }
    $selected = [Math]::Max($preferredIndex, 0)
    if ($ready.Count -eq 1) { return $ready[0] }

    # Tasks, CI and tool shells redirect input. They get the default with no menu.
    $interactive = $true
    try { if ([Console]::IsInputRedirected) { $interactive = $false } else { $null = [Console]::KeyAvailable } } catch { $interactive = $false }
    if (-not $interactive) { return $ready[$selected] }

    $footer = "$([char]0x2191)$([char]0x2193) move   Enter launch   1-$($ready.Count) pick   Esc cancel"
    Write-Host ("  " + (Format-Color "Pick a $noun" $script:Accent))
    Write-Host -NoNewline "$Esc[?25l"
    # Keys typed while the list loaded must not pick a target.
    while ([Console]::KeyAvailable) { $null = [Console]::ReadKey($true) }
    try {
        $deadline = [DateTime]::UtcNow.AddSeconds($AutoSelectSeconds)
        $counting = $true
        $drawn = $false
        $lastSecond = -1
        while ($true) {
            if ($counting) {
                $left = [int][Math]::Ceiling(($deadline - [DateTime]::UtcNow).TotalSeconds)
                if ($left -le 0) { break }
                if ($left -ne $lastSecond) {
                    $lastSecond = $left
                    Show-TargetMenu $ready $selected $preferredIndex "$footer   auto in ${left}s" -Redraw:$drawn
                    $drawn = $true
                }
            }
            if (-not [Console]::KeyAvailable) { Start-Sleep -Milliseconds 50; continue }

            # Only the menu keys stop the countdown. Other keys do nothing.
            $key = [Console]::ReadKey($true)
            if ($key.Key -eq 'Enter') { break }
            if ($key.Key -eq 'Escape') { $selected = -1; break }
            if ($key.KeyChar -ge '1' -and $key.KeyChar -le '9' -and [int][string]$key.KeyChar -le $ready.Count) {
                $selected = [int][string]$key.KeyChar - 1
                break
            }
            if ($key.Key -eq 'UpArrow') { $selected = ($selected - 1 + $ready.Count) % $ready.Count }
            elseif ($key.Key -eq 'DownArrow') { $selected = ($selected + 1) % $ready.Count }
            else { continue }
            $counting = $false
            Show-TargetMenu $ready $selected $preferredIndex $footer -Redraw:$drawn
            $drawn = $true
        }
        $result = if ($selected -lt 0) { 'cancelled' } else { 'selected' }
        Show-TargetMenu $ready $selected $preferredIndex "$footer   $result" -Redraw:$drawn
    } finally {
        Write-Host -NoNewline "$Esc[?25h"
    }

    Write-Host ''
    if ($selected -lt 0) {
        Write-Note "Launch cancelled."
        return $null
    }
    return $ready[$selected]
}
