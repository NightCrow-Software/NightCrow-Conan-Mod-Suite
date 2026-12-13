$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$out = Join-Path $root 'build/ProfileCheck'
dotnet publish (Join-Path $root 'Migration/Desktop') -c Release -r win-x64 --self-contained true -o $out
if ($LASTEXITCODE) { throw 'WPF-Build fehlgeschlagen' }
$exe = Join-Path $out 'NightCrow.ProfileCheck.exe'
Get-FileHash $exe
