param(
 [Parameter(Mandatory=$true)][string]$Before,
 [Parameter(Mandatory=$true)][string]$After,
 [ValidateSet('W','A','S','D','None')][string]$Key='None',
 [string]$OutputPath
)
$ErrorActionPreference='Stop'
$b=Get-Content -Raw -LiteralPath $Before|ConvertFrom-Json
$a=Get-Content -Raw -LiteralPath $After|ConvertFrom-Json
$dx=[double]$a.position.x-[double]$b.position.x;$dz=[double]$a.position.z-[double]$b.position.z
$yaw=[double]$b.cameraYaw*[Math]::PI/180
$forward=$dx*[Math]::Sin($yaw)+$dz*[Math]::Cos($yaw)
$right=$dx*[Math]::Cos($yaw)-$dz*[Math]::Sin($yaw)
$yawChange=([double]$a.cameraYaw-[double]$b.cameraYaw+540)%360-180
$along=switch($Key){'W'{$forward};'S'{-$forward};'D'{$right};'A'{-$right};default{$null}}
$result=[ordered]@{
 before=$Before;after=$After;key=$Key;beforeHash=$b.sourceSha256;afterHash=$a.sourceSha256
 delta=[ordered]@{x=$dx;z=$dz;planarMetres=[Math]::Sqrt($dx*$dx+$dz*$dz);cameraForwardMetres=$forward;cameraRightMetres=$right;alongRequestedKeyMetres=$along}
 cameraYawChangeDegrees=$yawChange;positionUnchanged=([Math]::Sqrt($dx*$dx+$dz*$dz) -lt .0001)
 directionConsistent=($Key -ne 'None' -and [Math]::Abs($yawChange) -lt 2 -and $along -gt .0001)
 resourcesUnchanged=($a.timeSlots -eq $b.timeSlots -and $a.samples -eq $b.samples)
 reportRevisionsUnchanged=($a.reportRevision -eq $b.reportRevision -and $a.submittedRevision -eq $b.submittedRevision)
 scope='Checkpoint delta only. Native input provenance requires recorded sky/user actions between these saves. No hold duration, live speed, or full-route proof is inferred.'
}
if($OutputPath){$full=[IO.Path]::GetFullPath($OutputPath);if(!$full.StartsWith('D:\UNITY\',[StringComparison]::OrdinalIgnoreCase)){throw 'Output must remain in D:\UNITY.'};if(Test-Path -LiteralPath $full){throw 'Output already exists; preserve earlier evidence.'};$result|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $full -Encoding utf8}
$result|ConvertTo-Json -Depth 8
