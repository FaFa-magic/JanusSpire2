param([Parameter(Mandatory=$true)][string]$SourceRoot,
      [Parameter(Mandatory=$true)][string]$SnapshotRoot)
$ErrorActionPreference='Stop'
# The two game builds share this presentation-only feature. Keep unrelated
# current-version gameplay patches out of the stable source snapshot.
$source=(Resolve-Path -LiteralPath $SourceRoot).ProviderPath
$snapshot=(Resolve-Path -LiteralPath $SnapshotRoot).ProviderPath
$bundleRoot=[IO.Path]::GetFullPath((Join-Path $source 'temp/bundle'))
if (!$snapshot.StartsWith($bundleRoot+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) {
    throw "Story staging must stay inside $bundleRoot."
}
foreach($relative in @('JanusSpire2Code/Story','JanusSpire2/scenes/story','JanusSpire2/images/story','JanusSpire2/audio/story','JanusSpire2/videos/story','JanusSpire2/story')) {
    $srcDir=Join-Path $source $relative
    if (!(Test-Path -LiteralPath $srcDir)) { continue }
    $destination=Join-Path $snapshot $relative
    if (Test-Path -LiteralPath $destination) { Remove-Item -LiteralPath $destination -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Copy-Item -Path (Join-Path $srcDir '*') -Destination $destination -Recurse -Force
}
foreach($language in @('zhs','jpn','eng','kor')) {
    $relative="JanusSpire2/localization/$language/epochs.json"
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination (Join-Path $snapshot $relative) -Force
}
$entry=Join-Path $snapshot 'JanusSpire2Code/MainFile.cs'
$content=[IO.File]::ReadAllText($entry)
$content=$content -replace '(?m)^[ \t]*patcher\.RegisterPatch<Story\.\w+>\(\);\r?\n',''
if(!$content.Contains('Story.JanusStoryRegistration.Register(patcher);')) {
    $marker='JanusWorkshopVoteUi.Register(patcher);'
    if(!$content.Contains($marker)){throw 'Stable initializer has changed; story registration needs review.'}
    $content=$content.Replace($marker,$marker+"`n`t`tStory.JanusStoryRegistration.Register(patcher);")
    [IO.File]::WriteAllText($entry,$content)
}
$preset=Join-Path $snapshot 'export_presets.cfg'
$content=[IO.File]::ReadAllText($preset)
$changed=$false
if(!$content.Contains('JanusSpire2/story/*.json')) {
    $content=$content -replace '(?m)^include_filter="','include_filter="JanusSpire2/story/*.json,'
    $changed=$true
}
if(!$content.Contains('*.ogv')) {
    $content=$content -replace '(?m)^include_filter="','include_filter="*.ogv,'
    $changed=$true
}
if($changed) {
    [IO.File]::WriteAllText($preset,$content)
}
