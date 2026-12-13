$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$out = Join-Path $root 'build/Launcher-2.0.0'
if (Test-Path (Join-Path $out 'Profiles.json')) { throw 'Private Profile im Ausgabeverzeichnis' }
foreach ($folder in 'NightCrowData','Backups') {
    if (Test-Path (Join-Path $out $folder)) { throw 'Private Daten im Ausgabeverzeichnis' }
}
dotnet publish (Join-Path $root 'Migration/Launcher') -c Release -r win-x64 --self-contained true -o $out
if ($LASTEXITCODE) { throw 'Launcher-Build fehlgeschlagen' }
Copy-Item (Join-Path $root 'docs/START-2.0.md') (Join-Path $out 'START.txt')
foreach ($binary in 'NightCrow.ConanModSuite.exe','NightCrow.ConanModSuite.dll') {
    $version = (Get-Item -LiteralPath (Join-Path $out $binary)).VersionInfo.ProductVersion
    if (($version -split '[+]')[0] -ne '2.0.0') { throw 'Produktversion 2.0.0 erwartet' }
}
Get-FileHash (Join-Path $out 'NightCrow.ConanModSuite.exe')
