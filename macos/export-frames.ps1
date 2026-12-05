param(
    [Parameter(Mandatory=$true)][string]$Assembly,
    [Parameter(Mandatory=$true)][string]$Output,
    [string[]]$Only,
    [ValidateRange(5,60)][int]$FramesPerSecond = 12
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$encoder = (Get-Command ffmpeg -CommandType Application).Source
$library = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $Assembly).Path)
$instance = [Reflection.BindingFlags]'NonPublic,Public,Instance'
$static = [Reflection.BindingFlags]'NonPublic,Public,Static'
$artType = $library.GetType('MagicGirlLove.QueenArt', $true)
$rigType = $library.GetType('MagicGirlLove.QueenRig', $true)
$petType = $library.GetType('MagicGirlLove.PetWindow', $true)
$phaseType = $library.GetType('MagicGirlLove.CorrosionPhase', $true)
$castType = $library.GetType('MagicGirlLove.LoveHateCast', $true)
$lightType = $library.GetType('MagicGirlLove.LoveHateLight', $true)
$serpentType = $library.GetType('MagicGirlLove.SerpentPetMotion', $true)
$curtainType = $library.GetType('MagicGirlLove.StarCurtain', $true)
$faceType = $library.GetType('MagicGirlLove.FaceMood', $true)
$insightType = $library.GetType('MagicGirlLove.InsightMap', $true)
$staffEffects = @{
    Cast=$library.GetType('MagicGirlLove.WandSpell', $true)
    HeartDance=$library.GetType('MagicGirlLove.HeartDanceLight', $true)
    StarMap=$library.GetType('MagicGirlLove.StarMapLight', $true)
}
$size = [Windows.Size]::new(465, 358)
$arena = [Windows.Rect]::new($size)
$zero = [Windows.Point]::new(0, 0)
$gutter = [Windows.Vector]::new(40, 0)
if ($artType.GetField('CanvasWidth', $static).GetRawConstantValue() -ne $size.Width -or
    $artType.GetField('CanvasHeight', $static).GetRawConstantValue() -ne $size.Height -or
    $artType.GetField('LeftGutter', $static).GetRawConstantValue() -ne $gutter.X) {
    throw 'Windows artwork bounds changed. Update the macOS placement and exporter together.'
}

function New-Renderer($type) {
    [Activator]::CreateInstance($type, $true)
}

function Set-Rig($rig, [string]$clip, [int]$mood, [bool]$air) {
    $rigType.GetField('Clip', $instance).SetValue($rig, $clip)
    $rigType.GetField('MoodBoxes', $instance).SetValue($rig, $mood)
    foreach ($name in 'MoodActionInAir', 'ShotInAir', 'DanceInAir') {
        $rigType.GetField($name, $instance).SetValue($rig, $air)
    }
}

function Save-Frame($element, [string]$path) {
    $element.Measure($size)
    $element.Arrange($arena)
    $element.UpdateLayout()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new(
        [int]$size.Width, [int]$size.Height, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($element)
    $png = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.File]::Create($path)
    try { $png.Save($stream) } finally { $stream.Dispose() }
}

function Export-Point([Windows.Point]$point) {
    [ordered]@{ x=[Math]::Round($point.X, 3); y=[Math]::Round($point.Y, 3) }
}

function Assert-AnimatedWebP([string]$path) {
    $reader = [IO.BinaryReader]::new([IO.File]::OpenRead($path))
    try {
        $header = $reader.ReadBytes(21)
        if ($header.Length -ne 21 -or [Text.Encoding]::ASCII.GetString($header, 8, 8) -ne 'WEBPVP8X' -or
            ($header[20] -band 0x12) -ne 0x12) {
            throw "Export did not produce a transparent animation: $path"
        }
    } finally { $reader.Dispose() }
}

