# saves.ps1 note : remembers the save files.   saves.ps1 check : tells whether any of them changed since.
param([Parameter(Mandatory)][ValidateSet('note', 'check')][string]$Do)
. "$PSScriptRoot\common.ps1"
$dir = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Sports Interactive\Football Manager 27\games'; if ($env:FM27_SAVES) { $dir = $env:FM27_SAVES }
if (-not (Test-Path $dir)) { throw "No save folder at $dir. Set `$env:FM27_SAVES." }
$now = Get-ChildItem $dir -Filter *.fm -File | ForEach-Object { "$($_.FullName)|$((Get-FileHash $_.FullName).Hash)" }
if ($Do -eq 'note') { $now | Set-Content "$Out\saves.txt" -Encoding UTF8; "$(@($now).Count) files noted"; exit 0 }
$d = Compare-Object @(Get-Content "$Out\saves.txt" -Encoding UTF8) @($now); if ($d) { 'CHANGED'; $d | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" }; exit 1 } else { 'unchanged' }
