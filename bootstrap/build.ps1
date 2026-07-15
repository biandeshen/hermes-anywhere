param(
    [string]$Zig = (Join-Path $PSScriptRoot '..\.toolchain\zig\zig.exe'),
    [string]$Output = (Join-Path $PSScriptRoot '..\publish\HermesAnywhereBootstrap.exe'),
    [string]$ManagerUrl = 'https://github.com/biandeshen/hermes-anywhere/releases/download/v0.3.0/HermesAnywhere.exe',
    [string]$ManagerSha256 = 'afe8f0ce5615bb45deae450973a7a994aa5859bdacce0f203f330b9a4183cc57'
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

if ($ManagerUrl -notmatch '^https://') { throw 'ManagerUrl must use HTTPS.' }
if ($ManagerSha256 -notmatch '^[0-9a-fA-F]{64}$') { throw 'ManagerSha256 must contain exactly 64 hexadecimal characters.' }
$bytes = for ($index = 0; $index -lt 64; $index += 2) {
    '0x' + $ManagerSha256.Substring($index, 2).ToLowerInvariant()
}
$escapedUrl = $ManagerUrl.Replace('\\', '\\\\').Replace('"', '\"')
$configPath = Join-Path $cacheRoot 'bootstrap-config.h'
$config = "#define MANAGER_URL L`"$escapedUrl`"`nstatic const BYTE EXPECTED_SHA256[32] = { $($bytes -join ',') };`n"
[IO.File]::WriteAllText($configPath, $config, [Text.UTF8Encoding]::new($false))

& $zigPath cc (Join-Path $PSScriptRoot 'bootstrap.c') `
    -I $cacheRoot -target x86_64-windows-gnu -Os -s -municode '-Wl,--subsystem,windows' `
    -lwinhttp -lbcrypt -lshell32 -o $outputPath
if ($LASTEXITCODE -ne 0) { throw "Native bootstrap compilation failed with exit code $LASTEXITCODE." }

$file = Get-Item -LiteralPath $outputPath
$hash = (Get-FileHash -LiteralPath $outputPath -Algorithm SHA256).Hash
Write-Host "Built $($file.FullName) ($($file.Length) bytes, SHA-256 $hash)"