$probe = New-Renderer $artType
$rigField = $artType.GetField('Rig', $instance)
$rig = $rigField.GetValue($probe)
$durations = $rigType.GetField('durations', $instance).GetValue($rig)
$motions = [ordered]@{}
foreach ($clip in ($durations.Keys | Sort-Object)) {
    $motions[$clip] = @{ Clip=$clip; Mood=15; Air=$false }
}
foreach ($clip in 'Idle','Walk','Hover','Fly','Turn','TurnAir','FollowWandGround','FollowWandAir',
    'Drag','Land','InsightCharge','MoodMagicReady','RepressHold','RepressCry','DimStarHold','DimStarSurprise') {
    if ($motions.Contains($clip)) { $motions[$clip+'Poor'] = @{ Clip=$clip; Mood=5; Air=$false } }
}
foreach ($clip in 'BlowKiss','QuietTouch','HeartDance','LoveShot','ScatterStars','MoodMagicReady','DimStarHold','DimStarSurprise',
    'RepressHold','RepressCry','InsightCharge','InsightSalute','MagicRefusalShrug','MagicRefusalSad') {
    if ($motions.Contains($clip)) {
        $mood = if ($clip.StartsWith('DimStar') -or $clip -in 'MagicRefusalSad','QuietTouch') { 5 } else { 15 }
        $motions[$clip+'Air'] = @{ Clip=$clip; Mood=$mood; Air=$true }
    }
}
foreach ($clip in 'MoodMagicReady','InsightCharge','RepressHold','RepressCry') {
    if ($motions.Contains($clip)) { $motions[$clip+'AirPoor'] = @{ Clip=$clip; Mood=5; Air=$true } }
}
foreach ($clip in 'DimStarHold','DimStarSurprise','QuietTouch','MagicRefusalSad') {
    if ($motions.Contains($clip)) { $motions[$clip].Mood = 5 }
}
$motions['Kneeling'] = @{ Phase='Kneeling'; Duration=4.0 }
$motions['Transforming'] = @{ Phase='Transforming'; Duration=$petType.GetField('ChangeSeconds', $static).GetRawConstantValue() }
$motions['Recovering'] = @{ Phase='Recovering'; Duration=$artType.GetField('RecoverySeconds', $static).GetRawConstantValue() }
$insightCycle = $insightType.GetField('Cycle', $static).GetRawConstantValue()
$insightCount = $insightType.GetField('charts', $static).GetValue($null).Length
$motions['InsightChart'] = @{ Insight=$true; Duration=($insightCycle * $insightCount) }
$motions['Arrival'] = @{ Clip='Idle'; Mood=15; Curtain='Arrival'; Duration=$petType.GetField('ArrivalTime', $static).GetRawConstantValue() }
$motions['Departure'] = @{ Clip='Idle'; Mood=15; Curtain='Departure'; Duration=$petType.GetField('DepartureTime', $static).GetRawConstantValue() }
foreach ($face in 'Cheer', 'Surprise', 'Focus', 'Wistful') {
    $motions['Face'+$face] = @{ Clip='Idle'; Mood=15; Face=$face; Duration=2.0 }
}
foreach ($clip in 'Idle','Walk','Fly','Hover','Drag','Land','Repressed') {
    $motions['Serpent'+$clip] = @{ Phase='Serpent'; Clip=$clip; Duration=3.0 }
}
foreach ($gesture in 'Bite','Look','Tail','Ruffle','Paw','Yawn','WingLeap','Pounce','TailDisplay','Ray') {
    $duration = $serpentType.GetMethod('Duration', $static).Invoke($null, @($gesture))
    $motions['Serpent'+$gesture] = @{ Phase='Serpent'; Clip='Idle'; Gesture=$gesture; Duration=$duration }
}
$motions['LoveHate'].Duration = 56.8
foreach ($stage in @(
    @{Name='Chant'; Start=0.0; Duration=3.20},
    @{Name='ChargeOne'; Start=3.20; Duration=8.90},
    @{Name='ChargeTwo'; Start=12.10; Duration=10.40},
    @{Name='ChargeThree'; Start=22.50; Duration=12.10},
    @{Name='HeartPose'; Start=34.60; Duration=3.80},
    @{Name='Fire'; Start=38.40; Duration=8.40},
    @{Name='CatchBreath'; Start=46.80; Duration=10.0}
)) {
    $motions['LoveHate'+$stage.Name] = @{
        Clip='LoveHate'; Mood=22; Air=$false; Start=$stage.Start; Duration=$stage.Duration
    }
}
if ($Only) {
    foreach ($key in $Only) {
        if (!$motions.Contains($key)) { throw "Unknown animation: $key" }
    }
}
$outputRoot = [IO.Directory]::CreateDirectory($Output).FullName
$temp = [IO.Directory]::CreateDirectory((Join-Path ([IO.Path]::GetTempPath()) ('queen-frames-'+[Guid]::NewGuid()))).FullName
$manifest = [ordered]@{}
$updateFace = $artType.GetMethod('UpdateFace', $instance)
$bodyFrame = $artType.GetMethod('Frame', $instance)
$corrosionFrame = $artType.GetMethod('CorrosionFrame', $instance)
$lightSample = $lightType.GetMethod('Sample', $instance)
$rhythmSample = $lightType.GetMethod('SampleRhythm', $instance)
$castAnchor = $rigType.GetMethod('CastAnchor', $instance)
$castField = $rigType.GetField('LoveHate', $instance)
$castBegin = $castType.GetMethod('Begin', $instance)
$castAdvance = $castType.GetMethod('UpdateActor', $instance)
$setFacing = $rigType.GetMethod('SetFacing', $instance)
$serpentField = $artType.GetField('SerpentMotion', $instance)
$serpentUpdate = $serpentType.GetMethod('Update', $instance)
$serpentMuzzle = $artType.GetProperty('SerpentMuzzle', $instance)
$sealAt = $serpentType.GetField('SealAt', $static).GetRawConstantValue()
$durationField = $rigType.GetProperty('Duration', $instance)
$drawingTimeProperty = $rigType.GetProperty('DrawingTime', $instance)
$restingWandProperty = $rigType.GetProperty('OnRestingWand', $instance)
$shotOpacityProperty = $artType.GetProperty('ShotOpacity', $instance)
$shotTipProperty = $artType.GetProperty('ShotTip', $instance)
$wandPositionField = $rigType.GetField('WandPosition', $instance)
$wandAngleField = $rigType.GetField('WandAngle', $instance)
$speechHeadProperty = $rigType.GetProperty('SpeechHead', $instance)
$dimHandProperty = $rigType.GetProperty('DimStarHand', $instance)
$rootField = $rigType.GetField('Root', $instance)
$rootScaleField = $rigType.GetField('RootScale', $instance)
$shotType = $library.GetType('MagicGirlLove.LoveShot', $true)
$shotAt = $shotType.GetField('FireAt', $static).GetRawConstantValue()
$playFace = $artType.GetMethod('PlayFace', $instance)
$inkBounds = $artType.GetMethod('InkBounds', $instance)
$curtainSample = $curtainType.GetMethod('Sample', $instance)
$curtainEase = $curtainType.GetMethod('Ease', $static)
$insightSample = $insightType.GetMethod('Sample', $instance)

