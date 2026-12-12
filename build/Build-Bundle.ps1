$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$modId = 'JanusSpire2'
$stableVersion = '0.111.0'
$currentVersion = '0.115.0'
$implProject = "$modId.Impl.csproj"
$manifestPath = Join-Path $root 'mod_manifest.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$patchName = "$modId.115.pck"
$currentImplName = "$modId.Impl.dll"
if ($manifest.id -ne $modId -or $manifest.min_game_version -ne $stableVersion -or !$manifest.has_pck -or !$manifest.has_dll -or
    @($manifest.extra_dlls).Count -ne 1 -or $manifest.extra_dlls[0] -cne $currentImplName -or
    @($manifest.extra_pcks).Count -ne 1 -or $manifest.extra_pcks[0] -cne $patchName) {
    throw "Check '$manifestPath': min_game_version must be '$stableVersion', has_dll and has_pck must be true, extra_dlls must list '$currentImplName' and extra_pcks must list '$patchName'."
}
$version = [version]$manifest.version.TrimStart('v', 'V')
$configuration = $env:JANUS_CONFIGURATION
if ($configuration -notmatch '^[A-Za-z0-9][A-Za-z0-9_.-]*$') {
    throw "Invalid MSBuild configuration '$configuration'."
}
$godot = $env:JANUS_GODOT
$stableData = (Resolve-Path -LiteralPath $env:JANUS_STABLE_DATA).ProviderPath
$currentData = (Resolve-Path -LiteralPath $env:JANUS_CURRENT_DATA).ProviderPath
$currentDll = $env:JANUS_CURRENT_DLL
$gameRoot = $env:JANUS_CURRENT_GAME
foreach ($file in @('sts2.dll', 'GodotSharp.dll', '0Harmony.dll')) {
    if (!(Test-Path -LiteralPath (Join-Path $stableData $file) -PathType Leaf)) {
        throw "Missing $stableVersion reference '$file' in '$stableData'."
    }
}

function Invoke-Tool([string] $Executable, [string[]] $Arguments) {
    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Executable failed with exit code $LASTEXITCODE." }
}

$env:IsInnerGodotExport = 'true'
$env:BuildBundle = 'false'
$env:MSBUILDDISABLENODEREUSE = '1'
$work = Join-Path $root "temp/bundle/$configuration"
$gitArgs = @('-c', "safe.directory=$root", '-c', 'core.autocrlf=false', '-C', $root)
$stableRef = $env:JANUS_STABLE_REF
if (!$stableRef) {
    $stableRef = '2a35d244cd069c9916a24c2b8a1b1db62e43c0aa'
    foreach ($branch in @("refs/heads/$stableVersion", "refs/remotes/origin/$stableVersion")) {
        & git @gitArgs show-ref --verify --quiet $branch
        if ($LASTEXITCODE -eq 0) {
            $stableRef = $branch
            break
        }
    }
}
$commit = & git @gitArgs rev-parse --verify "$stableRef^{commit}"
if ($LASTEXITCODE -ne 0 -or $commit -notmatch '^[a-f0-9]{40}$') {
    throw "Cannot resolve the $stableVersion source ref '$stableRef'."
}
Write-Host "Building game $stableVersion from $stableRef ($commit)."
$snapshot = Join-Path $work "source-$commit-story"
New-Item -ItemType Directory -Force -Path $work, $snapshot | Out-Null
New-Item -ItemType File -Force -Path (Join-Path (Split-Path -Parent $work) '.gdignore') | Out-Null
$archive = Join-Path $work "$commit.tar"
$ready = Join-Path $snapshot '.source-ready'
if (!(Test-Path -LiteralPath $ready)) {
    Invoke-Tool git ($gitArgs + @('archive', '--format=tar', "--output=$archive", $commit))
    Invoke-Tool tar @('-xf', $archive, '-C', $snapshot)
    Remove-Item -LiteralPath $archive
    New-Item -ItemType File -Path $ready | Out-Null
}
Copy-Item -LiteralPath (Join-Path $root $implProject), (Join-Path $root "$modId.Impl.sln"), $manifestPath -Destination $snapshot -Force
# Normalize text resource line endings in the stable snapshot to LF so unchanged .tscn/.tres
# files match the current workspace byte-for-byte and do not bloat the differential patch PCK.
foreach ($textRes in (Get-ChildItem -LiteralPath (Join-Path $snapshot $modId) -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Extension -in '.tscn', '.tres' })) {
    $rawText = [IO.File]::ReadAllText($textRes.FullName)
    if ($rawText.Contains("`r`n")) {
        [IO.File]::WriteAllText($textRes.FullName, $rawText.Replace("`r`n", "`n"), [Text.UTF8Encoding]::new($false))
    }
}
$snapshotBuild = New-Item -ItemType Directory -Force -Path (Join-Path $snapshot 'build')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ModEntry.cs'), (Join-Path $PSScriptRoot '.gdignore') -Destination $snapshotBuild.FullName -Force
& (Join-Path $PSScriptRoot 'Stage-StoryContent.ps1') -SourceRoot $root -SnapshotRoot $snapshot
$entry = Join-Path $snapshot 'JanusSpire2Code/MainFile.cs'
$entrySource = [IO.File]::ReadAllText($entry)
$entrySource = $entrySource -replace '(?m)^\[ModInitializer\(nameof\(Initialize\)\)\]\r?\n', ''
[IO.File]::WriteAllText($entry, $entrySource)
$projectFile = Join-Path $snapshot 'project.godot'
$projectSettings = [IO.File]::ReadAllText($projectFile).Replace('project/assembly_name="JanusSpire2"', 'project/assembly_name="JanusSpire2.Impl"')
if ($projectSettings -notmatch '(?m)^import/use_multiple_threads=') {
    $projectSettings = $projectSettings.Replace('[editor]', "[editor]`n`nimport/use_multiple_threads=false")
}
[IO.File]::WriteAllText($projectFile, $projectSettings)
$preset = Join-Path $snapshot 'export_presets.cfg'
$presetText = [IO.File]::ReadAllText($preset)
if (!$presetText.Contains('exclude_filter="mod_manifest.json,')) {
    $presetText = $presetText -replace '(?m)^exclude_filter="', 'exclude_filter="mod_manifest.json,JanusSpire2.json,'
    [IO.File]::WriteAllText($preset, $presetText)
}

