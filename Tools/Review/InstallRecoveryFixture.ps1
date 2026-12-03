param(
 [Parameter(Mandatory=$true)][string]$BuildRoot,
 [Parameter(Mandatory=$true)][ValidatePattern('^acceptance-[A-Za-z0-9_-]{1,50}$')][string]$Profile,
 [switch]$Install
)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$build=[IO.Path]::GetFullPath($BuildRoot).TrimEnd('\')
$allowed=[IO.Path]::GetFullPath((Join-Path $projectRoot 'Builds\ReviewRelease')).TrimEnd('\')+'\'
if(!$build.StartsWith($allowed,[StringComparison]::OrdinalIgnoreCase)){throw 'Build must be in this project Builds/ReviewRelease directory.'}
function Fingerprint([string]$Path) {
 if(!(Test-Path -LiteralPath $Path -PathType Leaf)){return 'absent'}
 return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
}
function SamePath([string]$Actual,[string]$Expected) {
 if([string]::IsNullOrWhiteSpace($Actual)){throw 'Manifest has an empty path.'}
 if(![string]::Equals([IO.Path]::GetFullPath($Actual),[IO.Path]::GetFullPath($Expected),[StringComparison]::OrdinalIgnoreCase)){throw ('Manifest path mismatch: '+$Actual)}
}
function BelowBuild([string]$Path) {
 $full=[IO.Path]::GetFullPath($Path)
 if(!$full.StartsWith($build+'\',[StringComparison]::OrdinalIgnoreCase)){throw ('File escaped the chosen build: '+$full)}
 # Do not follow a junction/symbolic link while installing a corruption sample.
 $node=Get-Item -LiteralPath $full -Force
 while($null -ne $node -and $node.FullName.Length -ge $build.Length) {
  if(($node.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw ('Reparse point is not allowed in fixture paths: '+$node.FullName)}
  $node=if($node -is [IO.FileInfo]){$node.Directory}else{$node.Parent}
 }
}
function RequireHash([string]$Path,[string]$Expected) {
 if($Expected -notmatch '^[A-Fa-f0-9]{64}$' -or (Fingerprint $Path) -ne $Expected){throw ('Hash mismatch; nothing will be installed: '+$Path)}
}
$profileRoot=Join-Path $build ('UserData\Saves\Profiles\'+$Profile)
$evidenceRoot=Join-Path $build ('Evidence\Acceptance\'+$Profile)
$manifestPath=Join-Path $evidenceRoot 'Resume\recovery-manifest.json'
$manifest=Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if($manifest.saveProfile -ne $Profile -or $manifest.settingsProfile -ne $Profile){throw 'Manifest profiles do not equal the explicit isolated profile.'}
$primary=Join-Path $profileRoot 'chapter1-checkpoint.json'
$backup=$primary+'.backup'
$prefs=Join-Path $build ('UserData\Settings\Profiles\'+$Profile+'.json')
$exe=Join-Path $build 'SecondPerson.exe'
SamePath $manifest.primaryPath $primary
SamePath $manifest.backupPath $backup
$fixture=[IO.Path]::GetFullPath([string]$manifest.corruptFixturePath)
$preparedRun=Split-Path -Parent $fixture
if(!$preparedRun.StartsWith($evidenceRoot+'\',[StringComparison]::OrdinalIgnoreCase) -or (Split-Path -Leaf $preparedRun) -notmatch '^\d{8}-\d{6}-\d{3}-RecoveryPrepare$'){throw 'Fixture must be in this profile RecoveryPrepare evidence directory.'}
SamePath $fixture (Join-Path $preparedRun 'isolated-corrupt-primary-fixture.bin')
SamePath $manifest.originalPrimaryPath (Join-Path $preparedRun 'preserved-original-primary.json')
SamePath $manifest.originalBackupPath (Join-Path $preparedRun 'preserved-original-backup.json')
foreach($path in @($primary,$backup,$prefs,$manifestPath,$fixture,[string]$manifest.originalPrimaryPath,[string]$manifest.originalBackupPath)){BelowBuild $path}
$buildReport=Get-Content -LiteralPath (Join-Path $build 'review-build.json') -Raw | ConvertFrom-Json
if($buildReport.result -ne 'Succeeded' -or $buildReport.errors -ne 0){throw 'A successful unchanged Windows build is required.'}
$summary=Get-Content -LiteralPath (Join-Path $preparedRun 'acceptance-summary.json') -Raw | ConvertFrom-Json
$segment=Get-Content -LiteralPath (Join-Path $preparedRun 'settings-recovery-result.json') -Raw | ConvertFrom-Json
if($summary.route -ne 'RecoveryPrepare' -or $summary.status -ne 'passed_engine_virtual_input' -or $segment.status -ne 'passed_engine_virtual_input_segment' -or $summary.protectedUserFiles.integrityViolation){throw 'RecoveryPrepare did not complete successfully with protected user files intact.'}
function RequireProcessExited {
 $preparedProcess=Get-Process -Id ([int]$manifest.processId) -ErrorAction SilentlyContinue
 if($null -ne $preparedProcess){throw ('Prepared process ID is still present: '+$manifest.processId+'; wait for exit, or inspect PID reuse.')}
 foreach($running in @(Get-Process -Name 'SecondPerson' -ErrorAction SilentlyContinue)) {
  $runningPath=$running.Path
  if([string]::IsNullOrWhiteSpace($runningPath)){throw 'Cannot verify a running SecondPerson executable path; fixture left unchanged.'}
  if([string]::Equals([IO.Path]::GetFullPath($runningPath),$exe,[StringComparison]::OrdinalIgnoreCase)){throw ('This build is still running in process '+$running.Id+'; fixture left unchanged.')}
 }
}
function VerifySources {
 RequireHash (Join-Path $build 'SecondPerson_Data\Managed\Assembly-CSharp.dll') ([string]$manifest.buildAssemblySha256)
 RequireHash ([string]$manifest.originalPrimaryPath) ([string]$manifest.originalPrimarySha256)
 RequireHash ([string]$manifest.originalBackupPath) ([string]$manifest.backupSha256)
 RequireHash $backup ([string]$manifest.backupSha256)
 RequireHash $fixture ([string]$manifest.corruptFixtureSha256)
 RequireHash $prefs ([string]$manifest.settingsSha256)
 $current=Fingerprint $primary
 if($current -ne $manifest.originalPrimarySha256 -and $current -ne $manifest.corruptFixtureSha256){throw 'Current isolated primary is neither the preserved original nor the exact installed fixture.'}
}
RequireProcessExited
VerifySources
$ordinary=@(
 (Join-Path $build 'UserData\Saves\chapter1-checkpoint.json'),
 (Join-Path $build 'UserData\Saves\chapter1-checkpoint.json.backup'),
 (Join-Path $build 'UserData\Settings\preferences.json'),
 (Join-Path $build 'UserData\Settings\preferences.json.backup')
)
$protectedBefore=@{}
foreach($path in $ordinary){$protectedBefore[$path]=Fingerprint $path}
if(!$Install){
 [PSCustomObject]@{status='validated_read_only';preparedProcessId=[int]$manifest.processId;primary=$primary;backup=$backup;fixture=$fixture;fixtureSha256=$manifest.corruptFixtureSha256;nextStep='Run this script with -Install only after the same-process checks pass; then start RecoveryFinish.'}|ConvertTo-Json
 return
}
RequireProcessExited
VerifySources
$replacementBackup=$null
$alreadyInstalled=(Fingerprint $primary) -eq $manifest.corruptFixtureSha256
if(!$alreadyInstalled){
 $temporary=Join-Path $profileRoot ('chapter1-checkpoint.json.acceptance-fixture-'+[Guid]::NewGuid().ToString('N')+'.pending')
 try {
  [IO.File]::WriteAllBytes($temporary,[IO.File]::ReadAllBytes($fixture))
  RequireProcessExited
  VerifySources
  $replacementBackup=Join-Path $preparedRun ('fixture-replaced-primary-'+[Guid]::NewGuid().ToString('N')+'.json')
  [IO.File]::Replace($temporary,$primary,$replacementBackup)
  RequireHash $replacementBackup ([string]$manifest.originalPrimarySha256)
 } finally {
  # Delete only the unique temporary file created by this invocation.
  if(Test-Path -LiteralPath $temporary -PathType Leaf){[IO.File]::Delete($temporary)}
 }
}
RequireHash $primary ([string]$manifest.corruptFixtureSha256)
RequireHash $backup ([string]$manifest.backupSha256)
$protectedAfter=@{}
foreach($path in $ordinary){
 $protectedAfter[$path]=Fingerprint $path
 if($protectedAfter[$path] -ne $protectedBefore[$path]){throw ('Protected ordinary-user file changed unexpectedly: '+$path)}
}
$evidence=Join-Path $preparedRun ('fixture-install-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')+'.json')
$result=[ordered]@{
 status=$(if($alreadyInstalled){'already_installed_exact_fixture'}else{'installed_exact_isolated_fixture'})
 utc=[DateTime]::UtcNow.ToString('O')
 build=$build
 profile=$Profile
 preparedProcessId=[int]$manifest.processId
 preparedProcessStartedUtc=$manifest.processStartedUtc
 primary=$primary
 primarySha256=Fingerprint $primary
 backup=$backup
 backupSha256=Fingerprint $backup
 installRetainedOriginal=$replacementBackup
 preservedOriginal=[string]$manifest.originalPrimaryPath
 preservedOriginalSha256=Fingerprint ([string]$manifest.originalPrimaryPath)
 manifest=$manifestPath
 protectedBefore=$protectedBefore
 protectedAfter=$protectedAfter
 scope='Post-exit corruption of this explicit acceptance- profile only. Not route-completion evidence.'
}
$result|ConvertTo-Json -Depth 5|Set-Content -LiteralPath $evidence -Encoding utf8
[PSCustomObject]@{status=$result.status;profile=$Profile;primary=$primary;fixtureSha256=$result.primarySha256;evidence=$evidence}|ConvertTo-Json