try {
    foreach ($key in $motions.Keys) {
        if ($Only -and $key -notin $Only) { continue }
        $motion = $motions[$key]
        $art = New-Renderer $artType
        $rig = $rigField.GetValue($art)
        $scene = [Windows.Controls.Grid]::new()
        $cast = $null
        $light = $null
        $curtain = $null
        $staffLight = $null
        $insight = $null
        $origin = $null
        $rayOrigin = $null
        $shotOrigin = $null
        $lastShotTip = $null
        $wandSamples = [Collections.Generic.List[object]]::new()
        $dimHandSamples = [Collections.Generic.List[object]]::new()
        if (!$motion.Insight) { [void]$scene.Children.Add($art) }
        if ($motion.Insight) {
            $insight = New-Renderer $insightType
            $insight.Width = 144
            $insight.Height = 144
            $insight.HorizontalAlignment = 'Left'
            $insight.VerticalAlignment = 'Top'
            $insight.Margin = [Windows.Thickness]::new(291, 90, 0, 0)
            [void]$scene.Children.Add($insight)
        } elseif ($motion.Phase) {
            $phase = [Enum]::Parse($phaseType, $motion.Phase)
            $serpent = $serpentField.GetValue($art)
            if ($motion.Phase -eq 'Recovering') {
                [void]$corrosionFrame.Invoke($art, @([Enum]::Parse($phaseType,'Serpent'), 0.0, [double]::PositiveInfinity, $zero))
            }
        } else {
            Set-Rig $rig $motion.Clip $motion.Mood ([bool]$motion.Air)
            if ($motion.Clip -in 'Turn','TurnAir') { [void]$setFacing.Invoke($rig, @(-1)) }
            if ($staffEffects.ContainsKey($motion.Clip)) {
                $staffLight = New-Renderer $staffEffects[$motion.Clip]
                $sampler = if ($motion.Clip -eq 'Cast') { 'SampleAt' } else { 'Sample' }
                $sampleStaff = $staffEffects[$motion.Clip].GetMethod($sampler, $instance)
                [void]$scene.Children.Add($staffLight)
            }
            if ($motion.Face) {
                [void]$playFace.Invoke($art, @([Enum]::Parse($faceType, $motion.Face), 0.0))
            }
            if ($motion.Curtain) {
                [void]$bodyFrame.Invoke($art, @(0.0, 0.0, 0.0))
                $bounds = $inkBounds.Invoke($art, @())
                $curtain = [Activator]::CreateInstance($curtainType, $instance, $null, @($bounds), $null)
                $art.OpacityMask = $curtainType.GetField('Mask', $instance).GetValue($curtain)
                $art.RenderTransform = $curtainType.GetField('Lift', $instance).GetValue($curtain)
                [void]$scene.Children.Add($curtain)
            }
            if ($motion.Clip -eq 'LoveHate') {
                $cast = $castField.GetValue($rig)
                [void]$castBegin.Invoke($cast, @($true))
            }
            if ($motion.Clip -in 'LoveShot','ScatterStars') {
                [void]$rigType.GetMethod('PrepareLoveShot', $instance).Invoke($rig, @())
            }
        }
        $duration = if ($motion.Duration) { [double]$motion.Duration } else { [double]$durationField.GetValue($rig, $null) }
        $frameCount = [Math]::Max(2, [int][Math]::Ceiling($duration * $FramesPerSecond))
        $frameSeconds = $duration / $frameCount
        if ($cast -or $motion.Clip -eq 'ArcanaRhythm' -or $motion.Gesture -eq 'Ray') {
            $light = New-Renderer $lightType
            [void]$scene.Children.Add($light)
            $origin = $castAnchor.Invoke($rig, @(1)) + $gutter
        }

        if ($motion.Start) {
            # Warm the renderer through preceding stages for the correct transition pose.
            for ($t = 0.0; $t -lt $motion.Start; $t += 1.0 / $FramesPerSecond) {
                [void]$castAdvance.Invoke($cast, @([double]$t))
                [void]$bodyFrame.Invoke($art, @([double]$t, 0.0, 0.0))
            }
        }
        for ($i = 0; $i -lt $frameCount; $i++) {
            $t = [double]$i * $frameSeconds
            if ($insight) {
                [void]$insightSample.Invoke($insight, @($t))
            } elseif ($motion.Phase) {
                if ($motion.Phase -eq 'Serpent') {
                    $clip = if ($motion.Clip -eq 'Repressed') { 'Idle' } else { $motion.Clip }
                    $grounded = $clip -notin 'Fly','Hover','Drag'
                    $heldLift = if ($clip -eq 'Drag') { 18.0 } else { 0.0 }
                    [void]$serpentUpdate.Invoke($serpent, @([double]$frameSeconds, $clip, $t,
                        $grounded, ($motion.Clip -eq 'Repressed'), $heldLift, 0.0, $motion.Gesture, $t))
                }
                [void]$corrosionFrame.Invoke($art, @($phase, $t, [double]::PositiveInfinity, $zero))
                if ($light -and $t -ge $sealAt) {
                    if ($null -eq $rayOrigin) {
                        $rayOrigin = $serpentMuzzle.GetValue($art, $null) + [Windows.Vector]::new(54, 12)
                    }
                    [void]$lightSample.Invoke($light, @($null, $t, $rayOrigin, 1, 1.0, 1.0))
                }
            } else {
                $clock = $t + [double]$motion.Start
                if ($cast) { [void]$castAdvance.Invoke($cast, @($clock)) }
                [void]$updateFace.Invoke($art, @($clock))
                $heldLift = if ($motion.Clip -eq 'Drag') { 18.0 } else { 0.0 }
                [void]$bodyFrame.Invoke($art, @($clock, $heldLift, 0.0))
                $drawingTime = $drawingTimeProperty.GetValue($rig, $null)
                $resting = $restingWandProperty.GetValue($rig, $null)
                if ($cast) {
                    $light.Visibility = if ($resting) { 'Collapsed' } else { 'Visible' }
                    if (!$resting) { [void]$lightSample.Invoke($light, @($cast, $drawingTime, $origin, 1, 1.0, 1.0)) }
                }
                if ($motion.Clip -eq 'ArcanaRhythm') {
                    [void]$rhythmSample.Invoke($light, @($rig, $drawingTime, [Windows.Point]::new(40,0),
                        $origin, 1, 1.0, 1.0, 0.0))
                }
                if ($motion.Clip -in 'LoveShot','ScatterStars') {
                    $tip = $shotTipProperty.GetValue($art, $null) + $gutter
                    if ($t -ge $shotAt -and $null -eq $shotOrigin -and $null -ne $lastShotTip) {
                        $shotOrigin = $lastShotTip + ($tip - $lastShotTip) * (($shotAt - ($t - $frameSeconds)) / $frameSeconds)
                    }
                    $lastShotTip = $tip
                }
                $root = $rootField.GetValue($rig)
                $scale = $rootScaleField.GetValue($rig)
                $wand = $wandPositionField.GetValue($rig)
                $angle = $wandAngleField.GetValue($rig)
                $staffCenter = [Windows.Point]::new($gutter.X + $root.X + $wand.X * $scale.X,
                    $root.Y + $wand.Y * $scale.Y - $heldLift)
                if ($staffLight) {
                    if ($motion.Clip -eq 'HeartDance') {
                        [void]$sampleStaff.Invoke($staffLight, @($staffCenter, $angle, $arena,
                            $rig, $drawingTime, 1.0, 1.0, [Windows.Point]::new(176,170)))
                    } else {
                        [void]$sampleStaff.Invoke($staffLight, @($staffCenter, $angle, $arena, $rig, $drawingTime, 1.0, 1.0))
                    }
                }
                $wandOpacity = if ($resting -or $motion.Clip -eq 'RepressHold') { 0.0 } else {
                    1.0 - $shotOpacityProperty.GetValue($art, $null)
                }
                if ($curtain) {
                    $leaving = $motion.Curtain -eq 'Departure'
                    $progress = if ($leaving) { 1.0 - $t/$duration } else { $t/$duration }
                    [void]$curtainSample.Invoke($curtain, @([double]$progress, $leaving))
                    $art.Opacity = $curtainEase.Invoke($null, @([double](($progress - .08)/.66)))
                    $wandOpacity = $curtainEase.Invoke($null, @([double](($progress - .27)/.55)))
                }
                $head = $speechHeadProperty.GetValue($rig, $null)
                $wandSamples.Add([ordered]@{
                    t=[Math]::Round($t, 4)
                    x=[Math]::Round($staffCenter.X, 3)
                    y=[Math]::Round($staffCenter.Y, 3)
                    angle=[Math]::Round($angle * 180.0 / [Math]::PI, 3)
                    opacity=[Math]::Round($wandOpacity, 4)
                    headX=[Math]::Round($gutter.X + $head.X, 3)
                    headY=[Math]::Round($head.Y - $heldLift, 3)
                })
                if ($motion.Clip -eq 'DimStarHold') {
                    $hand = Export-Point ($dimHandProperty.GetValue($rig, $null) + $gutter)
                    $hand.t = [Math]::Round($t, 4)
                    $dimHandSamples.Add($hand)
                }
            }
            Save-Frame $scene (Join-Path $temp ('{0:D5}.png' -f $i))
        }
        $name = $key + '.webp'
        $file = Join-Path $outputRoot $name
        $rate = '{0}/{1}' -f ($frameCount * 1000), [int][Math]::Round(1000 * $duration)
        $arguments = @('-hide_banner','-loglevel','error','-y','-framerate',$rate,
            '-i',(Join-Path $temp '%05d.png'),'-frames:v',$frameCount,'-an','-threads','2',
            '-c:v','libwebp_anim','-pix_fmt','yuva420p','-quality','88','-compression_level','4','-loop','0',$file)
        & $encoder @arguments
        if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $file)) { throw "Could not encode $key" }
        Assert-AnimatedWebP $file
        $manifest[$key] = [ordered]@{ file=$name; duration=$duration }
        if ($wandSamples.Count) { $manifest[$key].wand = $wandSamples.ToArray() }
        if ($dimHandSamples.Count) { $manifest[$key].dimHand = $dimHandSamples.ToArray() }
        if ($null -ne $rayOrigin) { $origin = $rayOrigin }
        if ($null -ne $origin) { $manifest[$key].castOrigin = Export-Point $origin }
        if ($null -ne $shotOrigin) { $manifest[$key].shotOrigin = Export-Point $shotOrigin }
        Write-Host ("Exported {0}: {1} frames, {2:N2}s, {3:N1} KiB" -f $key, $frameCount, $duration, ((Get-Item -LiteralPath $file).Length / 1KB))
    }
    $json = ($manifest | ConvertTo-Json -Depth 4) + [Environment]::NewLine
    [IO.File]::WriteAllText((Join-Path $outputRoot 'motions.json'), $json, [Text.UTF8Encoding]::new($false))
} finally {
    foreach ($png in [IO.Directory]::EnumerateFiles($temp)) { [IO.File]::Delete($png) }
    [IO.Directory]::Delete($temp)
}
