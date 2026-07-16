param(
    [Parameter(Mandatory = $true)]
    [string]$BundleRoot
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($BundleRoot)
$resources = [IO.Path]::GetFullPath((Join-Path $root 'Hermes\resources'))
$asarPath = Join-Path $resources 'app.asar'
$destination = Join-Path $resources 'web-dist'
$stampPath = Join-Path $destination '.source-sha256'

if (-not (Test-Path -LiteralPath $asarPath -PathType Leaf)) {
    throw "Hermes app.asar was not found: $asarPath"
}

$sourceHash = (Get-FileHash -LiteralPath $asarPath -Algorithm SHA256).Hash
if ((Test-Path -LiteralPath (Join-Path $destination 'index.html') -PathType Leaf) -and
    (Test-Path -LiteralPath $stampPath -PathType Leaf) -and
    ((Get-Content -LiteralPath $stampPath -Raw).Trim() -eq $sourceHash)) {
    exit 0
}

$stream = [IO.File]::Open($asarPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
$temporary = "$destination.new-$([Guid]::NewGuid().ToString('N'))"
try {
    $prefix = New-Object byte[] 16
    if ($stream.Read($prefix, 0, 16) -ne 16) { throw 'Invalid ASAR header.' }
    $headerSize = [BitConverter]::ToUInt32($prefix, 4)
    $jsonLength = [BitConverter]::ToUInt32($prefix, 12)
    $jsonBytes = New-Object byte[] $jsonLength
    if ($stream.Read($jsonBytes, 0, $jsonLength) -ne $jsonLength) { throw 'Incomplete ASAR header.' }
    $header = [Text.Encoding]::UTF8.GetString($jsonBytes).TrimEnd([char]0) | ConvertFrom-Json
    $dist = $header.files.dist
    if ($null -eq $dist -or $null -eq $dist.files) { throw 'The Hermes ASAR does not contain a dist directory.' }
    $dataOffset = 8L + $headerSize
    [void](New-Item -ItemType Directory -Path $temporary -Force)

    function Export-AsarNode([object]$node, [string]$targetRoot) {
        foreach ($property in $node.files.PSObject.Properties) {
            $entry = $property.Value
            $target = Join-Path $targetRoot $property.Name
            if ($null -ne $entry.files) {
                [void](New-Item -ItemType Directory -Path $target -Force)
                Export-AsarNode $entry $target
                continue
            }
            if ($null -ne $entry.link) { throw "Unsupported ASAR link in dist: $($property.Name)" }
            [void](New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($target)) -Force)
            $remaining = [long]$entry.size
            [void]$stream.Seek($dataOffset + [long]$entry.offset, [IO.SeekOrigin]::Begin)
            $output = [IO.File]::Open($target, [IO.FileMode]::Create, [IO.FileAccess]::Write, [IO.FileShare]::None)
            try {
                $buffer = New-Object byte[] 131072
                while ($remaining -gt 0) {
                    $count = [Math]::Min($buffer.Length, $remaining)
                    $read = $stream.Read($buffer, 0, $count)
                    if ($read -le 0) { throw "Unexpected end of ASAR while extracting $($property.Name)." }
                    $output.Write($buffer, 0, $read)
                    $remaining -= $read
                }
            }
            finally { $output.Dispose() }
        }
    }

    Export-AsarNode $dist $temporary
    if (-not (Test-Path -LiteralPath (Join-Path $temporary 'index.html') -PathType Leaf)) {
        throw 'Extracted Hermes web UI is missing index.html.'
    }
    [IO.File]::WriteAllText((Join-Path $temporary '.source-sha256'), $sourceHash)
}
finally { $stream.Dispose() }

$backup = "$destination.old"
if (Test-Path -LiteralPath $backup) { Remove-Item -LiteralPath $backup -Recurse -Force }
if (Test-Path -LiteralPath $destination) { Move-Item -LiteralPath $destination -Destination $backup }
Move-Item -LiteralPath $temporary -Destination $destination
if (Test-Path -LiteralPath $backup) { Remove-Item -LiteralPath $backup -Recurse -Force }
