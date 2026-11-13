# CodeSoupCafe console theme. Scripts dot-source this file. Run it directly to preview the banner.
# Keep this file ASCII. Mascot cells map to glyph code points in the palette.

$script:ConsoleTitle   = 'CODESOUP CAFE'
$script:ConsoleTagline = 'N U G E T   P U B L I S H E R'
$script:TargetNoun     = 'feed'
$script:BannerSubtitle = @('push', 'nuget.org')

# Gradient across the title and the rule, left to right: tomato soup, amber broth, bowl blue.
$script:GradientStops = @(@(255, 94, 58), @(255, 176, 59), @(10, 132, 255))

# Mascot: the logo roof (^ _) and prompt ({ }) stamped on an alphabet soup bowl. Letter cells are pasta.
$script:Plate  = @(22, 38, 70)
$script:Soup   = @(235, 84, 48)
$script:Roof   = @(125, 145, 225)
$script:Prompt = @(80, 250, 120)
$script:MascotPalette = @{
    '^' = @{ Glyph = 0x2580; Foreground = $script:Roof }
    '_' = @{ Glyph = 0x2584; Foreground = $script:Roof }
    '(' = @{ Glyph = 0x258C; Foreground = @(215, 222, 235) }
    ')' = @{ Glyph = 0x2590; Foreground = @(215, 222, 235) }
    '+' = @{ Glyph = 0x2588; Foreground = @(150, 205, 255) }
    '#' = @{ Glyph = 0x2588; Foreground = @(10, 132, 255) }
    '%' = @{ Glyph = 0x2588; Foreground = @(0, 70, 160) }
    '.' = @{ Glyph = 0x2588; Foreground = $script:Plate }
    '@' = @{ Glyph = 0x2588; Foreground = @(255, 214, 0) }
    '~' = @{ Glyph = 0x2588; Foreground = $script:Soup }
    '*' = @{ Glyph = 0x25CF; Foreground = @(70, 210, 100); Background = $script:Soup }
    '{' = @{ Glyph = 0x2580; Foreground = $script:Prompt; Background = $script:Plate }
    '}' = @{ Glyph = 0x2584; Foreground = $script:Prompt; Background = $script:Plate }
}
foreach ($letter in 'CODESUPAF'.ToCharArray()) {
    $script:MascotPalette[[string]$letter] = @{ Glyph = [int]$letter; Foreground = @(255, 232, 170); Background = $script:Soup }
}
$script:MascotRows = @(
    '             __',
    '           _^) ^_',
    '         _^   (  ^_',
    '       _^ )  )   ( ^_',
    '     _^    (  ( )    ^_',
    '   _^++++++++++++++++++^_',
    '   ++~~C~O~D~E~~~~*~~~~++%',
    '  +~*~~~~~S~O~U~P~~~~~~~~+%',
    '  ++~~~~~~~~C~A~F~E~~*~~++%%',
    '  ++++++++++++++++++++++++%%',
    '  ########################%%',
    '  ##....................##%%',
    '   ##...@@........@@...##%%',
    '   ##...@@........@@...##%%',
    '    ##.....{}.........##%%',
    '     ##....}{.}}}....##%%',
    '      ################%%',
    '         ##########%%',
    '     ..................'
)

. "$PSScriptRoot\launcher-console.ps1"

if ($MyInvocation.InvocationName -ne '.') { Show-LaunchBanner -Subtitle 'preview' }
