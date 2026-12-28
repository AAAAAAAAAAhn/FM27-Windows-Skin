# The resource skin: builds it, puts the three themes into the skins folder and, with the game running, reads it again. No restart needed for a change of looks.
# -Start starts the game first (closing it WITHOUT saving only with -NoSave), loads the newest career and turns the plugin's own look off.
# Light is readable only with the names set free by FM27Native\install.py install.
# -Shot <name> takes a picture. -Player opens a player of the first team, -Tactics the tactics, -Size 1920x1080 sets the window.
# -Both keeps the plugin on: the third set-up, the skin draws the screens and the plugin adds taskbar, windows and settings.
# Afterwards: fm.ps1 'deskset 1', quit.ps1 -NoSave, testmode.ps1 off.
param([switch]$Start, [switch]$NoSave, [ValidateSet('Dark', 'Blue', 'Light')][string]$Theme = 'Dark', [string]$Size, [string]$Player, [switch]$Tactics, [switch]$Both, [string]$Shot, [int]$Width = 1400)
. "$PSScriptRoot\common.ps1"
$fm = "$Tools\fm.ps1"; $py = if (Get-Command py -ErrorAction SilentlyContinue) { 'py' } else { 'python' }
& $py "$Project\..\FM27Resource\build.py" Blue Light Dark; if ($LASTEXITCODE) { 'build.py failed (python with numpy and pillow is needed)'; exit 1 }
$skins = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Sports Interactive\Football Manager 27\skins'
foreach ($t in 'Blue', 'Light', 'Dark') { New-Item -ItemType Directory -Force "$skins\FM Windows $t" | Out-Null; Copy-Item "$Project\..\FM27Resource\out\FM Windows $t\*" "$skins\FM Windows $t" -Recurse -Force }
if ($Start) {
    & "$Tools\cycle.ps1" -NoSave:$NoSave -NoBuild -NoLoad; if ($LASTEXITCODE) { exit 1 }
    # the career is opened from the plugin's start screen, so its look has to be on until then
    & $fm 'deskset 1' | Out-Null; Start-Sleep 3; & $fm 'home 0' -Timeout 4 | Out-Null
    $e = (Get-Date).AddSeconds(60); do { Start-Sleep 2; $o = & $fm 'panels' -Timeout 2 } while ((Get-Date) -lt $e -and -not ($o -match 'OverviewTitleBar'))
    if (-not ($o -match 'OverviewTitleBar')) { 'NO CAREER'; exit 1 }; Start-Sleep 3
}
if (-not (Get-Process fm -ErrorAction SilentlyContinue)) { 'installed; the game is not running'; exit 0 }
& $fm $(if ($Both) { 'deskset 1' } else { 'deskset 0' }) | Out-Null; & $fm "gameskin FM Windows $Theme" | Out-Null; & $fm 'gameskin r' | Out-Null; Start-Sleep 3
if ($Size) { & $fm "setres $($Size -replace 'x', ' ') 3" | Out-Null; Start-Sleep 6 }
if ($Player) { & $fm 'sub 1군' | Out-Null; Start-Sleep 3; & $fm "link $Player" | Out-Null; Start-Sleep 4 }
if ($Tactics) { & $fm 'press 전술' | Out-Null; Start-Sleep 5 }
if ($Shot) { & "$Tools\shot.ps1" $Shot $Width }
'ok'
