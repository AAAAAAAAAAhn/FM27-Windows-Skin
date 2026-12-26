# Emblem for a club without a logo of its own: a plain shield with a ball. Draws only art\img\emblem.png.
Add-Type -AssemblyName System.Drawing
$b = New-Object Drawing.Bitmap 256, 256; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'
function Shield([single]$m) {
  $p = New-Object Drawing.Drawing2D.GraphicsPath; $l = 36 + $m; $r = 220 - $m; $t = 18 + $m; $e = 242 - $m * 1.25
  $p.AddLine($l, $t, $r, $t); $p.AddLine($r, $t, $r, 128); $p.AddBezier($r, 128, $r, 186, 168, 220, 128, $e); $p.AddBezier(128, $e, 88, 220, $l, 186, $l, 128); $p.CloseFigure(); , $p
}
function Brush($a, $c) { New-Object Drawing.Drawing2D.LinearGradientBrush ([Drawing.Rectangle]::new(0, 0, 256, 256)), ([Drawing.ColorTranslator]::FromHtml($a)), ([Drawing.ColorTranslator]::FromHtml($c)), 60 }
$g.FillPath((Brush '#F2F6FC' '#A9B8CE'), (Shield 0)); $in = Shield 11; $g.FillPath((Brush '#35588C' '#182C4C'), $in)
$g.SetClip($in); $g.FillRectangle((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(60, 255, 255, 255))), 128, 0, 128, 256); $g.ResetClip()
$c = 128; $d = 112; $g.FillEllipse([Drawing.Brushes]::White, $c - 50, $d - 50, 100, 100); $dark = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#1B2F50')); $pen = New-Object Drawing.Pen $dark, 6
$pts = 0..4 | % { $a = [Math]::PI * (-0.5 + 0.4 * $_); [Drawing.PointF]::new($c + 20 * [Math]::Cos($a), $d + 20 * [Math]::Sin($a)) }; $g.FillPolygon($dark, [Drawing.PointF[]]$pts)
0..4 | % { $a = [Math]::PI * (-0.5 + 0.4 * $_); $g.DrawLine($pen, $pts[$_], [Drawing.PointF]::new($c + 47 * [Math]::Cos($a), $d + 47 * [Math]::Sin($a))) }
$g.DrawEllipse($pen, $c - 50, $d - 50, 100, 100); $g.Dispose(); $b.Save("$PSScriptRoot\img\emblem.png"); $b.Dispose()
