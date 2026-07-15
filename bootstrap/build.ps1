param(
    [string]$Zig = (Join-Path $PSScriptRoot '..\.toolchain\zig\zig.exe'),
    [string]$Output = (Join-Path $PSScriptRoot '..\publish\HermesAnywhereBootstrap.exe')
)

$ErrorActionPreference = 'Stop'
$zigPath = [IO.Path]::GetFullPath($Zig)
$outputPath = [IO.Path]::GetFullPath($Output)
if (-not (Test-Path -LiteralPath $zigPath)) { throw "Zig compiler not found: $zigPath" }
New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($outputPath)) -Force | Out-Null
$cacheRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\.toolchain\cache'))
$env:ZIG_GLOBAL_CACHE_DIR = Join-Path $cacheRoot 'global'
$env:ZIG_LOCAL_CACHE_DIR = Join-Path $cacheRoot 'local'
New-Item -ItemType Directory -Path $env:ZIG_GLOBAL_CACHE_DIR,$env:ZIG_LOCAL_CACHE_DIR -Force | Out-Null

& $zigPath cc (Join-Path $PSScriptRoot 'bootstrap.c') `
    -target x86_64-windows-gnu -Os -s -municode '-Wl,--subsystem,windows' `
    -lwinhttp -lbcrypt -lshell32 -o $outputPath
if ($LASTEXITCODE -ne 0) { throw "Native bootstrap compilation failed with exit code $LASTEXITCODE." }

$file = Get-Item -LiteralPath $outputPath
$hash = (Get-FileHash -LiteralPath $outputPath -Algorithm SHA256).Hash
Write-Host "Built $($file.FullName) ($($file.Length) bytes, SHA-256 $hash)"
