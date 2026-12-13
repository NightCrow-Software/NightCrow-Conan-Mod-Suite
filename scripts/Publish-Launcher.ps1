$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$out = Join-Path $root 'build/Launcher-F06'
dotnet publish (Join-Path $root 'Migration/Launcher') -c Release -r win-x64 --self-contained true -o $out
if ($LASTEXITCODE) { throw 'Launcher-Build fehlgeschlagen' }
Copy-Item (Join-Path $root 'docs/F06-BERICHT.md') (Join-Path $out 'START.txt')
Get-FileHash (Join-Path $out 'NightCrow.ConanModSuite.exe')
