$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$prior = $env:NC_PARITY_DIR
$temp = [IO.Directory]::CreateTempSubdirectory('nc-parity-')
Push-Location (Join-Path $root 'Source')
try {
    $env:NC_PARITY_DIR = $temp.FullName
    Copy-Item ../Migration/Tests/cases.json -Destination $temp.FullName
    go test -count=1 -run '^TestParity$' core.go workshop.go core_test.go parity_test.go
    if ($LASTEXITCODE) { throw 'Go-Vergleich fehlgeschlagen' }
    dotnet run --project ../Migration/Tests -c Release -- $temp.FullName
    if ($LASTEXITCODE) { throw 'Vergleich fehlgeschlagen' }
    go test -count=1 -v -run '^TestReadBack$' core.go workshop.go core_test.go parity_test.go
    if ($LASTEXITCODE) { throw 'Go-Rücklesetest fehlgeschlagen' }
} finally {
    Pop-Location
    $env:NC_PARITY_DIR = $prior
    foreach ($name in 'cases.json','go.json','roundtrip.json') {
        $path = Join-Path $temp.FullName $name
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
    }
    $temp.Delete()
}
