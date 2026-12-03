param(
 [Parameter(Mandatory=$true)][string]$BuildRoot,
 [Parameter(Mandatory=$true)][ValidatePattern('^acceptance-[A-Za-z0-9_-]{1,50}$')][string]$Profile,
 [string]$Mode='',
 [switch]$Latest
)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$build=[IO.Path]::GetFullPath($BuildRoot).TrimEnd('\')
$allowed=[IO.Path]::GetFullPath((Join-Path $projectRoot 'Builds\ReviewRelease')).TrimEnd('\')+'\'
if(!$build.StartsWith($allowed,[StringComparison]::OrdinalIgnoreCase)){throw 'Expected this project ReviewRelease build.'}
$root=Join-Path $build ('Evidence\Acceptance\'+$Profile)
if(!(Test-Path -LiteralPath $root -PathType Container)){[PSCustomObject]@{status='not_started';profile=$Profile;path=$root}|ConvertTo-Json;return}
$runs=@(Get-ChildItem -LiteralPath $root -Directory | Where-Object {$_.Name -ne 'Resume' -and ([string]::IsNullOrEmpty($Mode) -or $_.Name.EndsWith('-'+$Mode,[StringComparison]::Ordinal))} | Sort-Object Name)
if($Latest -and $runs.Count -gt 0){$runs=@($runs[-1])}
$results=@(foreach($run in $runs){
 $hostPath=Join-Path $run.FullName 'acceptance-summary.json'
 $stagePath=Join-Path $run.FullName 'settings-recovery-result.json'
 if(!(Test-Path -LiteralPath $stagePath)){$stagePath=Join-Path $run.FullName 'result.json'}
 if(!(Test-Path -LiteralPath $stagePath)){$stagePath=Join-Path $run.FullName 'visual-result.json'}
 $hostResult=$null;$stage=$null
 try{if(Test-Path -LiteralPath $hostPath){$hostResult=Get-Content -LiteralPath $hostPath -Raw|ConvertFrom-Json}}catch{ }
 try{if(Test-Path -LiteralPath $stagePath){$stage=Get-Content -LiteralPath $stagePath -Raw|ConvertFrom-Json}}catch{ }
 $failure=if($stage.failure){[string]$stage.failure}elseif($hostResult.failure){[string]$hostResult.failure}else{$null}
 if($failure -and $failure.Length -gt 1800){$failure=$failure.Substring(0,1800)+' [truncated; see full result file]'}
 $stageStatus=if($stage.status){$stage.status}elseif($stage.result){$stage.result}else{'pending'}
 $shots=@(Get-ChildItem -LiteralPath $run.FullName -File -Filter '*.png')
 $sections=@($stage.actions | Where-Object assertion | Group-Object assertion | ForEach-Object{[PSCustomObject]@{check=$_.Name;count=$_.Count}})
 [PSCustomObject]@{
  run=$run.Name
  hostStatus=$(if($hostResult.status){$hostResult.status}else{'pending'})
  stageStatus=$stageStatus
  failure=$failure
  processId=$stage.after.processId
  completedUtc=$stage.completedUtc
  actionCount=@($stage.actions).Count
  screenshotCount=$shots.Count
  lastScreenshots=@($shots|Sort-Object Name|Select-Object -Last 3 -ExpandProperty FullName)
  sections=$sections
  protectedUserFilesChanged=$hostResult.protectedUserFiles.integrityViolation
  resultPath=$(if(Test-Path -LiteralPath $stagePath){$stagePath}else{$hostPath})
 }
})
ConvertTo-Json -InputObject $results -Depth 6