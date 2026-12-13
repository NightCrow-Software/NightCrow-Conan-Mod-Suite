$ErrorActionPreference = 'Stop'
if (-not (Get-Command go -ErrorAction SilentlyContinue)) { throw 'Go wurde nicht gefunden. Keine automatische Installation.' }
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$out = Join-Path $root 'build'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$oldOS = $env:GOOS; $oldArch = $env:GOARCH; $oldCGO = $env:CGO_ENABLED
Push-Location (Join-Path $root 'Source')
try {
    $env:GOOS = 'windows'; $env:GOARCH = 'amd64'; $env:CGO_ENABLED = '0'
    $exe = Join-Path $out 'NightCrow-Conan-Mod-Manager.exe'
    & go build -trimpath -buildvcs=false '-ldflags=-s -w -H=windowsgui' -o $exe core.go workshop.go main_windows.go launcher_windows.go
    if ($LASTEXITCODE -ne 0) { throw "Build fehlgeschlagen ($LASTEXITCODE)." }
    Get-FileHash -Algorithm SHA256 $exe
} finally {
    $env:GOOS = $oldOS; $env:GOARCH = $oldArch; $env:CGO_ENABLED = $oldCGO
    Pop-Location
}
