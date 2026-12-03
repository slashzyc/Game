param([Parameter(Mandatory=$true)][string]$InputDirectory,[Parameter(Mandatory=$true)][string]$OutputPath)
$ErrorActionPreference='Stop'
function Distance($a,$b){[Math]::Sqrt([Math]::Pow([double]$a.x-[double]$b.x,2)+[Math]::Pow([double]$a.z-[double]$b.z,2))}
$rows=@(Get-ChildItem -LiteralPath $InputDirectory -File -Filter '*.json' | Sort-Object Name | ForEach-Object {
 $file=$_
 $raw=Get-Content -Raw -LiteralPath $file.FullName | ConvertFrom-Json
 $result=if($null -ne $raw.result){$raw.result}else{$raw}
 if($null -eq $result.samples -or @($result.samples).Count -eq 0){return}
 $samples=@($result.samples);$arguments=$result.arguments|ConvertFrom-Json
 $speeds=@($samples | ForEach-Object {[double]$_.actualSpeed})
 $distance=0.0;$framesSkipped=0
 for($i=1;$i -lt $samples.Count;$i++){$distance+=Distance $samples[$i-1].position $samples[$i].position;$framesSkipped+=[Math]::Max(0,[int]$samples[$i].frame-[int]$samples[$i-1].frame-1)}
 $steps=@($result.footsteps);$intervals=@();$stepDistances=@()
 for($i=1;$i -lt $steps.Count;$i++){$intervals+=([double]$steps[$i].time-[double]$steps[$i-1].time);$stepDistances+=(Distance $steps[$i-1].position $steps[$i].position)}
 $meanInterval=if($intervals.Count){($intervals|Measure-Object -Average).Average}else{$null}
 $animationErrors=@($samples|ForEach-Object {[Math]::Abs([double]$_.animationSpeed-[double]$_.actualSpeed)})
 [pscustomobject]@{
  file=$file.FullName;operation=$result.operation;arguments=$arguments;outcome=$result.outcome
  sampleCount=$samples.Count;frameStart=$samples[0].frame;frameEnd=$samples[-1].frame;unobservedIntermediateFrames=$framesSkipped
  observedSeconds=[double]$samples[-1].time-[double]$samples[0].time
  startPhase=$result.before.sample.phase;endPhase=$result.after.sample.phase
  startPosition=$result.before.sample.position;endPosition=$result.after.sample.position
  netPlanarDisplacementMetres=(Distance $result.before.sample.position $result.after.sample.position)
  sampledPlanarPathMetres=$distance;maxSpeed=($speeds|Measure-Object -Maximum).Maximum;finalSpeed=$result.after.sample.actualSpeed
  maxAnimationParameterDifference=($animationErrors|Measure-Object -Maximum).Maximum
  footstepCount=$steps.Count;footstepIntervalsSeconds=$intervals;footstepChordDistancesMetres=$stepDistances
  observedStepCadencePerMinute=if($meanInterval -gt 0){60/$meanInterval}else{$null}
  groundedSamples=@($samples|Where-Object grounded).Count;cameraObstructedSamples=@($samples|Where-Object cameraObstructed).Count
  minCameraDistance=($samples.cameraDistance|Measure-Object -Minimum).Minimum
  maxAbsoluteTurnRate=(@($samples|ForEach-Object {[Math]::Abs([double]$_.turnRate)})|Measure-Object -Maximum).Maximum
 }
})
[ordered]@{checkedAtUtc=[DateTime]::UtcNow.ToString('O');inputDirectory=$InputDirectory;scope='Postprocessing recorded normal game frames. No Editor or gameplay writes. Metrics are observations, not automatic pass assertions. Path and footstep chord distances underestimate curved paths. Animation parameter error includes intentional damping; foot sliding requires raw bone traces or visual review.';runs=$rows}|ConvertTo-Json -Depth 12|Set-Content -LiteralPath $OutputPath -Encoding UTF8
Write-Output $OutputPath
