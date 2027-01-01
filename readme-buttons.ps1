# Draws the README buttons into Assets\. Run by release.ps1, so that the version button follows the project version.
param([Parameter(Mandatory)][string]$Version)
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName PresentationCore, WindowsBase
$invariant = [Globalization.CultureInfo]::InvariantCulture
$assets = Join-Path $PSScriptRoot 'Assets'
$font = New-Object Windows.Media.GlyphTypeface ([Uri](Join-Path $assets 'Fonts\Michroma-Regular.ttf'))

$height = 28
$padding = 12
$fontSize = 11
$letterSpacing = 0.6
$downloadIcon = '  <path d="M15 7v9M10.8 12.2L15 16.4l4.2-4.2M9 20.5h12" fill="none" stroke="#FFF" stroke-width="2"/>'

function Format-Number($value) { [Math]::Round($value, 2).ToString($invariant) }

# Letters as outlines: GitHub does not load fonts for an SVG.
function New-Label($text, $left, $color) {
    $x = $left + $padding
    $baseline = Format-Number ($height / 2 + $font.CapsHeight * $fontSize / 2)
    $lines = @("  <g fill=`"$color`">")
    foreach ($letter in $text.ToCharArray()) {
        $glyph = $font.CharacterToGlyphMap[[int]$letter]
        $outline = $font.GetGlyphOutline($glyph, $fontSize, $fontSize)
        if (-not $outline.IsEmpty()) {
            $data = [Windows.Media.PathGeometry]::CreateFromGeometry($outline).ToString($invariant) -replace '^F1\s*', ''
            $data = [regex]::Replace($data, '-?\d+\.\d+(E-?\d+)?', { param($m) Format-Number ([double]::Parse($m.Value, $invariant)) })
            $lines += "    <path transform=`"translate($(Format-Number $x) $baseline)`" d=`"$data`"/>"
        }
        $x += $font.AdvanceWidths[$glyph] * $fontSize + $letterSpacing
    }
    $lines += '  </g>'
    @{ Svg = $lines -join "`n"; Right = [Math]::Ceiling($x - $letterSpacing + $padding) }
}

# Without a caption, the left part holds the download icon.
function Save-Button($file, $caption, $text, $fill, $color) {
    $left = if ($caption) { New-Label $caption 0 '#FFF' } else { @{ Svg = $downloadIcon; Right = 30 } }
    $label = New-Label $text $left.Right $color
    $svg = @(
        "<svg xmlns=`"http://www.w3.org/2000/svg`" width=`"$($label.Right)`" height=`"$height`" viewBox=`"0 0 $($label.Right) $height`">"
        "  <rect width=`"$($left.Right)`" height=`"$height`" fill=`"#555`"/>"
        "  <rect x=`"$($left.Right)`" width=`"$($label.Right - $left.Right)`" height=`"$height`" fill=`"$fill`"/>"
        $left.Svg
        $label.Svg
        '</svg>'
    ) -join "`n"
    [IO.File]::WriteAllText((Join-Path $assets $file), "$svg`n")
}

Save-Button 'ed-mcn-download-installer.svg' '' 'INSTALLER' '#F07B05' '#14181D'
Save-Button 'ed-mcn-download-portable.svg' '' 'PORTABLE ZIP' '#5A6672' '#FFF'
Save-Button 'ed-mcn-version.svg' 'VERSION' $Version '#5A6672' '#FFF'
