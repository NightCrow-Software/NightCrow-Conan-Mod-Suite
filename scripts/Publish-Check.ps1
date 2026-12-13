$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$out = Join-Path $root 'build/ProfileCheck'
dotnet publish (Join-Path $root 'Migration/Desktop') -c Release -r win-x64 --self-contained true -o $out
if ($LASTEXITCODE) { throw 'WPF-Build fehlgeschlagen' }
$exe = Join-Path $out 'NightCrow.ProfileCheck.exe'
$examples = Join-Path $out 'Beispiele'
New-Item -ItemType Directory -Force $examples | Out-Null
Copy-Item (Join-Path $root 'Migration/OrderTests/acceptance.json') (Join-Path $examples 'go-v1.json')
Get-FileHash $exe
