# Build, close the game without saving (-NoSave), install the DLL, start the game, load the newest career (not with -NoLoad).
param([switch]$NoSave, [switch]$NoLoad, [switch]$NoBuild)
. "$PSScriptRoot\common.ps1"
if (-not $NoBuild) { dotnet build $Project -c Release -o "$Project\bin" -v q -nologo "-p:GamePath=$Game"; if ($LASTEXITCODE) { exit 1 } }
& "$Tools\quit.ps1" -NoSave:$NoSave; if ($LASTEXITCODE) { exit 1 }
$to = "$Game\BepInEx\plugins\FM27Browser"; if (-not (Test-Path $to)) { New-Item -ItemType Directory $to | Out-Null }; Start-Sleep 1
foreach ($n in 'FM27Browser.dll', 'Pretendard-Medium.ttf', 'Pretendard-Bold.ttf', 'LICENSE.txt') { Copy-Item "$Project\bin\$n" $to -Force }
Start-Process 'steam://rungameid/4530370'
$e = (Get-Date).AddSeconds(60); $o = $null; do { Start-Sleep 1; if (Get-Process fm -ErrorAction SilentlyContinue) { $o = & "$Tools\fm.ps1" 'hist' -Timeout 2 } } while ((Get-Date) -lt $e -and -not ($o -match 'MainMenu layer'))
if (-not ($o -match 'MainMenu layer')) { 'NO MENU (is testmode on?)'; exit 1 }
if (-not $NoLoad) { Start-Sleep 1; & "$Tools\fm.ps1" 'home 0' -Timeout 4 | Out-Null }; 'menu ok'
