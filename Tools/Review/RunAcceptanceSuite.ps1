param(
 [Parameter(Mandatory=$true)][string]$BuildRoot,
 [Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9][A-Za-z0-9_-]{0,27}$')][string]$RunId,
 [string[]]$Modes=@('Motion','Quality','ScifiC','ScifiOffice','ScifiA','ScifiB','CPrepare','CResumeVerify'),
 [ValidateRange(30,7200)][int]$TimeoutSeconds=1900
)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$build=[IO.Path]::GetFullPath($BuildRoot).TrimEnd('\')
$allowed=[IO.Path]::GetFullPath((Join-Path $projectRoot 'Builds\ReviewRelease')).TrimEnd('\')+'\'
if(!$build.StartsWith($allowed,[StringComparison]::OrdinalIgnoreCase)){throw 'Suite build must be in this project Builds/ReviewRelease directory.'}
$known=@('ScifiOffice','ScifiA','ScifiB','ScifiC','Quality','Office','Motion','A','B','CPrepare','CFinish','CResumeVerify','SettingsPrepare','SettingsFinish','SettingsVerifyOn','SettingsFault','RecoveryPrepare','RecoveryFinish')
if($null -eq $Modes -or $Modes.Count -eq 0){throw 'Select at least one acceptance mode.'}
$selected=@(foreach($mode in $Modes){
 $match=@($known|Where-Object {$_ -ieq $mode})
 if($match.Count -ne 1){throw ('Unsupported suite mode: '+$mode)}
 $match[0]
})
if(@($selected|Group-Object|Where-Object Count -gt 1).Count -gt 0){throw 'Each mode may appear only once in a suite.'}
$dependencies=@{CFinish='CPrepare';CResumeVerify='CPrepare';SettingsFinish='SettingsPrepare';SettingsVerifyOn='SettingsFinish';RecoveryFinish='RecoveryPrepare'}
$seenModes=@{}
foreach($mode in $selected){
 if($dependencies.ContainsKey($mode) -and !$seenModes.ContainsKey($dependencies[$mode])){throw ($mode+' requires '+$dependencies[$mode]+' earlier in this suite.')}
 $seenModes[$mode]=$true
}
function ProfileFor([string]$Mode) {
 $suffix=switch($Mode){
  'CPrepare' {'c'} 'CFinish' {'c'} 'CResumeVerify' {'c'}
  'SettingsPrepare' {'settings'} 'SettingsFinish' {'settings'} 'SettingsVerifyOn' {'settings'}
  'SettingsFault' {'settingsfault'}
  'RecoveryPrepare' {'recovery'} 'RecoveryFinish' {'recovery'}
  default {$Mode.ToLowerInvariant()}
 }
 return 'acceptance-'+$RunId+'-'+$suffix
}
function FileHash([string]$Path) {
 if(!(Test-Path -LiteralPath $Path -PathType Leaf)){throw ('Required file is missing: '+$Path)}
 return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
}
$exe=Join-Path $build 'SecondPerson.exe'
$dll=Join-Path $build 'SecondPerson_Data\Managed\Assembly-CSharp.dll'
$buildReport=Get-Content -LiteralPath (Join-Path $build 'review-build.json') -Raw|ConvertFrom-Json
if($buildReport.result -ne 'Succeeded' -or $buildReport.errors -ne 0){throw 'A successful Windows build is required.'}
$expectedHash=FileHash $dll
$null=FileHash $exe
$launcher=Join-Path $PSScriptRoot 'StartAcceptance.ps1'
$installer=Join-Path $PSScriptRoot 'InstallRecoveryFixture.ps1'
$null=FileHash $launcher
$null=FileHash $installer
$evidence=Join-Path $build 'Evidence'
$reportPath=Join-Path $evidence ('suite-'+$RunId+'.json')
if(Test-Path -LiteralPath $reportPath){throw 'This suite RunId already has a report. Use a new RunId; previous evidence is preserved.'}
# A fresh RunId prevents cached profiles or stale Resume manifests from supplying a false pass.
foreach($profile in @($selected|ForEach-Object {ProfileFor $_}|Select-Object -Unique)){
 foreach($existing in @((Join-Path $build ('UserData\Saves\Profiles\'+$profile)),(Join-Path $build ('UserData\Settings\Profiles\'+$profile+'.json')),(Join-Path $build ('Evidence\Acceptance\'+$profile)))){
  if(Test-Path -LiteralPath $existing){throw ('Use a fresh RunId; a selected test profile already exists: '+$existing)}
 }
}
function RequireBuildStopped {
 foreach($running in @(Get-Process -Name 'SecondPerson' -ErrorAction SilentlyContinue)){
  if([string]::IsNullOrWhiteSpace($running.Path)){throw 'Cannot identify a running SecondPerson executable. No new game launched.'}
  if([string]::Equals([IO.Path]::GetFullPath($running.Path),$exe,[StringComparison]::OrdinalIgnoreCase)){throw ('The chosen build is already running in PID '+$running.Id+'. No new game launched.')}
 }
}
RequireBuildStopped
New-Item -ItemType Directory -Path $evidence -Force|Out-Null
$stages=[Collections.Generic.List[object]]::new()
$processIds=[Collections.Generic.HashSet[int]]::new()
$passed=@{}
$suite=[ordered]@{runId=$RunId;build=$build;assemblySha256=$expectedHash;startedUtc=[DateTime]::UtcNow.ToString('O');completedUtc=$null;status='running';modes=$selected;stages=$stages;failure=$null;scope='Sequential Windows Player engine-virtual input. One unchanged DLL, fresh acceptance profiles, real process exits/restarts. Does not certify physical/native keyboard input.'}
function WriteSuite {
 $temporary=$reportPath+'.pending'
 [IO.File]::WriteAllText($temporary,($suite|ConvertTo-Json -Depth 7),[Text.UTF8Encoding]::new($false))
 if(Test-Path -LiteralPath $reportPath){[IO.File]::Replace($temporary,$reportPath,$reportPath+'.previous')}
 else{[IO.File]::Move($temporary,$reportPath)}
}
WriteSuite
$current=$null
try {
 foreach($mode in $selected){
  $profile=ProfileFor $mode
  $current=[ordered]@{mode=$mode;profile=$profile;status='starting';startedUtc=[DateTime]::UtcNow.ToString('O');completedUtc=$null;processId=$null;exitCode=$null;processExitObserved=$false;launchLog=$null;summary=$null;screenshotCount=0;fixtureInstall=$null;failure=$null}
  $stages.Add($current)
  WriteSuite
  if((FileHash $dll) -ne $expectedHash){throw 'The build DLL changed during the suite.'}
  RequireBuildStopped
  if($mode -eq 'RecoveryFinish'){
   if(!$passed.ContainsKey('RecoveryPrepare')){throw 'RecoveryPrepare has not passed in this suite.'}
   $installText=@(& $installer -BuildRoot $build -Profile $profile -Install)-join [Environment]::NewLine
   $installed=$installText|ConvertFrom-Json
   if($installed.status -notin @('installed_exact_isolated_fixture','already_installed_exact_fixture')){throw 'Recovery fixture installer did not report success.'}
   $current.fixtureInstall=$installed.evidence
   WriteSuite
  }
  $profileEvidence=Join-Path $build ('Evidence\Acceptance\'+$profile)
  $before=@(if(Test-Path -LiteralPath $profileEvidence){Get-ChildItem -LiteralPath $profileEvidence -Directory|Select-Object -ExpandProperty FullName})
  $launchArgs=@{BuildRoot=$build;Mode=$mode;Profile=$profile}
  # Preserve saved display preferences across Settings/C/Recovery restart stages.
  if($mode -in @('ScifiOffice','ScifiA','ScifiB','ScifiC','Quality','Office','Motion','A','B','CPrepare','RecoveryPrepare')){$launchArgs.Width=1280;$launchArgs.Height=720}
  Write-Host ('['+$mode+'] starting '+$profile)
  $identityText=@(& $launcher @launchArgs)-join [Environment]::NewLine
  $identity=$identityText|ConvertFrom-Json
  $newPid=[int]$identity.pid
  $current.processId=$newPid
  $current.launchLog=$identity.log
  $current.status='running'
  WriteSuite
  if($newPid -le 0 -or !$processIds.Add($newPid)){throw 'Launcher did not return a distinct new process ID.'}
  if($identity.mode -ne $mode -or $identity.profile -ne $profile -or $identity.assemblySha256 -ne $expectedHash -or ![string]::Equals([IO.Path]::GetFullPath($identity.exe),$exe,[StringComparison]::OrdinalIgnoreCase)){throw 'Launcher identity does not match the suite mode/profile/build.'}
  $process=Get-Process -Id $newPid -ErrorAction SilentlyContinue
  if($null -ne $process){
   try {
    $null=$process.Handle
    $watch=[Diagnostics.Stopwatch]::StartNew()
    $lastHeartbeat=0
    while(!$process.WaitForExit(1000)){
     if($watch.Elapsed.TotalSeconds -gt $TimeoutSeconds){throw ('Timed out waiting for PID '+$newPid+'. It was left running for inspection; suite stopped.')}
     if($watch.Elapsed.TotalSeconds-$lastHeartbeat -ge 30){$lastHeartbeat=$watch.Elapsed.TotalSeconds;Write-Host ('['+$mode+'] PID '+$newPid+' running '+[int]$lastHeartbeat+'s')}
    }
    $process.Refresh()
    $current.exitCode=$process.ExitCode
   } finally {$process.Dispose()}
  }
  RequireBuildStopped
  $current.processExitObserved=$true
  if((FileHash $dll) -ne $expectedHash){throw 'The build DLL changed while the Player was running.'}
  $newRuns=@(if(Test-Path -LiteralPath $profileEvidence){Get-ChildItem -LiteralPath $profileEvidence -Directory|Where-Object {$_.FullName -notin $before -and $_.Name.EndsWith('-'+$mode,[StringComparison]::Ordinal)}})
  if($newRuns.Count -ne 1){throw ('Expected one new '+$mode+' evidence directory; found '+$newRuns.Count)}
  $summaryPath=Join-Path $newRuns[0].FullName 'acceptance-summary.json'
  $current.summary=$summaryPath
  if(!(Test-Path -LiteralPath $summaryPath -PathType Leaf)){throw ('Player exited without its new summary: '+$summaryPath)}
  $summary=Get-Content -LiteralPath $summaryPath -Raw|ConvertFrom-Json
  if($summary.route -ne $mode -or $summary.saveProfile -ne $profile -or $summary.settingsProfile -ne $profile -or $summary.buildAssemblySha256 -ne $expectedHash){throw 'New summary has the wrong mode, profiles or build identity.'}
  if([DateTimeOffset]::Parse($summary.utc) -lt [DateTimeOffset]::Parse($identity.utc).AddSeconds(-1)){throw 'Summary predates this process launch.'}
  if($summary.status -ne 'passed_engine_virtual_input' -or $summary.failure){throw ('Acceptance failed: '+$summary.status+'; '+$summary.failure)}
  if($null -ne $current.exitCode -and $current.exitCode -ne 0){throw ('Player exited with code '+$current.exitCode+' despite a passing summary for '+$mode)}
  if(!$summary.devicesRestored -or !$summary.protectedUserFiles.protectedSnapshotTaken -or $summary.protectedUserFiles.integrityViolation){throw 'Summary does not prove test-device cleanup and protected-user-file integrity.'}
  $current.screenshotCount=@(Get-ChildItem -LiteralPath $newRuns[0].FullName -File -Filter '*.png').Count
  $current.status='passed_engine_virtual_input'
  $current.completedUtc=[DateTime]::UtcNow.ToString('O')
  $passed[$mode]=$true
  WriteSuite
  Write-Host ('['+$mode+'] PASS PID '+$newPid+' | '+$current.screenshotCount+' top-level screenshots')
 }
 $suite.status='passed_engine_virtual_input_suite'
 $suite.completedUtc=[DateTime]::UtcNow.ToString('O')
 WriteSuite
 [PSCustomObject]@{status=$suite.status;runId=$RunId;passed=$passed.Count;selected=$selected.Count;assemblySha256=$expectedHash;report=$reportPath}|ConvertTo-Json
}
catch {
 $message=$_.Exception.ToString()
 if($null -ne $current){$current.status='failed';$current.failure=$message;$current.completedUtc=[DateTime]::UtcNow.ToString('O')}
 $suite.status='failed';$suite.failure=$message;$suite.completedUtc=[DateTime]::UtcNow.ToString('O')
 WriteSuite
 Write-Host ('SUITE STOPPED: '+$_.Exception.Message)
 [PSCustomObject]@{status='failed';mode=$current.mode;processId=$current.processId;passed=$passed.Count;selected=$selected.Count;summary=$current.summary;report=$reportPath}|ConvertTo-Json
 throw
}