$staging = Join-Path $work ("staging-" + [guid]::NewGuid().ToString('N'))
$content = Join-Path $staging 'content'
New-Item -ItemType Directory -Path $content -Force | Out-Null

function Export-Pack([string] $Project, [string] $DataDir, [string] $RitsuVersion, [string] $Destination, [string] $Label, [string] $BasePack) {
    $env:Sts2DataDir = $DataDir
    $env:RitsuLibVersion = $RitsuVersion
    $log = Join-Path $work "godot-$Label.log"
    $arguments = @('--headless', '--editor', '--path', $Project)
    if ($BasePack) {
        $arguments += @('--patches', $BasePack, '--export-patch')
    } else {
        $arguments += '--export-pack'
    }
    $arguments += @('Windows Desktop', $Destination)
    & {
        $ErrorActionPreference = 'Continue'
        & $godot @arguments 2>&1
    } | ForEach-Object { $_.ToString() } | Set-Content -LiteralPath $log -Encoding UTF8
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $Destination -PathType Leaf) -or
        (Select-String -LiteralPath $log -Quiet -Pattern '^ERROR:|^SCRIPT ERROR:|^System\.\w+Exception:')) {
        throw "Godot export failed (exit $LASTEXITCODE). See $log."
    }
    $finalizeArgs = @{ PackPath = $Destination; Patch = [bool]$BasePack }
    if ($BasePack) { $finalizeArgs['BasePackPath'] = $BasePack }
    & (Join-Path $root 'tools/Finalize-ModPack.ps1') @finalizeArgs
}

