# Genera app.ico brandizzato (Wi-Fi azzurro su navy PHTech), multi-risoluzione.
Add-Type -AssemblyName System.Drawing

$iconPath = Join-Path $PSScriptRoot 'app.ico'
$sizes = 256,128,64,48,32,16
$pngs = @()

$navy  = [System.Drawing.Color]::FromArgb(11,42,74)
$azure = [System.Drawing.Color]::FromArgb(28,164,226)

foreach ($S in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($S,$S)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    # sfondo navy con angoli arrotondati
    $rad = [int]($S*0.20); $d = $rad*2
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0,0,$d,$d,180,90)
    $path.AddArc($S-$d,0,$d,$d,270,90)
    $path.AddArc($S-$d,$S-$d,$d,$d,0,90)
    $path.AddArc(0,$S-$d,$d,$d,90,90)
    $path.CloseFigure()
    $g.FillPath((New-Object System.Drawing.SolidBrush($navy)), $path)

    # archi Wi-Fi azzurri
    $cx = $S/2.0; $cy = $S*0.70
    $pen = New-Object System.Drawing.Pen($azure, [single]($S*0.075))
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap   = [System.Drawing.Drawing2D.LineCap]::Round
    foreach ($r in @( ($S*0.18), ($S*0.30), ($S*0.42) )) {
        $g.DrawArc($pen, [single]($cx-$r),[single]($cy-$r),[single]($r*2),[single]($r*2),225,90)
    }
    # punto
    $dotr = $S*0.05
    $g.FillEllipse((New-Object System.Drawing.SolidBrush($azure)), [single]($cx-$dotr),[single]($cy-$dotr),[single]($dotr*2),[single]($dotr*2))

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms,[System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += ,($ms.ToArray())
    $bmp.Dispose()
}

# assembla il contenitore .ico (frame PNG, supportati da Windows Vista+)
$out = New-Object System.IO.MemoryStream
$bw  = New-Object System.IO.BinaryWriter($out)
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16*$sizes.Count
for ($i=0; $i -lt $sizes.Count; $i++) {
    $S = $sizes[$i]; $len = $pngs[$i].Length
    $wb = if ($S -ge 256) { 0 } else { $S }
    $bw.Write([byte]$wb); $bw.Write([byte]$wb); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$len); $bw.Write([uint32]$offset)
    $offset += $len
}
foreach ($p in $pngs) { $bw.Write($p) }
$bw.Flush()
[System.IO.File]::WriteAllBytes($iconPath, $out.ToArray())
Write-Output ("Icona creata: {0} ({1} byte)" -f $iconPath, (Get-Item $iconPath).Length)
