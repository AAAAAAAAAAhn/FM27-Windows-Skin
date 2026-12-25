# Draws the tactics board: lines, channels and shade only, on a clear ground. The colour under it comes from the theme (skin.css).
param([string]$Out = "$PSScriptRoot\img\pitch.png")
Add-Type -AssemblyName System.Drawing
$pw = 904; $ph = 1150; $b = New-Object Drawing.Bitmap $pw, $ph; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'
function C($a, $v) { [Drawing.Color]::FromArgb($a, $v, $v, $v) }
$x0 = 26; $y0 = 26; $w = $pw - 52; $h = $ph - 52; $cx = $pw / 2; $cy = $ph / 2
# Light from above, and the edges fall away.
$r = New-Object Drawing.RectangleF 0, 0, $pw, $ph
$q = New-Object Drawing.Drawing2D.LinearGradientBrush $r, (C 18 255), (C 0 255), 90; $g.FillRectangle($q, $r)
$q = New-Object Drawing.Drawing2D.LinearGradientBrush $r, (C 0 0), (C 96 0), 90; $g.FillRectangle($q, $r)
# The five channels an analyst divides a pitch into.
$box = $w * 0.56; $six = $w * 0.27; $e = @($x0, ($cx - $box / 2), ($cx - $six / 2), ($cx + $six / 2), ($cx + $box / 2), ($x0 + $w))
foreach ($i in 1, 3) { $g.FillRectangle((New-Object Drawing.SolidBrush (C 15 255)), [single]$e[$i], [single]$y0, [single]($e[$i + 1] - $e[$i]), [single]$h) }
$dash = New-Object Drawing.Pen (C 44 255), 2; $dash.DashPattern = 5, 6
foreach ($i in 1..4) { $g.DrawLine($dash, [single]$e[$i], [single]($y0 + $h * 0.165), [single]$e[$i], [single]($y0 + $h * 0.835)) }
foreach ($f in (1 / 3), (2 / 3)) { $g.DrawLine($dash, [single]$x0, [single]($y0 + $h * $f), [single]($x0 + $w), [single]($y0 + $h * $f)) }
# Markings.
$p = New-Object Drawing.Pen (C 138 255), 3; $g.DrawRectangle($p, $x0, $y0, $w, $h); $g.DrawLine($p, [single]$x0, [single]$cy, [single]($x0 + $w), [single]$cy)
$rc = $w * 0.135; $g.DrawEllipse($p, [single]($cx - $rc), [single]($cy - $rc), [single](2 * $rc), [single](2 * $rc)); $dot = New-Object Drawing.SolidBrush (C 200 255); $g.FillEllipse($dot, [single]($cx - 5), [single]($cy - 5), 10, 10)
$bh = $h * 0.157; $sh = $h * 0.053; $spot = $h * 0.105
foreach ($top in $true, $false) {
    $yb = if ($top) { $y0 } else { $y0 + $h - $bh }; $g.DrawRectangle($p, [single]($cx - $box / 2), [single]$yb, [single]$box, [single]$bh)
    $ys = if ($top) { $y0 } else { $y0 + $h - $sh }; $g.DrawRectangle($p, [single]($cx - $six / 2), [single]$ys, [single]$six, [single]$sh)
    $yp = if ($top) { $y0 + $spot } else { $y0 + $h - $spot }; $g.FillEllipse($dot, [single]($cx - 4), [single]($yp - 4), 8, 8)
    $a = [Math]::Acos(($bh - $spot) / $rc) * 180 / [Math]::PI; $st = if ($top) { 90 - $a } else { 270 - $a }; $g.DrawArc($p, [single]($cx - $rc), [single]($yp - $rc), [single](2 * $rc), [single](2 * $rc), [single]$st, [single](2 * $a))
}
$k = 16; $g.DrawArc($p, $x0 - $k, $y0 - $k, 2 * $k, 2 * $k, 0, 90); $g.DrawArc($p, $x0 + $w - $k, $y0 - $k, 2 * $k, 2 * $k, 90, 90); $g.DrawArc($p, $x0 + $w - $k, $y0 + $h - $k, 2 * $k, 2 * $k, 180, 90); $g.DrawArc($p, $x0 - $k, $y0 + $h - $k, 2 * $k, 2 * $k, 270, 90)
$b.Save($Out); $g.Dispose(); $b.Dispose()
