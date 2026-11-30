param([string]$Only='')
Add-Type -AssemblyName System.Drawing
$project = Split-Path $PSScriptRoot -Parent
$output = Join-Path $project 'Assets/Lemko/Sprites/Placeholders/Activities'
$fonts = New-Object System.Drawing.Text.PrivateFontCollection
$fonts.AddFontFile((Join-Path $project 'Assets/Lemko/Resources/Fonts/Game.ttf'))
$format = New-Object System.Drawing.StringFormat
$format.Alignment = [System.Drawing.StringAlignment]::Center
$format.LineAlignment = [System.Drawing.StringAlignment]::Center
function RoundedPath([float]$x,[float]$y,[float]$w,[float]$h,[float]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2*$r
    $path.AddArc($x,$y,$d,$d,180,90)
    $path.AddArc(($x+$w-$d),$y,$d,$d,270,90)
    $path.AddArc(($x+$w-$d),($y+$h-$d),$d,$d,0,90)
    $path.AddArc($x,($y+$h-$d),$d,$d,90,90)
    $path.CloseFigure()
    return $path
}
$items = Get-ChildItem -LiteralPath $output -Filter 'sprite_number_*.png'
$cards = @($items | ForEach-Object { @{ Path=$_.FullName; Text=($_.BaseName -replace '^sprite_number_','') } })
$cards += @{ Path=(Join-Path $output 'sprite_numbers_icon.png'); Text='123' }
$cards += @{ Path=(Join-Path $output 'sprite_alphabet_icon.png'); Text='АБВ' }
if($Only) { $cards = @($cards | Where-Object { [System.IO.Path]::GetFileNameWithoutExtension($_.Path) -eq $Only }) }
foreach($card in $cards) {
    $bitmap = New-Object System.Drawing.Bitmap(768,768)
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.ScaleTransform(4,4)
    $path = RoundedPath 15 20 162 152 19
    $fill = New-Object System.Drawing.Drawing2D.LinearGradientBrush([System.Drawing.Point]::new(0,20),[System.Drawing.Point]::new(0,172),[System.Drawing.ColorTranslator]::FromHtml('#FBF5D8'),[System.Drawing.ColorTranslator]::FromHtml('#E6C58F'))
    $g.FillPath($fill,$path)
    $pen = New-Object System.Drawing.Pen([System.Drawing.ColorTranslator]::FromHtml('#3A160D'),3)
    $g.DrawPath($pen,$path)
    $inner = RoundedPath 21 26 150 140 14
    $edge = New-Object System.Drawing.Pen([System.Drawing.ColorTranslator]::FromHtml('#D2AC86'),1)
    $g.DrawPath($edge,$inner)
    $size = 96.0
    do {
        $font = New-Object System.Drawing.Font($fonts.Families[0],$size,[System.Drawing.FontStyle]::Bold,[System.Drawing.GraphicsUnit]::Pixel)
        $width = $g.MeasureString($card.Text,$font).Width
        if($width -gt 138) { $font.Dispose(); $size -= 2 }
    } while($width -gt 138)
    $ink = New-Object System.Drawing.SolidBrush([System.Drawing.ColorTranslator]::FromHtml('#3A160D'))
    $g.DrawString($card.Text,$font,$ink,[System.Drawing.RectangleF]::new(23,24,146,140),$format)
    $g.Dispose()
    $final = New-Object System.Drawing.Bitmap(192,192)
    $down = [System.Drawing.Graphics]::FromImage($final)
    $down.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $down.DrawImage($bitmap,0,0,192,192)
    $down.Dispose(); $final.Save($card.Path,[System.Drawing.Imaging.ImageFormat]::Png)
    $final.Dispose(); $bitmap.Dispose(); $path.Dispose(); $inner.Dispose(); $fill.Dispose(); $pen.Dispose(); $edge.Dispose(); $font.Dispose(); $ink.Dispose()
}
$fonts.Dispose(); $format.Dispose()
Write-Output "Generated $($cards.Count) smooth number cards."
