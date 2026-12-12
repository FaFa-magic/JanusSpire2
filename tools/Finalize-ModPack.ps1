param(
    [Parameter(Mandatory)][string]$PackPath,
    [switch]$Patch,
    [string[]]$BasePackPath = @()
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
    return ,$set
}

$basePaths = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
if ($Patch -and $BasePackPath) {
    foreach ($bp in $BasePackPath) {
        if ($bp -and (Test-Path -LiteralPath $bp)) {
            $basePaths.UnionWith((Read-PackPaths $bp))
        }
    }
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
    $textResourceEntries = [Collections.Generic.List[object]]::new()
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
                } elseif ($path.EndsWith('.tscn', [StringComparison]::OrdinalIgnoreCase) -or
                          $path.EndsWith('.tres', [StringComparison]::OrdinalIgnoreCase)) {
                    $textResourceEntries.Add($metaObj)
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
        $strictUtf8 = [Text.UTF8Encoding]::new($false, $true)
        foreach ($imp in $importEntries) {
            $stream.Position = $fileBase + $imp.Offset
            $rawImp = $reader.ReadBytes([int]$imp.Size)
            # Godot 4.5 appends a trailing NUL byte to exported .import remap stubs; reject empty or embedded NULs.
            $impLen = $rawImp.Length
            while ($impLen -gt 0 -and $rawImp[$impLen - 1] -eq 0) { $impLen-- }
            if ($impLen -le 0) {
                throw "Empty .import metadata in PCK for '$($imp.Path)'."
            }
            if ($impLen -ge 3 -and $rawImp[0] -eq 0xEF -and $rawImp[1] -eq 0xBB -and $rawImp[2] -eq 0xBF) {
                throw "UTF-8 BOM detected in .import metadata '$($imp.Path)'."
            }
            if ([Array]::IndexOf($rawImp, [byte]0, 0, $impLen) -ge 0) {
                throw "Embedded NUL byte detected in .import metadata '$($imp.Path)'."
            }
            try {
                $text = $strictUtf8.GetString($rawImp, 0, $impLen)
            } catch {
                throw "Invalid UTF-8 bytes in .import metadata '$($imp.Path)': $($_.Exception.Message)"
            }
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
        $tscnChecked = 0
        $tresChecked = 0
        foreach ($res in $textResourceEntries) {
            if ($res.Size -le 0) {
                throw "Empty text resource in PCK: '$($res.Path)'."
            }
            $stream.Position = $fileBase + $res.Offset
            $rawBytes = $reader.ReadBytes([int]$res.Size)
            if ($rawBytes.Length -ge 3 -and $rawBytes[0] -eq 0xEF -and $rawBytes[1] -eq 0xBB -and $rawBytes[2] -eq 0xBF) {
                throw "UTF-8 BOM detected in Godot text resource '$($res.Path)'."
            }
            if ($rawBytes.Length -ge 4 -and $rawBytes[0] -eq 0x52 -and $rawBytes[1] -eq 0x53 -and $rawBytes[2] -eq 0x52 -and $rawBytes[3] -eq 0x43) {
                throw "Unexpected binary RSRC payload stored under text extension '$($res.Path)'."
            }
            if ([Array]::IndexOf($rawBytes, [byte]0) -ge 0) {
                throw "NUL byte detected in Godot text resource '$($res.Path)'."
            }
            try {
                $text = $strictUtf8.GetString($rawBytes)
            } catch {
                throw "Invalid UTF-8 bytes in Godot text resource '$($res.Path)': $($_.Exception.Message)"
            }
            $isScene = $res.Path.EndsWith('.tscn', [StringComparison]::OrdinalIgnoreCase)
            if ($isScene) {
                $tscnChecked++
                if ($text -notmatch '^\[gd_scene\b[^\r\n]*\]') {
                    throw "Invalid .tscn header in PCK for '$($res.Path)' (expected '[gd_scene ...]')."
                }
            } else {
                $tresChecked++
                if ($text -notmatch '^\[gd_resource\b[^\r\n]*\]') {
                    throw "Invalid .tres header in PCK for '$($res.Path)' (expected '[gd_resource ...]')."
                }
            }
            foreach ($line in ($text -split '\r?\n')) {
                if ($line -match '^\[(gd_scene|gd_resource|ext_resource|sub_resource|node|connection|editable|resource)\b' -and
                    $line.TrimEnd() -notmatch '\]$') {
                    throw "Malformed section header in PCK resource '$($res.Path)': $line"
                }
            }
            foreach ($m in [Text.RegularExpressions.Regex]::Matches($text, '\[ext_resource\b[^\r\n]*?\bpath="res://(JanusSpire2/[^"]+)"')) {
                $dep = $m.Groups[1].Value
                if ($dep.EndsWith('.cs', [StringComparison]::OrdinalIgnoreCase)) { continue }
                $candidates = [Collections.Generic.List[string]]::new()
                $candidates.Add($dep)
                $candidates.Add("$dep.import")
                $candidates.Add("$dep.remap")
                if ($dep.EndsWith('.gd', [StringComparison]::OrdinalIgnoreCase)) {
                    $candidates.Add("${dep}c")
                }
                $foundDep = $false
                foreach ($cand in $candidates) {
                    if ($activePaths.Contains($cand) -or $basePaths.Contains($cand)) {
                        $foundDep = $true
                        break
                    }
                }
                if (!$foundDep) {
                    throw "Resource '$($res.Path)' references missing pack dependency '$dep'."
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
    Write-Output "Validated $($entries.Count) resources ($($importEntries.Count) imports, $tscnChecked .tscn, $tresChecked .tres verified, MD5 OK) including the Janus UID cache. Removed host-global entries: $($removed -join ', ')"
} finally { $stream.Dispose() }
