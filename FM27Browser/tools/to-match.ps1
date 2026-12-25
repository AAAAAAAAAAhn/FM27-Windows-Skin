# From a career saved on a match day to the team news screen, in steps the player would click. Then: fm.ps1 'click 팀에게 말하기', fm.ps1 'click 벤치로 이동'.
. "$PSScriptRoot\common.ps1"
function Press($c, $w) { $r = & "$Tools\fm.ps1" $c; "$c : $($r | Select-Object -Last 1)"; Start-Sleep $w }
function Wait-Panel($p, $t) { $e = (Get-Date).AddSeconds($t); do { Start-Sleep 1; $o = & "$Tools\fm.ps1" 'panels' -Timeout 2 } while ((Get-Date) -lt $e -and -not ($o -match $p)); if (-not ($o -match $p)) { "no $p"; exit 1 } }
Wait-Panel 'OverviewTitleBar' 25; Start-Sleep 2; Press 'click 오늘의 경기 일정' 5; Press 'click 팀 선택 확인' 4; Press 'click 경기로 이동' 2; Press 'click 예' 1; Wait-Panel 'TeamNewsPanel' 35; 'team news'
