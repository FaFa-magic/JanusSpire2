param(
    [Parameter(Mandatory)] [string] $BundlePath,
    [Parameter(Mandatory)] [string] $ModsPath,
    [Parameter(Mandatory)] [string] $GameRoot
)

$ErrorActionPreference = 'Stop'
$modId = 'JanusSpire2'
$releasePath = Join-Path $GameRoot 'release_info.json'
if (!(Test-Path -LiteralPath $releasePath)) {
    $releasePath = Join-Path $GameRoot 'SlayTheSpire2.app/Contents/Resources/release_info.json'
}
$release = Get-Content -LiteralPath $releasePath -Raw -Encoding UTF8 | ConvertFrom-Json
$gameVersion = [version]$release.version.TrimStart('v', 'V')
if ($gameVersion.ToString(2) -notin '0.111','0.115') {
    throw "No Janus implementation for installed game $gameVersion."
}
$bundle = (Resolve-Path -LiteralPath $BundlePath).ProviderPath
$mods = [IO.Path]::GetFullPath($ModsPath)
$destination = Join-Path $mods $modId
$gameDirectory = Split-Path -Parent $mods
$gameExecutables = @('SlayTheSpire2.exe', 'SlayTheSpire2', 'SlayTheSpire2.x86_64') |
    ForEach-Object { Join-Path $gameDirectory $_ }

$patchName = "$modId.115.pck"
$currentDll = "$modId.Impl.dll"
$manifest = Get-Content -LiteralPath (Join-Path $bundle 'mod_manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$extraPcks = @($manifest.extra_pcks)
$metaPattern = '^' + [Text.RegularExpressions.Regex]::Escape("$modId.meta.") + '[0-9a-f]{8}\.pck$'
$validExtraPcks = ($extraPcks.Count -eq 1 -and $extraPcks[0] -ceq $patchName) -or
    ($extraPcks.Count -eq 2 -and $extraPcks[0] -ceq $patchName -and $extraPcks[1] -cmatch $metaPattern)
if ($manifest.id -cne $modId -or $manifest.min_game_version -ne '0.111.0' -or !$manifest.has_dll -or !$manifest.has_pck -or
    ($manifest.extra_dlls -join ',') -cne $currentDll -or !$validExtraPcks) {
    throw "Invalid dual-version package at '$bundle'."
}
$files = @("$modId.dll", "$modId.111.dll", $currentDll, "$modId.pck") + $extraPcks + @('mod_manifest.json')
$retiredFiles = @("$modId.json", "$modId-0.111.0.dll", "$modId-0.115.0.dll", "$modId-0.115.0.pck")
if (Test-Path -LiteralPath $destination -PathType Container) {
    foreach ($oldMeta in (Get-ChildItem -LiteralPath $destination -File -Filter "$modId.meta.*.pck" -ErrorAction SilentlyContinue)) {
        if ($oldMeta.Name -notin $extraPcks) {
            $retiredFiles += $oldMeta.Name
        }
    }
}
# Remove only known payloads of the previous launcher layout during migration.
$directories = @($mods, $destination, (Join-Path $destination 'bin'))
foreach ($legacy in @('g0.111.0', 'g0.113.1', 'g0.114.0')) {
    $directories += Join-Path $destination "bin/$legacy"
    $retiredFiles += @("bin/$legacy/$modId.Impl.dll", "bin/$legacy/$modId.pck", "bin/$legacy/$modId.patch.pck")
}

foreach ($relative in $files) {
    $source = Join-Path $bundle $relative
    if (!(Test-Path -LiteralPath $source -PathType Leaf)) {
        throw "Missing bundle file '$source'."
    }
}
foreach ($directory in $directories) {
    if (Test-Path -LiteralPath $directory) {
        $item = Get-Item -LiteralPath $directory -Force
        if (!$item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Expected an ordinary mod directory at '$directory'."
        }
    }
}

# The game's recursive manifest scan must not see staged files or backups.
$transaction = Join-Path $gameDirectory (".$modId-install-" + [guid]::NewGuid().ToString('N'))
$staged = Join-Path $transaction 'new'
$previous = Join-Path $transaction 'previous'
$savedFiles = [Collections.Generic.List[string]]::new()
$installedFiles = [Collections.Generic.List[string]]::new()
$canCleanUp = $true
$installMutex = [Threading.Mutex]::new($false, "$modId.InstallBundle")
$ownsInstallMutex = $false
try {
    foreach ($relative in $files) {
        $target = Join-Path $staged $relative
        [IO.Directory]::CreateDirectory((Split-Path -Parent $target)) | Out-Null
        [IO.File]::Copy((Join-Path $bundle $relative), $target)
    }
    try {
        $ownsInstallMutex = $installMutex.WaitOne([TimeSpan]::FromSeconds(30))
    } catch [Threading.AbandonedMutexException] {
        $ownsInstallMutex = $true
    }
    if (!$ownsInstallMutex) {
        throw "Another $modId installation is in progress. Bundle built at $bundle."
    }
    if (Get-Process -Name SlayTheSpire2,SlayTheSpire2.x86_64 -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -in $gameExecutables }) {
        Write-Warning "Bundle built at $bundle. Installation skipped because Slay the Spire 2 is running. Close it and build again."
        return
    }

    $filesToReplace = @('mod_manifest.json') + $retiredFiles + @($files | Where-Object { $_ -ne 'mod_manifest.json' })
    foreach ($relative in $filesToReplace) {
        $target = Join-Path $destination $relative
        if (Test-Path -LiteralPath $target) {
            $item = Get-Item -LiteralPath $target -Force
            if ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
                throw "Expected an ordinary mod file at '$target'."
            }
            $backup = Join-Path $previous $relative
            [IO.Directory]::CreateDirectory((Split-Path -Parent $backup)) | Out-Null
            [IO.File]::Move($target, $backup)
            $savedFiles.Add($relative)
        }
    }
    foreach ($relative in $files) {
        $target = Join-Path $destination $relative
        [IO.Directory]::CreateDirectory((Split-Path -Parent $target)) | Out-Null
        [IO.File]::Move((Join-Path $staged $relative), $target)
        $installedFiles.Add($relative)
    }
} catch {
    $installError = $_
    $canCleanUp = $false
    try {
        foreach ($relative in $installedFiles) {
            [IO.File]::Delete((Join-Path $destination $relative))
        }
        for ($index = $savedFiles.Count - 1; $index -ge 0; $index--) {
            $relative = $savedFiles[$index]
            [IO.File]::Move((Join-Path $previous $relative), (Join-Path $destination $relative))
        }
        $canCleanUp = $true
    } catch {
        throw "Installation failed and could not be rolled back. Backup: $previous. $($_.Exception.GetBaseException().Message)"
    }
    $failure = $installError.Exception.GetBaseException()
    if ($env:OS -eq 'Windows_NT' -and ($failure.HResult -band 0xffff) -in 5, 32, 33) {
        Write-Warning "Bundle built at $bundle. Installation skipped: $($failure.Message) Close any program using the mod or check folder permissions, then build again."
        return
    }
    throw $installError
} finally {
    if ($ownsInstallMutex) {
        $installMutex.ReleaseMutex()
    }
    $installMutex.Dispose()
    if ($canCleanUp -and (Test-Path -LiteralPath $transaction)) {
        $resolved = (Resolve-Path -LiteralPath $transaction).ProviderPath
        if ($resolved -eq [IO.Path]::GetFullPath($transaction) -and
            !((Get-Item -LiteralPath $resolved -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
Write-Host "Installed dual-version package for game $gameVersion at $destination"
