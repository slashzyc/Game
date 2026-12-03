param(
 [Parameter(Mandatory=$true)][ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9_-]{0,63}$')][string]$Stage,
 [string]$BuildRoot='D:\UNITY\SecondPersonUnity\Builds\Windows',
 [string]$EvidenceRoot='D:\UNITY\SecondPersonUnity\Evidence\NativeWindows'
)
$ErrorActionPreference='Stop'
$BuildRoot=[IO.Path]::GetFullPath($BuildRoot)
$EvidenceRoot=[IO.Path]::GetFullPath($EvidenceRoot)
foreach($p in @($BuildRoot,$EvidenceRoot)){if(!$p.StartsWith('D:\UNITY\',[StringComparison]::OrdinalIgnoreCase)){throw 'Expected a path inside D:\UNITY.'}}
if(!(Test-Path -LiteralPath (Join-Path $BuildRoot 'SecondPerson.exe'))){throw 'The Windows build is not present at BuildRoot.'}
$save=Join-Path $BuildRoot 'UserData\Saves\chapter1-checkpoint.json'
if(!(Test-Path -LiteralPath $save)){throw 'No player checkpoint. Use the normal game Save Checkpoint button before capturing.'}
$target=Join-Path $EvidenceRoot $Stage
if(Test-Path -LiteralPath $target){throw 'Stage already exists; use a new stage name to preserve evidence.'}
$hashBefore=(Get-FileHash -LiteralPath $save -Algorithm SHA256).Hash
$text=Get-Content -LiteralPath $save -Raw
$data=$text|ConvertFrom-Json
if($data.SceneId -ne 'chapter1_signing' -or $data.FileVersion -ne 2){throw 'Expected the complete chapter checkpoint.'}
New-Item -ItemType Directory -Path $target -Force|Out-Null
$copy=Join-Path $target 'checkpoint.json'
Copy-Item -LiteralPath $save -Destination $copy
$hashAfter=(Get-FileHash -LiteralPath $save -Algorithm SHA256).Hash
$copyHash=(Get-FileHash -LiteralPath $copy -Algorithm SHA256).Hash
if($hashBefore -ne $hashAfter -or $copyHash -ne $hashBefore){throw 'Checkpoint changed while reading; keep this failed stage and recapture while paused under a new name.'}
$result=[ordered]@{
 stage=$Stage;capturedUtc=[DateTime]::UtcNow.ToString('O');scope='Passive filesystem read/copy after normal game Save. No game/Editor/UI writes.'
 source=$save;sourceWriteUtc=(Get-Item -LiteralPath $save).LastWriteTimeUtc.ToString('O');sourceSha256=$hashBefore;copy=$copy
 position=$data.PlayerPosition;playerYaw=$data.PlayerYaw;cameraYaw=$data.CameraYaw;cameraPitch=$data.CameraPitch;openingComplete=$data.OpeningComplete
 room=$data.State.SafeRoom;timeSlots=$data.State.TimeSlots;samples=$data.State.Samples;outcome=$data.State.Outcome
 reportRevision=$data.State.ReportRevision;submittedRevision=$data.State.SubmittedReportRevision;eventCount=@($data.State.Events).Count;evidence=@($data.State.Evidence)
}
$result|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $target 'snapshot.json') -Encoding utf8
$result|ConvertTo-Json -Depth 8
