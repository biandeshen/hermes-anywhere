param(
    [string]$BundleRoot = 'F:\HermesDesktop-Portable',
    [int]$Attempts = 3,
    [int]$WaitSeconds = 10
)

$ErrorActionPreference = 'Stop'
$launcher = Join-Path $BundleRoot 'hermes.bat'
$log = Join-Path $BundleRoot 'workspace\hermes-home\logs\desktop.log'
$bundledPythonRoot = [IO.Path]::GetFullPath((Join-Path $BundleRoot 'workspace\hermes-home\hermes-agent\venv'))
if (-not (Test-Path -LiteralPath $launcher)) { throw "Launcher not found: $launcher" }

$results = foreach ($attempt in 1..$Attempts) {
    Get-Process -Name Hermes -ErrorAction SilentlyContinue | Stop-Process -Force
    Get-CimInstance Win32_Process -Filter "Name = 'python.exe'" -ErrorAction SilentlyContinue |
        Where-Object { $_.ExecutablePath -and [IO.Path]::GetFullPath($_.ExecutablePath).StartsWith($bundledPythonRoot, [StringComparison]::OrdinalIgnoreCase) } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force }
    Start-Sleep -Seconds 2
    $before = if (Test-Path -LiteralPath $log) { (Get-Item -LiteralPath $log).Length } else { 0 }
    $process = Start-Process -FilePath 'cmd.exe' -ArgumentList '/d', '/c', $launcher -PassThru -WindowStyle Hidden
    if (-not $process.WaitForExit(30000)) {
        $process.Kill()
        throw "Launcher batch did not exit within 30 seconds on attempt $attempt."
    }
    if ($process.ExitCode -ne 0) { throw "Launcher exited with code $($process.ExitCode) on attempt $attempt." }
    Start-Sleep -Seconds $WaitSeconds

    $after = (Get-Item -LiteralPath $log).Length
    $stream = [IO.File]::Open($log, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
    try {
        [void]$stream.Seek([Math]::Min($before, $after), [IO.SeekOrigin]::Begin)
        $reader = New-Object IO.StreamReader($stream)
        $added = $reader.ReadToEnd()
        $reader.Dispose()
    }
    finally { $stream.Dispose() }

    $hermes = @(Get-Process -Name Hermes -ErrorAction SilentlyContinue)
    [pscustomobject]@{
        Attempt = $attempt
        DashboardReady = $added -match 'HERMES_DASHBOARD_READY'
        BackendExited = $added -match 'backend exited'
        CorrectWebDist = $added -match 'resources\\web-dist'
        ProcessCount = $hermes.Count
        AllResponding = $hermes.Count -gt 0 -and @($hermes | Where-Object Responding).Count -eq $hermes.Count
    }
}

$results | Format-Table -AutoSize
$failed = @($results | Where-Object { -not $_.DashboardReady -or $_.BackendExited -or -not $_.CorrectWebDist -or -not $_.AllResponding })
if ($failed.Count -gt 0) { throw "$($failed.Count) of $Attempts cold-start attempts failed." }
Write-Host "PASS: $Attempts Hermes cold starts reached a responsive dashboard without backend exit."
