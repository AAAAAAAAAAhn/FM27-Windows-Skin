# Shared by all tools. The game folder: $env:FM27_DIR, else the Steam libraries of this PC. $env:FM27_BEPINEX: another BepInEx folder, with our plugins alone (target_assembly in doorstop_config.ini).
$Tools = $PSScriptRoot; $Project = Split-Path $Tools; $Out = "$Tools\out"; if (-not (Test-Path $Out)) { New-Item -ItemType Directory $Out | Out-Null }
$Game = $env:FM27_DIR
if (-not $Game) {
    $steam = @((Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath, "${env:ProgramFiles(x86)}\Steam") | Where-Object { $_ }
    $libs = @($steam); foreach ($d in $steam) { $v = "$d\steamapps\libraryfolders.vdf"; if (Test-Path $v) { $libs += [regex]::Matches([IO.File]::ReadAllText($v), '"path"\s+"([^"]+)"') | ForEach-Object { $_.Groups[1].Value.Replace('\\', '\') } } }
    $Game = $libs | ForEach-Object { Join-Path $_ 'steamapps\common\Football Manager 27' } | Where-Object { Test-Path "$_\fm.exe" } | Select-Object -First 1
}
if (-not $Game) { throw 'Football Manager 27 not found. Set $env:FM27_DIR to its folder.' }
$Game = [IO.Path]::GetFullPath($Game); $Bep = if ($env:FM27_BEPINEX) { $env:FM27_BEPINEX } else { "$Game\BepInEx" }; $Talk = "$Bep\FM27Browser"; $Config = "$Bep\config\local.fm27.browser.cfg"
