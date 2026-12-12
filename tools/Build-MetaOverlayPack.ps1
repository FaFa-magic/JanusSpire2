param(
    [Parameter(Mandatory)][string]$BasePackPath,
    [Parameter(Mandatory)][string]$PatchPackPath,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$PackPrefix = 'JanusSpire2.meta'
)
$ErrorActionPreference = 'Stop'

# Build a small, deterministic, content-hashed Godot PCK v3 containing the final merged
# text/metadata/script resources (.tscn, .tres, .import, .gd.remap, .gdc, resource_uid_cache.bin)
# from BasePack + PatchPack. Because its filename changes whenever its contents change, Steam
# Workshop downloads it as a fresh atomic file instead of binary-delta-patching over an older PCK,
# healing any previously truncated/corrupted .tscn or .import entries on player machines.

function Test-MetaOverlayEntry([string]$Path) {
    if ($Path -eq 'JanusSpire2/resource_uid_cache.bin') { return $true }
    return (
        $Path.EndsWith('.tscn', [StringComparison]::OrdinalIgnoreCase) -or
        $Path.EndsWith('.tres', [StringComparison]::OrdinalIgnoreCase) -or
        $Path.EndsWith('.import', [StringComparison]::OrdinalIgnoreCase) -or
        $Path.EndsWith('.gd.remap', [StringComparison]::OrdinalIgnoreCase) -or
        $Path.EndsWith('.gdc', [StringComparison]::OrdinalIgnoreCase)
    )
}

function Read-SelectedPackEntries([string]$PackPath, [Collections.Generic.Dictionary[string, byte[]]]$Merged) {
    $fs = [IO.File]::OpenRead($PackPath)
    try {
        $br = [IO.BinaryReader]::new($fs, [Text.Encoding]::UTF8, $true)
        if ($br.ReadUInt32() -ne 0x43504447 -or $br.ReadUInt32() -ne 3) {
            throw "Expected an unembedded Godot PCK v3 at '$PackPath'."
        }
        $fs.Position = 20
        if ($br.ReadUInt32() -ne 2) {
            throw "Expected an unencrypted PCK with trailing directory at '$PackPath'."
        }
        $fileBase = $br.ReadUInt64()
        $dirOffset = $br.ReadUInt64()
        $fs.Position = [int64]$dirOffset
        $count = $br.ReadUInt32()
        for ($i = 0; $i -lt $count; $i++) {
            $pathLen = $br.ReadUInt32()
            if ($pathLen -gt 65536) { throw "Invalid PCK path length in '$PackPath'." }
            $entryPath = [Text.Encoding]::UTF8.GetString($br.ReadBytes([int]$pathLen)).TrimEnd([char]0)
            $relOffset = $br.ReadUInt64()
            $size = $br.ReadUInt64()
            $null = $br.ReadBytes(16) # md5
            $flags = $br.ReadUInt32()

            if (!(Test-MetaOverlayEntry $entryPath)) { continue }
            if (($flags -band 2) -ne 0) {
                $null = $Merged.Remove($entryPath)
                continue
            }
            $savedPos = $fs.Position
            $fs.Position = [int64]($fileBase + $relOffset)
            $data = $br.ReadBytes([int]$size)
            if ($data.Length -ne [int]$size) {
                throw "Short read for '$entryPath' in '$PackPath'."
            }
            $fs.Position = $savedPos
            $Merged[$entryPath] = $data
        }
    } finally {
        $fs.Dispose()
    }
}

$merged = [Collections.Generic.Dictionary[string, byte[]]]::new([StringComparer]::Ordinal)
Read-SelectedPackEntries $BasePackPath $merged
Read-SelectedPackEntries $PatchPackPath $merged

if ($merged.Count -eq 0) {
    throw "No metadata/scene entries found when building meta overlay pack."
}

$sortedPaths = [Collections.Generic.List[string]]::new($merged.Keys)
$sortedPaths.Sort([StringComparer]::Ordinal)

