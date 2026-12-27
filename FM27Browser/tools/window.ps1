# window.ps1 <name> [width]: a picture of the game window without the plugin's help (BepInEx off) -> out\<name>.jpg
param([Parameter(Mandatory)][string]$Name, [int]$Width = 1400)
. "$PSScriptRoot\common.ps1"
Add-Type -AssemblyName System.Drawing
if (-not ('FmShot' -as [type])) { Add-Type 'using System;using System.Runtime.InteropServices;public class FmShot{[DllImport("user32.dll")]public static extern bool PrintWindow(IntPtr h,IntPtr d,uint f);[DllImport("user32.dll")]public static extern bool GetClientRect(IntPtr h,out R r);[DllImport("user32.dll")]public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);public struct R{public int l,t,r,b;}}' }
[void][FmShot]::SetThreadDpiAwarenessContext([IntPtr]-4); $p = Get-Process fm -ErrorAction SilentlyContinue | Sort-Object WorkingSet64 -Descending | Select-Object -First 1; if (-not $p) { 'not running'; exit 1 }
$r = New-Object FmShot+R; [void][FmShot]::GetClientRect($p.MainWindowHandle, [ref]$r); if ($r.r -lt 1) { 'no window'; exit 1 }
$b = New-Object Drawing.Bitmap $r.r, $r.b; $g = [Drawing.Graphics]::FromImage($b); $d = $g.GetHdc(); [void][FmShot]::PrintWindow($p.MainWindowHandle, $d, 3); $g.ReleaseHdc($d)
$s = New-Object Drawing.Bitmap $b, $Width, ([int]($Width * $r.b / $r.r)); $s.Save("$Out\$Name.jpg", [Drawing.Imaging.ImageFormat]::Jpeg); "$Out\$Name.jpg ($($r.r)x$($r.b))"
