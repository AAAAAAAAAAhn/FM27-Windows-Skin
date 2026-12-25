# Sends commands to the running plugin (needs testmode.ps1 on) and prints its answer.   fm.ps1 'panels'
param([Parameter(Mandatory)][string[]]$Cmd, [int]$Timeout = 6)
. "$PSScriptRoot\common.ps1"
if (-not (Test-Path $Talk)) { New-Item -ItemType Directory $Talk | Out-Null }
if (Test-Path "$Talk\out.txt") { Remove-Item "$Talk\out.txt" -Confirm:$false }
[IO.File]::WriteAllLines("$Talk\cmd.tmp", $Cmd); Move-Item "$Talk\cmd.tmp" "$Talk\cmd.txt" -Force
$e = (Get-Date).AddSeconds($Timeout); while ((Get-Date) -lt $e -and -not (Test-Path "$Talk\out.txt")) { Start-Sleep -Milliseconds 100 }
Start-Sleep -Milliseconds 150
if (Test-Path "$Talk\out.txt") { Get-Content "$Talk\out.txt" -Encoding UTF8 } else { 'NO REPLY' }