New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$tempPath = Join-Path $OutputDirectory (".$PackPrefix.tmp." + [guid]::NewGuid().ToString('N') + '.pck')
try {
    $ofs = [IO.File]::Create($tempPath)
    try {
        $bw = [IO.BinaryWriter]::new($ofs, [Text.Encoding]::UTF8, $true)
        $md5 = [Security.Cryptography.MD5]::Create()
        try {
            $fileBase = [uint64]112
            $bw.Write([uint32]0x43504447) # "GDPC"
            $bw.Write([uint32]3)          # PCK format v3
            $bw.Write([uint32]4)          # Godot 4.5.1
            $bw.Write([uint32]5)
            $bw.Write([uint32]1)
            $bw.Write([uint32]2)          # PACK_REL_FILEBASE (trailing directory)
            $bw.Write($fileBase)
            $dirOffsetPos = $ofs.Position
            $bw.Write([uint64]0)          # placeholder dirOffset
            $bw.Write([byte[]]::new(112 - [int]$ofs.Position))

            $dirEntries = [Collections.Generic.List[object]]::new($sortedPaths.Count)
            foreach ($entryPath in $sortedPaths) {
                $data = $merged[$entryPath]
                while (($ofs.Position % 16) -ne 0) { $bw.Write([byte]0) }
                $relOffset = [uint64]$ofs.Position - $fileBase
                if ($data.Length -gt 0) {
                    $bw.Write($data)
                }
                $hash = $md5.ComputeHash($data)
                $dirEntries.Add([PSCustomObject]@{
                    Path = $entryPath
                    RelOff = $relOffset
                    Size = [uint64]$data.Length
                    Md5 = $hash
                })
            }

            while (($ofs.Position % 16) -ne 0) { $bw.Write([byte]0) }
            $dirOffset = [uint64]$ofs.Position
            $bw.Write([uint32]$dirEntries.Count)
            foreach ($entry in $dirEntries) {
                $pathBytes = [Text.Encoding]::UTF8.GetBytes($entry.Path)
                $padLen = ($pathBytes.Length + 3) -band (-bnot 3)
                $padded = [byte[]]::new($padLen)
                [Array]::Copy($pathBytes, $padded, $pathBytes.Length)
                $bw.Write([uint32]$padLen)
                $bw.Write($padded)
                $bw.Write($entry.RelOff)
                $bw.Write($entry.Size)
                $bw.Write($entry.Md5)
                $bw.Write([uint32]0)
            }
            $ofs.Position = $dirOffsetPos
            $bw.Write($dirOffset)
            $bw.Flush()
        } finally {
            $md5.Dispose()
        }
    } finally {
        $ofs.Dispose()
    }

    $sha256 = (Get-FileHash -LiteralPath $tempPath -Algorithm SHA256).Hash.ToLowerInvariant()
    $hash8 = $sha256.Substring(0, 8)
    $fileName = "$PackPrefix.$hash8.pck"
    $finalPath = Join-Path $OutputDirectory $fileName
    if (Test-Path -LiteralPath $finalPath) {
        Remove-Item -LiteralPath $finalPath -Force
    }
    [IO.File]::Move($tempPath, $finalPath)
    $tempPath = $null

    $validationOutput = & (Join-Path $PSScriptRoot 'Finalize-ModPack.ps1') -PackPath $finalPath -Patch -BasePackPath @($BasePackPath, $PatchPackPath)
    foreach ($line in $validationOutput) {
        Write-Host "[MetaOverlay] $line"
    }
    $sizeBytes = (Get-Item -LiteralPath $finalPath).Length
    Write-Host "[MetaOverlay] Built $fileName ($($sortedPaths.Count) entries, $sizeBytes bytes, sha256=$sha256)."
    return $fileName
} finally {
    if ($tempPath -and (Test-Path -LiteralPath $tempPath)) {
        Remove-Item -LiteralPath $tempPath -Force
    }
}
