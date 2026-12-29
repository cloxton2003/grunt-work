# Run with Windows PowerShell from the repo root. Only needed to regenerate the atlases.
# Place the original TTFs from google/fonts (ofl/alegreyasc, ofl/alegreyasans) in artifacts.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, WindowsBase

function Export-Lettering([string]$font, [string]$name, [int]$lastChar) {
    $path = (Resolve-Path "artifacts/$font.ttf").Path
    $face = [Windows.Media.GlyphTypeface]::new([uri]$path)
    $visual = [Windows.Media.DrawingVisual]::new()
    $drawing = $visual.RenderOpen()
    $size = 112
    $cell = 144
    $rows = [Math]::Ceiling(($lastChar - 31) / 8)
    $advances = foreach ($i in 0..($lastChar - 32)) {
        $index = $face.CharacterToGlyphMap[[int]($i + 32)]
        $outline = $face.GetGlyphOutline($index, $size, $size)
        $left = ($i % 8) * $cell + 10
        $baseline = [Math]::Floor($i / 8) * $cell + 98
        $drawing.PushTransform([Windows.Media.TranslateTransform]::new($left, $baseline))
        $drawing.DrawGeometry([Windows.Media.Brushes]::White, $null, $outline)
        $drawing.Pop()
        [Math]::Round($face.AdvanceWidths[$index] * $size, 2)
    }
    $drawing.Close()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new(8 * $cell, $rows * $cell, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $base = Join-Path $PSScriptRoot "../src/GruntWork.Game/Art/$name"
    $stream = [IO.File]::Create("$base.png")
    try { $encoder.Save($stream) } finally { $stream.Dispose() }
    $metrics = @{ Height = [Math]::Round($face.CapsHeight * $size, 2); Advances = $advances }
    $metrics | ConvertTo-Json -Compress | Set-Content -Encoding Ascii -Path "$base.json"
}

Export-Lettering 'AlegreyaSC-Black' 'display' 95
Export-Lettering 'AlegreyaSans-ExtraBold' 'caption' 126
