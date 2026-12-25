# Picture of the game, saved as tools\out\<Name>.jpg.   shot.ps1 a 1600      A part of it (0..1):   shot.ps1 a 900 -Part 0,0.8,1,0.2
param([Parameter(Mandatory)][string]$Name, [int]$W = 1500, [double[]]$Part = @(0, 0, 1, 1))
. "$PSScriptRoot\common.ps1"
$f = "$Talk\shot.png"; if (Test-Path $f) { Remove-Item $f -Confirm:$false }
& "$Tools\fm.ps1" 'shot' | Out-Null; $e = (Get-Date).AddSeconds(5); while ((Get-Date) -lt $e -and -not (Test-Path $f)) { Start-Sleep -Milliseconds 80 }
if (-not (Test-Path $f)) { 'NO PICTURE'; exit 1 }; Start-Sleep -Milliseconds 400
Add-Type -AssemblyName System.Drawing; $i = [Drawing.Image]::FromFile($f)
$r = New-Object Drawing.Rectangle ([int]($Part[0] * $i.Width)), ([int]($Part[1] * $i.Height)), ([int]($Part[2] * $i.Width)), ([int]($Part[3] * $i.Height)); $h = [int]($r.Height * $W / $r.Width)
$b = New-Object Drawing.Bitmap $W, $h; $g = [Drawing.Graphics]::FromImage($b); $g.InterpolationMode = 'HighQualityBicubic'; $g.DrawImage($i, (New-Object Drawing.Rectangle 0, 0, $W, $h), $r, 'Pixel')
$g.Dispose(); $i.Dispose(); $b.Save("$Out\$Name.jpg", [Drawing.Imaging.ImageFormat]::Jpeg); $b.Dispose(); "$Out\$Name.jpg"
