Add-Type -AssemblyName System.Drawing
$stream = [System.IO.File]::Create((Join-Path $PSScriptRoot 'src\GridDesk.ico'))
$writer = [System.IO.BinaryWriter]::new($stream)
$writer.Write([int16]0)
$writer.Write([int16]1)
$sizes = @(16,24,32,48,64,128,256)
$writer.Write([int16]$sizes.Count)
$start = 6 + 16 * $sizes.Count
$frames = @()
function New-RoundPath($x,$y,$w,$h,$r) {
    $p = [Drawing.Drawing2D.GraphicsPath]::new()
    $d = 2 * $r
    $p.AddArc($x,$y,$d,$d,180,90)
    $p.AddArc(($x+$w-$d),$y,$d,$d,270,90)
    $p.AddArc(($x+$w-$d),($y+$h-$d),$d,$d,0,90)
    $p.AddArc($x,($y+$h-$d),$d,$d,90,90)
    $p.CloseFigure()
    return $p
}
foreach($s in $sizes){
    $b = [Drawing.Bitmap]::new($s,$s)
    $g = [Drawing.Graphics]::FromImage($b)
    $g.SmoothingMode = 'AntiAlias'
    $g.ScaleTransform(($s/256.0),($s/256.0))
    $brush = [Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Rectangle]::new(0,0,256,256),[Drawing.Color]::FromArgb(83,145,255),[Drawing.Color]::FromArgb(54,66,220),55)
    $g.FillPath($brush,(New-RoundPath 3 3 250 250 62))
    $g.FillPath([Drawing.Brushes]::White,(New-RoundPath 50 52 66 152 16))
    $g.FillPath([Drawing.Brushes]::White,(New-RoundPath 136 52 70 66 16))
    $g.FillPath([Drawing.Brushes]::LightSkyBlue,(New-RoundPath 136 138 70 66 16))
    $m = [IO.MemoryStream]::new()
    $b.Save($m,[Drawing.Imaging.ImageFormat]::Png)
    $frames += ,$m.ToArray()
    $writer.Write([byte]($s%256))
    $writer.Write([byte]($s%256))
    $writer.Write([int16]0)
    $writer.Write([int16]1)
    $writer.Write([int16]32)
    $writer.Write([int]$m.Length)
    $writer.Write([int]$start)
    $start += $m.Length
    $m.Dispose()
    $g.Dispose()
    $brush.Dispose()
    $b.Dispose()
}
foreach($data in $frames){$writer.Write([byte[]]$data)}
$writer.Dispose()
