# Builds the three plugins and packs them into one setup program: installer\FM-Windows-Setup-<version>.exe. The version comes from FM27Theme\src\Core.cs.
# -As 9.9.9 -To <folder> makes a setup program with another number, to try the update with.
param([string]$As, [string]$To = $PSScriptRoot)
$ErrorActionPreference = 'Stop'; . "$(Split-Path $PSScriptRoot)\tools\common.ps1"; $here = $PSScriptRoot; $pp = Split-Path $here; $root = Split-Path $pp
$v = if ($As) { $As } else { [regex]::Match([IO.File]::ReadAllText("$root\FM27Theme\src\Core.cs"), 'Version = "(\d+\.\d+\.\d+)"').Groups[1].Value }; if ($v -notmatch '^\d+\.\d+\.\d+$') { throw 'no version' }
dotnet build "$root\FM27Skin" -c Release -o "$pp\bin" -v q -nologo; if ($LASTEXITCODE) { throw 'plugin build failed' }
Add-Type -AssemblyName System.Drawing
# The icon is the square of the logo in the usual sizes.
$logo = [Drawing.Bitmap]::FromFile("$root\FM27Theme\art\img\logo.png"); $side = [int]($logo.Width * 222 / 800); $list = @()
foreach ($n in 16, 24, 32, 48, 64, 128, 256) { $b = New-Object Drawing.Bitmap $n, $n; $g = [Drawing.Graphics]::FromImage($b); $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.DrawImage($logo, (New-Object Drawing.Rectangle 0, 0, $n, $n), (New-Object Drawing.Rectangle 0, 3, $side, $side), 'Pixel'); $m = New-Object IO.MemoryStream; $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); $list += , @($n, $m.ToArray()); $g.Dispose(); $b.Dispose() }
$logo.Dispose(); $o = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $o; $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$list.Count); $at = 6 + 16 * $list.Count
foreach ($e in $list) { $s = [byte]($e[0] % 256); $w.Write($s); $w.Write($s); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$e[1].Length); $w.Write([uint32]$at); $at += $e[1].Length }
foreach ($e in $list) { $w.Write([byte[]]$e[1]) }; [IO.File]::WriteAllBytes("$here\setup.ico", $o.ToArray())
$tmp = "$pp\obj\setup"; New-Item -ItemType Directory -Force $tmp | Out-Null; foreach ($f in 'Setup.cs', 'app.manifest') { [IO.File]::WriteAllText("$tmp\$f", [IO.File]::ReadAllText("$here\$f").Replace('@VERSION@', $v)) }
$res = 'FM27Theme.dll', 'FM27Browser.dll', 'FM27Skin.dll', 'Pretendard-Medium.ttf', 'Pretendard-Bold.ttf', 'LICENSE.txt' | % { "/resource:$pp\bin\$_,$_" }
# The resource skins, file by file: "skin/FM Windows Blue/img/x.png"
$py = @("$env:LOCALAPPDATA\Programs\Python\Python313\python.exe", 'python') | ? { Get-Command $_ -ErrorAction SilentlyContinue } | select -First 1
& $py "$root\FM27Resource\build.py" Blue Light Dark; if ($LASTEXITCODE) { throw 'resource skin build failed' }
$out = "$root\FM27Resource\out"; foreach ($n in 'FM Windows Blue', 'FM Windows Light', 'FM Windows Dark') { foreach ($f in Get-ChildItem "$out\$n" -Recurse -File) { $res += "/resource:$($f.FullName),skin/" + $f.FullName.Substring($out.Length + 1).Replace('\', '/') } }
foreach ($f in Get-ChildItem "$here\preview\*.jpg") { $res += "/resource:$($f.FullName),preview/$($f.Name)" }  # pictures of the three ways, 1280 x 720
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
# The changes to the game's screens exist twice, in FM27Native (to work on them) and here (for players, who have no Python). Both have to make the same files out of the ones kept from this game.
$keep = if ($Game) { Get-ChildItem "$Game\FMWindowsBackup" -Directory -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1 }
if ($keep) {
    foreach ($d in 'a', 'b') { New-Item -ItemType Directory -Force "$tmp\$d" | Out-Null }
    [IO.File]::WriteAllText("$tmp\Try.cs", 'static class Try { static void Main(string[] a) { Screens.Build(a[0], a[1]); } }')
    & $csc /nologo /optimize+ /codepage:65001 "/out:$tmp\try.exe" "$here\Bundle.cs" "$here\Screens.cs" "$tmp\Try.cs"; if ($LASTEXITCODE) { throw 'screens build failed' }
    & "$tmp\try.exe" $keep.FullName "$tmp\a"; if ($LASTEXITCODE) { throw 'screens failed' }; & $py "$root\FM27Native\patch.py" $keep.FullName "$tmp\b" | Out-Null; if ($LASTEXITCODE) { throw 'patch.py failed' }
    foreach ($f in Get-ChildItem "$tmp\b\*.bundle") { if ((Get-FileHash $f.FullName).Hash -ne (Get-FileHash "$tmp\a\$($f.Name)").Hash) { throw "Screens.cs and patch.py differ: $($f.Name)" } }; 'screens: same as patch.py'
} else { 'screens: NOT compared with patch.py (no FMWindowsBackup in the game folder)' }
[IO.File]::WriteAllLines("$tmp\files.rsp", @($res | % { '"' + $_ + '"' }), (New-Object Text.UTF8Encoding $true))  # too many for one command line
& $csc /nologo /target:winexe /optimize+ /codepage:65001 "/out:$To\FM-Windows-Setup-$v.exe" "/win32icon:$here\setup.ico" "/win32manifest:$tmp\app.manifest" /r:System.Windows.Forms.dll /r:System.Drawing.dll "@$tmp\files.rsp" "/resource:$root\FM27Theme\art\img\logo.png,logo.png" "$tmp\Setup.cs" "$here\Native.cs" "$here\Bundle.cs" "$here\Screens.cs" /r:System.Core.dll
if ($LASTEXITCODE) { throw 'installer build failed' }