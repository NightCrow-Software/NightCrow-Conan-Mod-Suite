$ErrorActionPreference = 'Stop'
if (-not (Get-Command go -ErrorAction SilentlyContinue)) { throw 'Go wurde nicht gefunden. Keine automatische Installation.' }
Push-Location (Join-Path $PSScriptRoot '..\Source')
try {
    & go test -count=1 -v core.go workshop.go core_test.go workshop_test.go regression_test.go
    if ($LASTEXITCODE -ne 0) { throw "Tests fehlgeschlagen ($LASTEXITCODE)." }
} finally { Pop-Location }
