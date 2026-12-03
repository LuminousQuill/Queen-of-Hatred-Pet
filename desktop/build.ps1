param([string]$OutputDirectory = (Join-Path (Split-Path -Parent $PSScriptRoot) 'release-build\app'))
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$rig = Join-Path (Split-Path -Parent $PSScriptRoot) 'animations\02-skeleton'
$release = New-Item -Force -ItemType Directory -Path $OutputDirectory
$references = 'WindowsBase', 'PresentationCore', 'PresentationFramework' | ForEach-Object {
    '/reference:' + (Join-Path $framework "WPF\$_.dll")
}
$assets = Get-ChildItem -LiteralPath (Join-Path $rig 'art') -Filter '*.png' | ForEach-Object {
    '/resource:' + $_.FullName + ',' + $_.Name
}
$assets += '/resource:' + (Join-Path $rig 'Queen.tscn') + ',Queen.tscn'
$audioOut = Join-Path $PSScriptRoot '.build\action-audio'
$audioTracks = & python (Join-Path $PSScriptRoot 'mix-action-audio.py') $audioOut
if ($LASTEXITCODE -ne 0) { throw 'Failed to mix action audio' }
foreach ($track in $audioTracks) {
    $assets += '/resource:' + (Join-Path $audioOut $track) + ',action-' + $track
}
$poseDir = Join-Path (Split-Path -Parent $rig) '03-love-hate-poses'
$assets += '/resource:' + (Join-Path $poseDir 'insight-face/downcast.png') + ',insight-downcast.png'
foreach ($pose in @(@('01-*.png','cast-chant.png'),@('03-*.png','cast-pose.png'))) {
    $file = Get-Item -Path (Join-Path $poseDir $pose[0]) -ErrorAction Stop
    $assets += '/resource:' + $file.FullName + ',' + $pose[1]
}
foreach ($part in Get-ChildItem -LiteralPath (Join-Path $poseDir 'charge-layers') -Filter '*.png') {
    $assets += '/resource:' + $part.FullName + ',charge-' + $part.Name
}
foreach ($part in Get-ChildItem -LiteralPath (Join-Path $poseDir 'recovery/layers') -File) {
    $assets += '/resource:' + $part.FullName + ',recovery-' + $part.Name
}
$rhythmDir = Join-Path (Split-Path -Parent $rig) '07-arcana-rhythm/layers'
$shotDir = Join-Path (Split-Path -Parent $rig) '08-love-shot/layers'
foreach ($part in Get-ChildItem -LiteralPath $shotDir -File) {
    $assets += '/resource:' + $part.FullName + ',shot-' + $part.Name
}
foreach ($name in 'pressure','dimstar','refusal-shrug','refusal-sad') {
    $layers=Join-Path (Split-Path -Parent $rig) "09-mood/$name/layers"
    foreach ($part in Get-ChildItem -LiteralPath $layers -File) {
        $assets += '/resource:' + $part.FullName + ',' + $name + '-' + $part.Name
    }
}
foreach ($part in Get-ChildItem -LiteralPath $rhythmDir -File) {
    $assets += '/resource:' + $part.FullName + ',rhythm-' + $part.Name
}
$entranceDir = Join-Path (Split-Path -Parent $rig) '05-justice-entrance/layers'
foreach ($part in Get-ChildItem -LiteralPath $entranceDir -File) {
    $assets += '/resource:' + $part.FullName + ',justice-' + $part.Name
}
foreach ($part in Get-ChildItem -LiteralPath (Join-Path (Split-Path -Parent $rig) '04-daily/painted/layers') -File) {
    $assets += '/resource:' + $part.FullName + ',daily-' + $part.Name
}
$assets += '/resource:' + (Join-Path (Split-Path -Parent $rig) '10-corrosion/serpent-body.png') + ',corrosion-serpent-body.png'
$assets += '/resource:' + (Join-Path (Split-Path -Parent $rig) '10-corrosion/serpent-wing.png') + ',corrosion-serpent-wing.png'
$assets += '/resource:' + (Join-Path (Split-Path -Parent $rig) '10-corrosion/serpent-jaw.png') + ',corrosion-serpent-jaw.png'
$assets += '/resource:' + (Join-Path (Split-Path -Parent $rig) '10-corrosion/serpent-far-arm.png') + ',corrosion-serpent-far-arm.png'
$assets += '/resource:' + (Join-Path (Split-Path -Parent $rig) '10-corrosion/serpent-near-arm.png') + ',corrosion-serpent-near-arm.png'
foreach ($part in Get-ChildItem -LiteralPath (Join-Path (Split-Path -Parent $rig) '10-corrosion/sleep-layers') -File) {
    $assets += '/resource:' + $part.FullName + ',sleep-' + $part.Name
}
$assets += '/resource:' + (Join-Path (Split-Path -Parent $rig) '10-corrosion/black-heart.png') + ',corrosion-black-heart.png'
foreach ($part in Get-ChildItem -LiteralPath (Join-Path (Split-Path -Parent $rig) '10-corrosion/kneel-layers') -File) {
    $assets += '/resource:' + $part.FullName + ',kneel-' + $part.Name
}
foreach ($name in 'Panel.xaml','portrait.png','love-hate-seals.png','ego-wand.png') { $assets += '/resource:' + (Join-Path $PSScriptRoot $name) + ',' + $name }
foreach ($icon in Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'mood') -Filter '*.png') {
    $assets += '/resource:' + $icon.FullName + ',' + $icon.Name
}
$sources = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | ForEach-Object FullName
$program = Join-Path $release 'MagicGirlLove.exe'
foreach ($cel in 'gather','release','withdraw') {
    $assets += '/resource:' + (Join-Path (Split-Path -Parent $rig) "11-touch-gestures/$cel.png") + ',touch-' + $cel + '.png'
}
$response = [IO.Path]::GetTempFileName()
try {
    ($assets + $sources) | ForEach-Object { '"' + $_ + '"' } | Set-Content -LiteralPath $response -Encoding UTF8
    & (Join-Path $framework 'csc.exe') /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /define:RELEASE "/out:$program" /reference:System.Xaml.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll $references "@$response"
} finally { Remove-Item -LiteralPath $response }
if ($LASTEXITCODE -ne 0) { throw "WPF build failed ($LASTEXITCODE)" }
$manual = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $PSScriptRoot '使用说明.txt')
[IO.File]::WriteAllText((Join-Path $release.FullName '使用说明.txt'), $manual, [Text.Encoding]::UTF8)
Copy-Item -LiteralPath (Join-Path (Split-Path -Parent $PSScriptRoot) 'NOTICE.txt') -Destination $release.FullName
Write-Output $program
