# Closes the game WITHOUT saving. Progress since the last save is lost, so it asks for -NoSave: only after the player has agreed.
param([switch]$NoSave)
. "$PSScriptRoot\common.ps1"
# A second start leaves a small "Another instance is already running" box, a process of its own: the game is the largest one.
$f = Get-Process fm -ErrorAction SilentlyContinue | Sort-Object WorkingSet64 -Descending | Select-Object -First 1; if (-not $f) { 'not running'; exit 0 }
if (-not $NoSave) { 'The game is running. Ask the player to save first, then use -NoSave.'; exit 1 }
if (-not ('FmWin' -as [type])) { Add-Type 'using System;using System.Runtime.InteropServices;public class FmWin{[DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern IntPtr FindWindow(string c,string t);[DllImport("user32.dll")]public static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);}' }
[void][FmWin]::PostMessage([FmWin]::FindWindow('UnityWndClass', 'Football Manager 27'), 0x10, [IntPtr]::Zero, [IntPtr]::Zero); Start-Sleep 1
for ($q = 0; $q -lt 6 -and -not $f.HasExited; $q++) {
    $d = (& "$Tools\fm.ps1" 'dump GenericModalDialog' -Timeout 4) -join ' '
    if ($d -match '저장하시겠|저장하지 않') { & "$Tools\fm.ps1" 'click 아니요' -Timeout 2 | Out-Null } elseif ($d -match 'SIButton') { & "$Tools\fm.ps1" 'click 예' -Timeout 2 | Out-Null }
    [void]$f.WaitForExit(2500)
}
if (-not $f.WaitForExit(3000)) { 'STILL RUNNING'; exit 1 }; 'closed without saving'
