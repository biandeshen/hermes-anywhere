$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$launcher = Join-Path $root 'bundle-tools\hermes.bat'
$extractor = Join-Path $root 'bundle-tools\Extract-Hermes-WebDist.ps1'
$repair = Join-Path $root 'bundle-tools\Repair-Portable-Venv.ps1'
$entryRunner = Join-Path $root 'bundle-tools\Portable-Console-Entry.py'
$specPath = Join-Path $root 'publisher-spec.compat.example.json'

foreach ($path in @($launcher, $extractor, $repair, $entryRunner, $specPath)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing required asset: $path" }
}

$batch = Get-Content -LiteralPath $launcher -Raw
$required = @(
    'set "ROOT=%~dp0"',
    'hermes-anywhere.paths.cmd',
    'Repair-Portable-Venv.ps1',
    'Extract-Hermes-WebDist.ps1',
    'set "ELECTRON_ENABLE_LOGGING="',
    'set "HERMES_DESKTOP_WEB_DIST=',
    'Start-Process -FilePath $env:HERMES_EXE'
)
foreach ($text in $required) {
    if (-not $batch.Contains($text)) { throw "Portable launcher invariant missing: $text" }
}
if ($batch.Contains('set "ELECTRON_ENABLE_LOGGING=1"')) {
    throw 'Portable launcher must not force Electron console logging.'
}

$extractorText = Get-Content -LiteralPath $extractor -Raw
foreach ($text in @('Get-FileHash', 'app.asar', 'web-dist', '.source-sha256', 'index.html')) {
    if (-not $extractorText.Contains($text)) { throw "Web UI extractor invariant missing: $text" }
}

$spec = Get-Content -LiteralPath $specPath -Raw | ConvertFrom-Json
$component = @(@($spec.components) | Where-Object id -eq 'portable-compat')
if ($component.Count -ne 1 -or $component.required -ne $true -or $component.targetPath -ne '.') {
    throw 'Signed component example does not install portable-compat at the bundle root.'
}

Write-Host 'Portable compatibility assets: PASS'