$replaced = $false
try {
    $stableProject = Join-Path $snapshot $implProject
    $stableBuildArgs = @('build', $stableProject, '-v:q', '-p:NuGetAudit=false',
        "-p:Sts2DataDir=$stableData", '-p:RitsuLibVersion=0.6.10', '-p:JanusStableBuild=true')
    # Godot always reads the project's Debug output, even for a Release bundle.
    Invoke-Tool dotnet ($stableBuildArgs + @('-c', 'Debug'))
    if ($configuration -ne 'Debug') {
        Invoke-Tool dotnet ($stableBuildArgs + @('-c', $configuration))
        Invoke-Tool dotnet @('build', (Join-Path $root $implProject), '-c', 'Debug', '-v:q', '-p:NuGetAudit=false',
            "-p:Sts2DataDir=$currentData", "-p:RitsuLibVersion=$env:JANUS_CURRENT_RITSU")
    }
    $stableDll = Join-Path $snapshot ".godot/mono/temp/bin/$configuration/$modId.Impl.dll"
    foreach ($path in @($stableDll, $currentDll)) {
        $identity = [Reflection.AssemblyName]::GetAssemblyName($path)
        if ($identity.Name -ne "$modId.Impl" -or $identity.Version -ne [version]::new($version.Major, $version.Minor, $version.Build, [Math]::Max(0, $version.Revision))) {
            throw "Implementation '$path' does not match the manifest version and assembly identity."
        }
    }
    $launcherBuild = Join-Path $work 'launcher-dll'
    Invoke-Tool dotnet @('build', (Join-Path $PSScriptRoot "Launcher/$modId.Launcher.csproj"),
        '-c', $configuration, '-o', $launcherBuild, '-v:q', '-p:NuGetAudit=false',
        "-p:Sts2DataDir=$stableData", "-p:Version=$version")
    $launcher = Join-Path $launcherBuild "$modId.dll"
    $launcherIdentity = [Reflection.AssemblyName]::GetAssemblyName($launcher)
    if ($launcherIdentity.Name -ne $modId -or $launcherIdentity.Version -ne $identity.Version) {
        throw "Launcher and implementations have different assembly identities or versions."
    }
    Copy-Item -LiteralPath $launcher, $manifestPath -Destination $content
    Copy-Item -LiteralPath $stableDll -Destination (Join-Path $content "$modId.111.dll")
    Copy-Item -LiteralPath $currentDll -Destination (Join-Path $content $currentImplName)
    $basePack = Join-Path $content "$modId.pck"
    $env:JanusStableBuild = 'true'
    Export-Pack $snapshot $stableData '0.6.10' $basePack "g$stableVersion"
    $env:JanusStableBuild = 'false'
    $patchPack = Join-Path $content $patchName
    Export-Pack $root $currentData $env:JANUS_CURRENT_RITSU $patchPack "g$currentVersion" $basePack
    # Build a small, content-hashed metadata/scene overlay PCK so Steam downloads it as a fresh
    # atomic file instead of binary-delta-patching over older PCKs, repairing any broken .tscn/.import.
    $metaPackName = & (Join-Path $root 'tools/Build-MetaOverlayPack.ps1') `
        -BasePackPath $basePack -PatchPackPath $patchPack -OutputDirectory $content -PackPrefix "$modId.meta"
    $stagedManifestPath = Join-Path $content 'mod_manifest.json'
    $stagedManifestText = [IO.File]::ReadAllText($manifestPath, [Text.Encoding]::UTF8)
    $updatedManifestText = [Text.RegularExpressions.Regex]::Replace(
        $stagedManifestText,
        '("extra_pcks"\s*:\s*\[\s*"' + [Text.RegularExpressions.Regex]::Escape($patchName) + '")(\s*\])',
        ('$1, "' + $metaPackName + '"$2'),
        1)
    if ($updatedManifestText -eq $stagedManifestText) {
        throw "Failed to append '$metaPackName' to extra_pcks in staged '$stagedManifestPath'."
    }
    [IO.File]::WriteAllText($stagedManifestPath, $updatedManifestText, [Text.UTF8Encoding]::new($false))
    $stagedManifestCheck = $updatedManifestText | ConvertFrom-Json
    if (@($stagedManifestCheck.extra_pcks).Count -ne 2 -or $stagedManifestCheck.extra_pcks[1] -cne $metaPackName) {
        throw "Staged manifest extra_pcks validation failed for '$metaPackName'."
    }
    # The uploader's content-only command sends this directory as-is to the selected item.
    [IO.File]::WriteAllText((Join-Path $staging 'workshop.json'), '{}')

    $bundle = Join-Path $work $modId
    $previous = Join-Path $work ("previous-" + [guid]::NewGuid().ToString('N'))
    if (Test-Path -LiteralPath $bundle) {
        [IO.Directory]::Move($bundle, $previous)
    }
    try {
        [IO.Directory]::Move($staging, $bundle)
        $replaced = $true
    } catch {
        if (Test-Path -LiteralPath $previous) { [IO.Directory]::Move($previous, $bundle) }
        throw
    }
    $bundleContent = Join-Path $bundle 'content'
    Write-Host "Workshop content directory ($stableVersion and $currentVersion): $bundleContent"
    if ($env:JANUS_BUNDLE_MODS_PATH) {
        & (Join-Path $PSScriptRoot 'Install-Bundle.ps1') -BundlePath $bundleContent -ModsPath $env:JANUS_BUNDLE_MODS_PATH -GameRoot $gameRoot
    }
} finally {
    $cleanup = @($staging)
    if ($replaced) { $cleanup += $previous }
    foreach ($path in $cleanup) {
        if ($path -and (Test-Path -LiteralPath $path)) {
            $resolved = (Resolve-Path -LiteralPath $path).ProviderPath
            if ((Split-Path -Parent $resolved) -eq (Resolve-Path -LiteralPath $work).ProviderPath -and
                !((Get-Item -LiteralPath $resolved -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
                Remove-Item -LiteralPath $resolved -Recurse -Force
            }
        }
    }
}
