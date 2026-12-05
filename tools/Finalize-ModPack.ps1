param(
    [Parameter(Mandatory)][string]$PackPath,
    [switch]$Patch,
    [string]$BasePackPath = ''
)
$ErrorActionPreference = 'Stop'
# Godot 4.5 emits standalone-project globals even for --export-pack. A mod must
# not shadow the host game's configuration or global script/UID registries.
$modUidCache = 'JanusSpire2/resource_uid_cache.bin'

function Read-PackPaths([string]$Path) {
    $set = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $fs = [IO.File]::OpenRead($Path)
    try {
        $br = [IO.BinaryReader]::new($fs, [Text.Encoding]::UTF8, $true)
        if ($br.ReadUInt32() -ne 0x43504447 -or $br.ReadUInt32() -ne 3) {
            throw "Expected an unembedded Godot PCK v3 at '$Path'."
        }
        $fs.Position = 20
        if ($br.ReadUInt32() -ne 2) { throw "Expected an unencrypted PCK with trailing directory at '$Path'." }
        $null = $br.ReadUInt64()
        $dirOffset = $br.ReadUInt64()
        $fs.Position = $dirOffset
        $c = $br.ReadUInt32()
        for ($i = 0; $i -lt $c; $i++) {
            $pl = $br.ReadUInt32()
            $p = [Text.Encoding]::UTF8.GetString($br.ReadBytes($pl)).TrimEnd([char]0)
            $null = $br.ReadBytes(32)
            $fl = $br.ReadUInt32()
            if (($fl -band 2) -eq 0) { $null = $set.Add($p) }
        }
    } finally { $fs.Dispose() }
    return $set
}

