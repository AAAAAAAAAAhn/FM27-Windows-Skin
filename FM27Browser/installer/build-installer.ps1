# Builds the plugin and packs it into one setup program: installer\FM-Windows-Setup-2.5.0.exe
$ErrorActionPreference = 'Stop'; $here = $PSScriptRoot; $pp = Split-Path $here
dotnet build $pp -c Release -o "$pp\bin" -v q -nologo; if ($LASTEXITCODE) { throw 'plugin build failed' }
Add-Type -AssemblyName System.Drawing
# The icon is the square of the logo in the usual sizes.
$logo = [Drawing.Bitmap]::FromFile("$pp\art\img\logo.png"); $side = [int]($logo.Width * 222 / 800); $list = @()
foreach ($n in 16, 24, 32, 48, 64, 128, 256) { $b = New-Object Drawing.Bitmap $n, $n; $g = [Drawing.Graphics]::FromImage($b); $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.DrawImage($logo, (New-Object Drawing.Rectangle 0, 0, $n, $n), (New-Object Drawing.Rectangle 0, 3, $side, $side), 'Pixel'); $m = New-Object IO.MemoryStream; $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); $list += , @($n, $m.ToArray()); $g.Dispose(); $b.Dispose() }
$logo.Dispose(); $o = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $o; $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$list.Count); $at = 6 + 16 * $list.Count
foreach ($e in $list) { $s = [byte]($e[0] % 256); $w.Write($s); $w.Write($s); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$e[1].Length); $w.Write([uint32]$at); $at += $e[1].Length }
foreach ($e in $list) { $w.Write([byte[]]$e[1]) }; [IO.File]::WriteAllBytes("$here\setup.ico", $o.ToArray())
$res = 'FM27Browser.dll', 'Pretendard-Medium.ttf', 'Pretendard-Bold.ttf', 'LICENSE.txt' | % { "/resource:$pp\bin\$_,$_" }
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 "/out:$here\FM-Windows-Setup-2.5.0.exe" "/win32icon:$here\setup.ico" "/win32manifest:$here\app.manifest" /r:System.Windows.Forms.dll /r:System.Drawing.dll $res "/resource:$pp\art\img\logo.png,logo.png" "$here\Setup.cs"
if ($LASTEXITCODE) { throw 'installer build failed' }