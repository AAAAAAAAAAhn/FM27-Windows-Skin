# testmode.ps1 on / off : lets the plugin take commands from fm.ps1. Counts from the next start of the game. Turn it off when done.
param([Parameter(Mandatory)][ValidateSet('on', 'off')][string]$To)
. "$PSScriptRoot\common.ps1"
if (-not (Test-Path $Config)) { throw 'No settings file yet: start the game once with the plugin.' }
$t = [IO.File]::ReadAllText($Config); $v = if ($To -eq 'on') { 'true' } else { 'false' }
if ($t -notmatch '(?m)^CommandFile = ') { throw 'CommandFile is not in the settings file.' }
[IO.File]::WriteAllText($Config, ($t -replace '(?m)^CommandFile = \w+', "CommandFile = $v"), (New-Object Text.UTF8Encoding $false))
if ($To -eq 'off') { foreach ($n in 'out.txt', 'shot.png', 'cmd.txt', 'cmd.tmp') { if (Test-Path "$Talk\$n") { Remove-Item "$Talk\$n" -Confirm:$false } } }
"CommandFile = $v"