$basePaths = if ($Patch -and $BasePackPath -and (Test-Path -LiteralPath $BasePackPath)) {
    Read-PackPaths $BasePackPath
} else {
    [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
}

$stream = [IO.File]::Open($PackPath, [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite)
try {
    $reader = [IO.BinaryReader]::new($stream, [Text.Encoding]::UTF8, $true)
    if ($reader.ReadUInt32() -ne 0x43504447 -or $reader.ReadUInt32() -ne 3) {
        throw 'Expected an unembedded Godot PCK v3.'
    }
    $stream.Position = 20
    if ($reader.ReadUInt32() -ne 2) { throw 'Expected an unencrypted PCK with a trailing directory.' }
    $fileBase = $reader.ReadUInt64()
    $directoryOffset = $reader.ReadUInt64()
    $stream.Position = $directoryOffset
    $count = $reader.ReadUInt32()
    $entries = [Collections.Generic.List[byte[]]]::new()
    $paths = [Collections.Generic.List[string]]::new()
    $activePaths = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $importEntries = [Collections.Generic.List[object]]::new()
    $removed = [Collections.Generic.List[string]]::new()
    $allEntriesForCheck = [Collections.Generic.List[object]]::new()
    for ($i = 0; $i -lt $count; $i++) {
        $entryStart = $stream.Position
        $pathLength = $reader.ReadUInt32()
        if ($pathLength -gt 65536) { throw 'Invalid PCK resource path length.' }
        $path = [Text.Encoding]::UTF8.GetString($reader.ReadBytes($pathLength)).TrimEnd([char]0)
        $metadata = $reader.ReadBytes(36) # offset(8), size(8), MD5(16), flags(4)
        $entryEnd = $stream.Position
        $stream.Position = $entryStart
        $bytes = $reader.ReadBytes([int]($entryEnd - $entryStart))
        $entryOffset = [BitConverter]::ToUInt64($metadata, 0)
        $entrySize = [BitConverter]::ToUInt64($metadata, 8)
        $entryMd5 = [BitConverter]::ToString($metadata, 16, 16)
        $entryFlags = [BitConverter]::ToUInt32($metadata, 32)
        # A differential export may mark the base pack's renamed cache as removed.
        if ($path -eq $modUidCache -and ($entryFlags -band 2)) { continue }
        if ($path -eq '.godot/uid_cache.bin') {
            $path = $modUidCache
            $paddedLength = ($path.Length + 3) -band (-bnot 3)
            $paddedPath = [Text.Encoding]::UTF8.GetBytes($path.PadRight($paddedLength, [char]0))
            $bytes = [BitConverter]::GetBytes([uint32]$paddedLength) + $paddedPath + $metadata
        }
        if ($path -in @('project.binary', '.godot/extension_list.cfg', '.godot/global_script_class_cache.cfg')) {
            $removed.Add($path)
        } else {
            $entries.Add($bytes)
            $paths.Add($path)
            if (($entryFlags -band 2) -eq 0) {
                $null = $activePaths.Add($path)
                $metaObj = [PSCustomObject]@{ Path = $path; Offset = $entryOffset; Size = $entrySize; Md5 = $entryMd5 }
                $allEntriesForCheck.Add($metaObj)
                if ($path.EndsWith('.import', [StringComparison]::OrdinalIgnoreCase)) {
                    $importEntries.Add($metaObj)
                }
            }
        }
    }
    if ($stream.Position -ne $stream.Length) { throw 'Unexpected PCK trailer; refusing to rewrite.' }
    if ($modUidCache -notin $paths) { throw 'Janus resource UID cache is missing.' }
    if (!$Patch -and ('JanusSpire2/sfx/Janus.bank' -notin $paths -or 'JanusSpire2/sfx/Janus.guids.txt' -notin $paths)) {
        throw 'Janus audio bank or GUID mappings are missing.'
    }
    if (@($paths | Where-Object { $_ -match '^(addons/fmod/|FMOD/|temp/)|(^|/)Master(\.strings)?\.bank$|^JanusSpire2/sfx/.*\.mp3(\.import)?$' }).Count) {
        throw 'Development-only FMOD resources are present in the pack.'
    }

    # Verify binary integrity (bounds + MD5) and validate all .import remap metadata before rewriting the index.
    $md5Algo = [Security.Cryptography.MD5]::Create()
    try {
        foreach ($item in $allEntriesForCheck) {
            $absOffset = $fileBase + $item.Offset
            if ($absOffset + $item.Size -gt $directoryOffset) {
                throw "PCK entry '$($item.Path)' exceeds data section bounds (offset=$absOffset, size=$($item.Size), dirOffset=$directoryOffset)."
            }
            if ($item.Size -gt 0) {
                $stream.Position = $absOffset
                $buf = $reader.ReadBytes([int]$item.Size)
                $actualMd5 = [BitConverter]::ToString($md5Algo.ComputeHash($buf))
                if ($actualMd5 -ne $item.Md5) {
                    throw "PCK MD5 mismatch for '$($item.Path)' (expected $($item.Md5), got $actualMd5)."
                }
            }
        }
        foreach ($imp in $importEntries) {
            $stream.Position = $fileBase + $imp.Offset
            $text = [Text.Encoding]::UTF8.GetString($reader.ReadBytes([int]$imp.Size)).TrimEnd([char]0)
            if ($text -notmatch '^\[remap\]' -or $text -match '(?m)^valid=false\s*$') {
                throw "Invalid .import metadata in PCK for '$($imp.Path)'."
            }
            if ($text -match 'path="res://([^"]+)"') {
                $target = $Matches[1]
                if (!$activePaths.Contains($target) -and !$basePaths.Contains($target)) {
                    throw "Import '$($imp.Path)' references missing pack target '$target'."
                }
            }
        }
    } finally { $md5Algo.Dispose() }

    # Keep all resource bytes and offsets intact; rewrite only the final index.
    $stream.Position = $directoryOffset
    $writer = [IO.BinaryWriter]::new($stream, [Text.Encoding]::UTF8, $true)
    $writer.Write([uint32]$entries.Count)
    foreach ($entry in $entries) { $writer.Write($entry) }
    $writer.Flush()
    $stream.SetLength($stream.Position)
    Write-Output "Validated $($entries.Count) resources ($($importEntries.Count) imports verified, MD5 OK) including the Janus UID cache. Removed host-global entries: $($removed -join ', ')"
} finally { $stream.Dispose() }
