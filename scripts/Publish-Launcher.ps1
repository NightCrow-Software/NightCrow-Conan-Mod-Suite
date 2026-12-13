$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$out = Join-Path $root 'build/Launcher-F07'
if (Test-Path (Join-Path $out 'Profiles.json')) { throw 'Private Profile im Ausgabeverzeichnis' }
foreach ($folder in 'NightCrowData','Backups') {
    if (Test-Path (Join-Path $out $folder)) { throw 'Private Daten im Ausgabeverzeichnis' }
}
dotnet publish (Join-Path $root 'Migration/Launcher') -c Release -r win-x64 --self-contained true -o $out
if ($LASTEXITCODE) { throw 'Launcher-Build fehlgeschlagen' }
Copy-Item (Join-Path $root 'docs/F07-BERICHT.md') (Join-Path $out 'START.txt')
Get-FileHash (Join-Path $out 'NightCrow.ConanModSuite.exe')
