[CmdletBinding()]
param(
    [string]$BundleRoot = $PSScriptRoot,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($BundleRoot).TrimEnd('\')
$agentRoot = Join-Path $root 'workspace\hermes-home\hermes-agent'
$venvRoot = Join-Path $agentRoot 'venv'
$venvPython = Join-Path $venvRoot 'Scripts\python.exe'
$runtimePython = Join-Path $root 'runtime\python\python.exe'
$pyvenvConfig = Join-Path $venvRoot 'pyvenv.cfg'
$locationStamp = Join-Path $venvRoot '.portable-root'
$portableBin = Join-Path $root 'portable-bin'
$entryRunner = Join-Path $root 'Portable-Console-Entry.py'
$logDir = Join-Path $root 'workspace\logs'
$logFile = Join-Path $logDir 'portable-repair.log'

New-Item -ItemType Directory -Path $logDir -Force | Out-Null

function Write-RepairLog([string]$Message) {
    $line = '{0} {1}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Message
    Add-Content -LiteralPath $logFile -Value $line -Encoding UTF8
    Write-Host $Message
}

function Fail-Repair([string]$Message, [int]$Code) {
    Write-RepairLog "ERROR: $Message"
    exit $Code
}

if (-not (Test-Path -LiteralPath $runtimePython -PathType Leaf)) { Fail-Repair "Bundled Python is missing: $runtimePython" 10 }
if (-not (Test-Path -LiteralPath $agentRoot -PathType Container)) { Fail-Repair "Hermes Agent directory is missing: $agentRoot" 11 }
if (-not (Test-Path -LiteralPath $entryRunner -PathType Leaf)) { Fail-Repair "Portable console entry runner is missing: $entryRunner" 16 }
if (-not (Test-Path -LiteralPath $venvRoot -PathType Container)) { Fail-Repair "Bundled venv is missing: $venvRoot" 12 }

$expectedHome = Join-Path $root 'runtime\python'
$needsRepair = $Force.IsPresent -or -not (Test-Path -LiteralPath $venvPython -PathType Leaf)
if (-not $needsRepair -and (Test-Path -LiteralPath $pyvenvConfig -PathType Leaf)) {
    $configText = Get-Content -LiteralPath $pyvenvConfig -Raw
    if ($configText -notmatch [regex]::Escape("home = $expectedHome") -or
        $configText -notmatch [regex]::Escape("executable = $runtimePython")) { $needsRepair = $true }
} else { $needsRepair = $true }

if (-not $needsRepair) {
    if (-not (Test-Path -LiteralPath $locationStamp -PathType Leaf) -or
        (Get-Content -LiteralPath $locationStamp -Raw).Trim() -ne $root -or
        -not (Test-Path -LiteralPath (Join-Path $portableBin 'hermes.cmd') -PathType Leaf)) {
        $needsRepair = $true
    }
}
if (-not $needsRepair) { exit 0 }

Write-RepairLog "Portable location changed or venv metadata is stale. Repairing for: $root"
$version = (& $runtimePython -c "import sys; print('.'.join(map(str, sys.version_info[:3])))").Trim()
if ($LASTEXITCODE -ne 0 -or -not $version) { Fail-Repair 'Bundled Python could not report its version.' 13 }

$newConfig = @(
    "home = $expectedHome"
    'include-system-site-packages = false'
    "version = $version"
    "executable = $runtimePython"
    "command = $runtimePython -m venv $venvRoot"
) -join [Environment]::NewLine
$tempConfig = "$pyvenvConfig.portable-new"
[IO.File]::WriteAllText($tempConfig, $newConfig + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
Move-Item -LiteralPath $tempConfig -Destination $pyvenvConfig -Force

& $venvPython -m pip install --disable-pip-version-check --no-deps --no-build-isolation --editable $agentRoot
if ($LASTEXITCODE -ne 0) { Fail-Repair 'Local editable reinstall failed. No network operation was attempted.' 14 }
& $venvPython -c "import hermes_cli, pathlib; expected=pathlib.Path(r'$agentRoot').resolve(); actual=pathlib.Path(hermes_cli.__file__).resolve(); raise SystemExit(0 if expected in actual.parents else 1)"
if ($LASTEXITCODE -ne 0) { Fail-Repair 'Hermes import validation failed after repair.' 15 }
& $venvPython $entryRunner --install-shims $portableBin
if ($LASTEXITCODE -ne 0) { Fail-Repair 'Portable console shim generation failed.' 17 }

[IO.File]::WriteAllText($locationStamp, $root + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
Write-RepairLog 'Portable venv repair completed successfully.'
exit 0
