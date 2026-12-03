[CmdletBinding()]
param(
 [Parameter(Mandatory=$true)][ValidateSet('snapshot','key','hold','mouse-delta','scroll','click-label','click-point','drag','pointer-sequence','navigate-point','wait')][string]$Operation,
 [string]$Arguments='{}',
 [string]$EvidenceName=''
)
$ErrorActionPreference='Stop'
$project='D:\UNITY\SecondPersonUnity'
$cli='D:\UNITY\Tools\UnityCLI\unity-d.ps1'
$null=$Arguments|ConvertFrom-Json
$payload=ConvertTo-Json -InputObject @($Operation,$Arguments) -Compress
$name=if($EvidenceName){$EvidenceName -replace '[^A-Za-z0-9_-]','_'}else{(Get-Date -Format 'yyyyMMdd-HHmmss-fff')+'-'+$Operation}
$folder=Join-Path $project 'Evidence\Locomotion\Input';New-Item -ItemType Directory -Force -Path $folder|Out-Null
$file=Join-Path $folder ($name+'.json')
$result=& $cli command script run --project-path $project --format json --result-only -- --file 'Tools/Locomotion/ChapterInputDriver.cs' --entry 'ChapterInputDriver.Run' --args $payload --timeout 40
$code=$LASTEXITCODE
$result|Set-Content -LiteralPath $file -Encoding utf8
if($code -ne 0){throw "Unity input command failed ($code). Evidence: $file"}
$parsed=$result|ConvertFrom-Json
[pscustomobject]@{evidence=$file;operation=$Operation;outcome=$parsed.result.outcome;sampleCount=@($parsed.result.samples).Count;phase=$parsed.result.after.sample.phase;position=$parsed.result.after.sample.position;footsteps=@($parsed.result.footsteps).Count;diagnostics=$parsed.diagnostics}|ConvertTo-Json -Depth 6
