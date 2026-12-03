#requires -Version 5.1
<#
Default: read-only validation. -Promote: stage public files and a verified ZIP,
copy existing Windows/UserData locally, back up the WHOLE old Windows directory,
swap, and verify. Failures attempt rollback. Nothing is deleted.
-PackageOnly validates the source and creates a NEW playable directory + ZIP;
it does not inspect, copy, move, or otherwise access old Windows/UserData.
No Unity/Git/upload/process launch or kill; no legacy BuildReport rewrite.
#>
[CmdletBinding()]
param(
 [string]$SourceRoot='D:\UNITY\SecondPersonUnity\Builds\ReviewRelease\review-20261203-r4',
 [string]$SuiteReport='',
 [switch]$Promote,
 [switch]$PackageOnly
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
if($Promote -and $PackageOnly){throw 'Choose -Promote or -PackageOnly, never both.'}
$allowedRoot='D:\UNITY'
$nl=[Environment]::NewLine
$requiredModes=@('Quality','Office','Motion','A','B','CPrepare','CFinish','SettingsPrepare','SettingsFinish','SettingsVerifyOn','SettingsFault','RecoveryPrepare','RecoveryFinish')
function Assert-SafePath([string]$Path) {
 if([string]::IsNullOrWhiteSpace($Path) -or $Path -notmatch '^[Dd]:[\\/]' -or $Path.Substring(2).Contains(':')){throw 'Only absolute ordinary D-drive paths are accepted.'}
 $full=[IO.Path]::GetFullPath($Path).TrimEnd('\')
 if($full -ine $allowedRoot -and !$full.StartsWith($allowedRoot+'\',[StringComparison]::OrdinalIgnoreCase)){throw ('Path is outside D:\UNITY: '+$full)}
 $cursor=$full
 while($cursor -and $cursor -ine 'D:') {
  if(Test-Path -LiteralPath $cursor){
   $item=Get-Item -LiteralPath $cursor -Force
   if(($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw ('Reparse point/junction forbidden: '+$cursor)}
  }
  $parent=[IO.Path]::GetDirectoryName($cursor)
  if($parent -eq $cursor){break}
  $cursor=$parent
 }
 return $full
}
function Require-Within([string]$Path,[string]$Root) {
 $full=Assert-SafePath $Path
 $base=Assert-SafePath $Root
 if(!$full.StartsWith($base+'\',[StringComparison]::OrdinalIgnoreCase)){throw ('Expected a child of '+$base)}
 return $full
}
function Get-SafeFiles([string]$Root) {
 $base=Assert-SafePath $Root
 if(!(Test-Path -LiteralPath $base -PathType Container)){throw ('Missing directory: '+$base)}
 $pending=[Collections.Generic.Stack[string]]::new()
 $files=[Collections.Generic.List[object]]::new()
 $pending.Push($base)
 while($pending.Count -gt 0) {
  foreach($item in @(Get-ChildItem -LiteralPath $pending.Pop() -Force)) {
   $null=Require-Within $item.FullName $base
   if(($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw ('Reparse point in tree: '+$item.FullName)}
   if($item.PSIsContainer){$pending.Push($item.FullName)}else{$files.Add($item)}
  }
 }
 return $files.ToArray()
}
function Relative-Path([string]$Path,[string]$Root) {
 $full=Require-Within $Path $Root
 return $full.Substring($Root.TrimEnd('\').Length+1).Replace('\','/')
}
function Hash-File([string]$Path) {
 $safe=Assert-SafePath $Path
 if(!(Test-Path -LiteralPath $safe -PathType Leaf)){throw ('Missing file: '+$safe)}
 return (Get-FileHash -LiteralPath $safe -Algorithm SHA256).Hash.ToLowerInvariant()
}
function Read-Json([string]$Path) {
 $null=Assert-SafePath $Path
 return (Get-Content -LiteralPath $Path -Raw -Encoding UTF8|ConvertFrom-Json)
}
function New-SafeDirectory([string]$Path) {
 $safe=Assert-SafePath $Path
 [IO.Directory]::CreateDirectory($safe)|Out-Null
 $null=Assert-SafePath $safe
}
function Write-NewText([string]$Path,[string]$Text,[bool]$Bom=$false) {
 $safe=Assert-SafePath $Path
 New-SafeDirectory ([IO.Path]::GetDirectoryName($safe))
 $stream=[IO.File]::Open($safe,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
 try{
  $writer=[IO.StreamWriter]::new($stream,[Text.UTF8Encoding]::new($Bom))
  try{$writer.Write($Text)}finally{$writer.Dispose()}
 }finally{$stream.Dispose()}
}
function Move-SafeDirectory([string]$From,[string]$To) {
 $src=Assert-SafePath $From
 $dst=Assert-SafePath $To
 if(!(Test-Path -LiteralPath $src -PathType Container)){throw ('Move source missing: '+$src)}
 if(Test-Path -LiteralPath $dst){throw ('Refusing to overwrite destination: '+$dst)}
 $null=@(Get-SafeFiles $src)
 New-SafeDirectory ([IO.Path]::GetDirectoryName($dst))
 [IO.Directory]::Move($src,$dst)
}
function Copy-Checked([string]$From,[string]$To,[string]$ExpectedHash) {
 $src=Assert-SafePath $From
 $dst=Assert-SafePath $To
 if((Hash-File $src) -ne $ExpectedHash){throw ('Source changed before copy: '+$src)}
 New-SafeDirectory ([IO.Path]::GetDirectoryName($dst))
 [IO.File]::Copy($src,$dst,$false)
 if((Hash-File $dst) -ne $ExpectedHash){throw ('Copy hash mismatch: '+$dst)}
}
function Require-Stopped {
 $roots=@($script:source)
 if(!$PackageOnly){$roots+=$script:windows}
 foreach($process in @(Get-CimInstance Win32_Process -Property Name,ProcessId,ExecutablePath)) {
  $path=[string]$process.ExecutablePath
  if([string]::IsNullOrWhiteSpace($path)){
   if($process.Name -in @('SecondPerson.exe','UnityCrashHandler64.exe')){throw ('Cannot identify game process '+$process.ProcessId)}
   continue
  }
  $full=[IO.Path]::GetFullPath($path)
  foreach($root in $roots){
   if($full.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)){throw ('Build process is running: PID '+$process.ProcessId+'. Close it normally first.')}
  }
 }
}
function Is-ForbiddenPublicPath([string]$Relative) {
 if($Relative -match '(^|/)(UserData|Evidence|Temp|Logs|Profiles|TestProfiles|Acceptance)(/|$)'){return $true}
 if($Relative -match '(?i)(DoNotShip|DebugInformation|DebugSymbols|\.dsym(/|$)|\.(pdb|mdb|debug|symbols|log|tmp|bak)$)'){return $true}
 return $false
}
function Is-RuntimePath([string]$Relative) {
 if(Is-ForbiddenPublicPath $Relative){return $false}
 if($Relative -in @('SecondPerson.exe','UnityPlayer.dll','UnityCrashHandler64.exe')){return $true}
 if($Relative -match '^SecondPerson_Data/(app\.info|boot\.config|globalgamemanagers(\.assets(\.resS)?)?|level[0-9]+(\.resS)?|resources\.assets(\.resS)?|sharedassets[0-9]+\.(assets(\.resS)?|resource)|RuntimeInitializeOnLoads\.json|ScriptingAssemblies\.json)$'){return $true}
 if($Relative -match '^SecondPerson_Data/Managed/[A-Za-z0-9_.-]+\.dll$'){return $true}
 if($Relative -eq 'SecondPerson_Data/Plugins/x86_64/lib_burst_generated.dll'){return $true}
 if($Relative -in @('SecondPerson_Data/Resources/unity default resources','SecondPerson_Data/Resources/unity_builtin_extra','D3D12/D3D12Core.dll')){return $true}
 if($Relative -match '^MonoBleedingEdge/EmbedRuntime/(mono-2\.0-bdwgc|MonoPosixHelper)\.dll$'){return $true}
 if($Relative -match '^MonoBleedingEdge/etc/mono/(browscap\.ini|config|mconfig/config\.xml|(2\.0|4\.0|4\.5)/(DefaultWsdlHelpGenerator\.aspx|machine\.config|settings\.map|web\.config|Browsers/Compat\.browser))$'){return $true}
 return $false
}
function Get-HashRows([string]$Root) {
 return @(Get-SafeFiles $Root|Sort-Object FullName|ForEach-Object{
  [pscustomobject]@{path=(Relative-Path $_.FullName $Root);bytes=$_.Length;sha256=(Hash-File $_.FullName)}
 })
}
function Require-Rows([string]$Root,[object[]]$Rows,[switch]$Exact) {
 foreach($row in $Rows){
  $path=Require-Within (Join-Path $Root $row.path) $Root
  if(!(Test-Path -LiteralPath $path -PathType Leaf) -or (Get-Item -LiteralPath $path).Length -ne $row.bytes -or (Hash-File $path) -ne $row.sha256){throw ('File identity changed: '+$path)}
 }
 if($Exact){
  $actual=@(Get-SafeFiles $Root|ForEach-Object{Relative-Path $_.FullName $Root}|Sort-Object)
  $expected=@($Rows|ForEach-Object{$_.path}|Sort-Object)
  if(($actual -join $nl) -cne ($expected -join $nl)){throw ('File set changed: '+$Root)}
 }
}
function Get-UserSnapshot([string]$Base) {
 $user=Assert-SafePath (Join-Path $Base 'UserData')
 $exists=Test-Path -LiteralPath $user -PathType Container
 if((Test-Path -LiteralPath $user) -and !$exists){throw 'UserData is not a directory.'}
 $rows=@();$directories=@()
 if($exists){
  $rows=@(Get-HashRows $user)
  # Tree checked for reparse points above, before recursive directory listing.
  $directories=@(Get-ChildItem -LiteralPath $user -Directory -Recurse -Force|ForEach-Object{Relative-Path $_.FullName $user}|Sort-Object)
 }
 return [pscustomobject]@{exists=$exists;files=$rows;directories=$directories}
}
function Require-UserSnapshot([string]$Base,$Expected) {
 $actual=Get-UserSnapshot $Base
 if(($actual|ConvertTo-Json -Depth 7 -Compress) -cne ($Expected|ConvertTo-Json -Depth 7 -Compress)){throw ('UserData changed: '+$Base)}
}
function Verify-Evidence {
 $beforeSuite=Hash-File $script:suitePath
 $report=Read-Json $script:buildReportPath
 $suite=Read-Json $script:suitePath
 if($report.result -ne 'Succeeded' -or $report.errors -ne 0 -or $report.warnings -ne 0 -or $report.unity -ne '6000.3.29f1'){throw 'Require clean successful Unity 6000.3.29f1 build.'}
 if((Assert-SafePath ([string]$report.output)) -ine $script:source){throw 'BuildReport output differs from SourceRoot.'}
 if($report.bytes -le 0 -or @($report.messages).Count -ne 0){throw 'BuildReport size/messages are not the expected clean result.'}
 if($suite.runId -ne 'r4-final' -or $suite.status -ne 'passed_engine_virtual_input_suite' -or $suite.failure -or !$suite.completedUtc){throw 'r4-final suite is not complete and passing.'}
 if((Assert-SafePath ([string]$suite.build)) -ine $script:source){throw 'Suite belongs to another build.'}
 if((@($suite.modes) -join '|') -cne ($requiredModes -join '|') -or @($suite.stages).Count -ne 13){throw 'All 13 required stages, in order, are mandatory.'}
 $assembly=Hash-File (Join-Path $script:source 'SecondPerson_Data\Managed\Assembly-CSharp.dll')
 if($suite.assemblySha256 -ine $assembly){throw 'Suite DLL differs from current source.'}
 $start=[DateTimeOffset]::Parse($suite.startedUtc);$end=[DateTimeOffset]::Parse($suite.completedUtc)
 if([DateTimeOffset]::Parse($report.utc) -gt $start -or $end -lt $start){throw 'Build/suite chronology is invalid.'}
 $proofs=[Collections.Generic.List[object]]::new();$pids=[Collections.Generic.HashSet[int]]::new();$last=$start
 for($i=0;$i -lt 13;$i++){
  $stage=$suite.stages[$i]
  if($stage.mode -cne $requiredModes[$i] -or $stage.status -ne 'passed_engine_virtual_input' -or $stage.failure -or !$stage.completedUtc -or $stage.processExitObserved -ne $true -or $null -eq $stage.exitCode -or $stage.exitCode -ne 0){throw ('Stage not a clean observed exit/pass: '+$requiredModes[$i])}
  if([int]$stage.processId -le 0 -or !$pids.Add([int]$stage.processId)){throw 'Stage process IDs invalid or reused.'}
  $stageStart=[DateTimeOffset]::Parse($stage.startedUtc);$stageEnd=[DateTimeOffset]::Parse($stage.completedUtc)
  if($stageStart -lt $last -or $stageEnd -lt $stageStart -or $stageEnd -gt $end){throw 'Stage chronology is invalid.'}
  $last=$stageEnd
  $summaryPath=Require-Within ([string]$stage.summary) (Join-Path $script:source 'Evidence\Acceptance')
  if([IO.Path]::GetFileName($summaryPath) -ne 'acceptance-summary.json'){throw 'Unexpected summary filename.'}
  $s=Read-Json $summaryPath
  if($s.status -ne 'passed_engine_virtual_input' -or $s.failure -or $s.route -cne $stage.mode -or $s.saveProfile -cne $stage.profile -or $s.settingsProfile -cne $stage.profile -or $s.buildAssemblySha256 -ine $assembly -or $s.unity -ne $report.unity){throw ('Summary identity/status mismatch: '+$stage.mode)}
  if($s.devicesRestored -ne $true -or $s.protectedUserFiles.protectedSnapshotTaken -ne $true -or $s.protectedUserFiles.integrityViolation -ne $false){throw ('Cleanup/protected-file checks failed: '+$stage.mode)}
  $time=[DateTimeOffset]::Parse($s.utc)
  if($time -lt $stageStart.AddSeconds(-1) -or $time -gt $stageEnd.AddSeconds(1)){throw 'Summary timestamp outside its run.'}
  $proofs.Add([pscustomobject]@{mode=$stage.mode;status=$stage.status;summarySha256=(Hash-File $summaryPath)})
 }
 if((Hash-File $script:suitePath) -ne $beforeSuite){throw 'Suite changed during validation.'}
 return [pscustomobject]@{buildReportSha256=(Hash-File $script:buildReportPath);suiteSha256=$beforeSuite;assemblySha256=$assembly;buildUtc=$report.utc;suiteCompletedUtc=$suite.completedUtc;stages=$proofs.ToArray();scope=$suite.scope}
}
$project=Assert-SafePath (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent)
$script:source=Require-Within $SourceRoot (Join-Path $project 'Builds\ReviewRelease')
# PackageOnly does not even resolve/check the old Windows path.
$script:windows=$null
if(!$PackageOnly){$script:windows=Assert-SafePath (Join-Path $project 'Builds\Windows')}
if($script:source -ine (Join-Path $project 'Builds\ReviewRelease\review-20261203-r4')){throw 'Tool is pinned to review-20261203-r4.'}
if(!$SuiteReport){$SuiteReport=Join-Path $script:source 'Evidence\suite-r4-final.json'}
$script:suitePath=Require-Within $SuiteReport (Join-Path $script:source 'Evidence')
if($script:suitePath -ine (Join-Path $script:source 'Evidence\suite-r4-final.json')){throw 'Expected exact r4-final suite report.'}
$script:buildReportPath=Assert-SafePath (Join-Path $script:source 'review-build.json')
$proof=Verify-Evidence
Require-Stopped
if(!$PackageOnly){$null=@(Get-SafeFiles $script:windows)}
$runtime=[Collections.Generic.List[object]]::new();$excluded=[Collections.Generic.List[string]]::new()
foreach($file in @(Get-SafeFiles $script:source|Sort-Object FullName)){
 $rel=Relative-Path $file.FullName $script:source
 if(Is-RuntimePath $rel){
  if($file.Length -le 0){throw ('Empty runtime file: '+$rel)}
  $runtime.Add([pscustomobject]@{path=$rel;bytes=$file.Length;sha256=(Hash-File $file.FullName)})
 }else{
  if($rel -match '^(SecondPerson_Data|MonoBleedingEdge|D3D12)/' -and !(Is-ForbiddenPublicPath $rel)){throw ('Unreviewed runtime file; update whitelist: '+$rel)}
  $excluded.Add($rel)
 }
}
foreach($required in @('SecondPerson.exe','UnityPlayer.dll','UnityCrashHandler64.exe','SecondPerson_Data/boot.config','SecondPerson_Data/globalgamemanagers','SecondPerson_Data/level0','SecondPerson_Data/Managed/Assembly-CSharp.dll','SecondPerson_Data/Plugins/x86_64/lib_burst_generated.dll','MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll','D3D12/D3D12Core.dll')){
 if($required -notin @($runtime|ForEach-Object{$_.path})){throw ('Missing runtime file: '+$required)}
}
$noticeSources=@(
 @{source='Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt';target='Licenses/LiberationSans-OFL.txt'},
 @{source='Assets/SecondPerson/Common/Fonts/OFL-NotoSansSC.txt';target='Licenses/OFL-NotoSansSC.txt'},
 @{source='Assets/SecondPerson/Art/Licenses/MakeHuman-CC0-1.0.txt';target='Licenses/MakeHuman-CC0-1.0.txt'},
 @{source='Assets/SecondPerson/Art/Licenses/OriginalChapterAudio.md';target='Licenses/OriginalChapterAudio.md'},
 @{source='Assets/SecondPerson/Art/ASSET_LICENSES.csv';target='Licenses/ASSET_LICENSES.csv'},
 @{source='Docs/如何游玩.txt';target='如何游玩.txt'}
)
foreach($notice in $noticeSources){$notice.hash=Hash-File (Join-Path $project $notice.source)}
$beforeUser=$null
$userFileCount=$null
if(!$PackageOnly){$beforeUser=Get-UserSnapshot $script:windows;$userFileCount=@($beforeUser.files).Count}
$plan=[ordered]@{status='verified_ready_not_promoted';source=$script:source;target=$script:windows;unity='6000.3.29f1';suiteStages=13;assemblySha256=$proof.assemblySha256;runtimeFiles=$runtime.Count;runtimeBytes=($runtime|Measure-Object bytes -Sum).Sum;excludedSourceFiles=$excluded.Count;preservedUserFiles=$userFileCount;oldWindowsInspected=(!$PackageOnly);scope=$proof.scope;note='Default read-only. -Promote replaces Windows; -PackageOnly creates an independent package. No upload or native keyboard certification.'}
if(!$Promote -and !$PackageOnly){$plan|ConvertTo-Json -Depth 5;return}

$mutex=[Threading.Mutex]::new($false,'Local\SecondPerson_PublishVerifiedBuild')
$ownsMutex=$false;$oldMoved=$false;$newMoved=$false
$stamp=[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')+'-'+[Guid]::NewGuid().ToString('N').Substring(0,8)
$staging=Assert-SafePath (Join-Path $project ('Builds\PromotionStaging\'+$stamp))
$backup=$null;$failedNew=$null;$playable=$null
if($PackageOnly){
 $playable=Assert-SafePath (Join-Path $project ('Builds\ReleaseArtifacts\SecondPerson-Chapter1-r4-'+$stamp))
 $evidence=Assert-SafePath (Join-Path $project ('Evidence\Packages\'+$stamp))
 $plan.target=$playable
 $plan.status='verified_ready_to_package_only'
}else{
 $backup=Assert-SafePath (Join-Path 'D:\UNITY\Backups\VerifiedBuildPromotion' ('Windows-'+$stamp))
 $failedNew=Assert-SafePath (Join-Path 'D:\UNITY\Backups\VerifiedBuildPromotion' ('FailedNew-'+$stamp))
 $evidence=Assert-SafePath (Join-Path $project ('Evidence\Promotions\'+$stamp))
}
$zipPath=Assert-SafePath (Join-Path $project ('Builds\ReleaseArtifacts\SecondPerson-Chapter1-Windows-'+$stamp+'.zip'))
$zipPending=Assert-SafePath ($zipPath+'.pending')
try{
 try{$ownsMutex=$mutex.WaitOne(0)}catch [Threading.AbandonedMutexException]{$ownsMutex=$true}
 if(!$ownsMutex){throw 'Another promotion is running.'}
 $freshPaths=@($staging,$evidence,$zipPath,$zipPending)
 if($PackageOnly){$freshPaths+=$playable}else{$freshPaths+=@($backup,$failedNew)}
 foreach($fresh in $freshPaths){if(Test-Path -LiteralPath $fresh){throw ('Output exists: '+$fresh)}}
 Require-Stopped
 if(!$PackageOnly){Require-UserSnapshot $script:windows $beforeUser}
 New-SafeDirectory $staging;New-SafeDirectory $evidence
 Write-NewText (Join-Path $evidence 'preflight.json') ($plan|ConvertTo-Json -Depth 7)
 if(!$PackageOnly){Write-NewText (Join-Path $evidence 'original-user-files.json') ($beforeUser|ConvertTo-Json -Depth 7)}
 foreach($row in $runtime){Copy-Checked (Join-Path $script:source $row.path) (Join-Path $staging $row.path) $row.sha256}
 Copy-Checked $script:buildReportPath (Join-Path $staging 'review-build.json') $proof.buildReportSha256
 Copy-Checked $script:suitePath (Join-Path $evidence 'suite-r4-final.json') $proof.suiteSha256
 foreach($notice in $noticeSources){Copy-Checked (Join-Path $project $notice.source) (Join-Path $staging $notice.target) $notice.hash}
 # Preserve saved display preferences like Play-Chapter.ps1; only explicit
 # -Windowed overrides fullscreen. This launcher is not executed by this tool.
 $launcher=@(
  'param([switch]$Windowed)',
  '$ErrorActionPreference=''Stop''',
  '$gameRoot=Split-Path -Parent $PSCommandPath',
  '$env:TEMP=Join-Path $gameRoot ''Temp''',
  '$env:TMP=$env:TEMP',
  '$evidence=Join-Path $gameRoot ''Evidence''',
  'New-Item -ItemType Directory -Force -Path $env:TEMP,$evidence|Out-Null',
  '$log=Join-Path $evidence (''player-''+[DateTime]::UtcNow.ToString(''yyyyMMdd-HHmmss-fff'')+''.log'')',
  '$playerArgs=@(''-logFile'',(''"''+$log+''"''))',
  'if($Windowed){$playerArgs+=@(''-screen-fullscreen'',''0'')}',
  '# Requested interactive game; its game window is intentionally visible.',
  'Start-Process -FilePath (Join-Path $gameRoot ''SecondPerson.exe'') -WorkingDirectory $gameRoot -ArgumentList $playerArgs'
 ) -join $nl
 Write-NewText (Join-Path $staging 'StartGame.ps1') ($launcher+$nl) $true
 Write-NewText (Join-Path $staging 'StartGame.cmd') ('@echo off'+$nl+'powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "%~dp0StartGame.ps1" %*'+$nl)
 $readme=@('《第二人称》第一章《签字》','','解压完整文件夹后双击 StartGame.cmd。无需 Unity Editor、联网、API 或账号。','启动器沿用已保存的显示设置；可用 StartGame.cmd -Windowed 指定窗口模式。','WASD移动，Shift快走，鼠标环顾，E互动，Tab日志，Esc返回/暂停。','详细玩法见 如何游玩.txt，素材与字体、音频许可见 Licenses。','请保留完整游戏目录，运行后的保存、设置、日志与临时文件写入游戏目录。','本共享包不包含任何玩家存档或测试档案。','') -join $nl
 Write-NewText (Join-Path $staging 'README.txt') $readme $true
 $publicRows=@(Get-HashRows $staging)
 $manifest=[ordered]@{schema='secondperson.verified-promotion-payload.v1';preparedUtc=[DateTime]::UtcNow.ToString('O');sourceBuild='review-20261203-r4';unity='6000.3.29f1';buildReportSha256=$proof.buildReportSha256;suiteReportSha256=$proof.suiteSha256;assemblySha256=$proof.assemblySha256;buildUtc=$proof.buildUtc;suiteCompletedUtc=$proof.suiteCompletedUtc;stages=$proof.stages;files=$publicRows;scope=$proof.scope;note='Local archive preparation; no native keyboard or online publication claim.'}
 Write-NewText (Join-Path $staging 'promotion-manifest.json') ($manifest|ConvertTo-Json -Depth 9)
 $publicRows=@(Get-HashRows $staging)
 foreach($row in $publicRows){if(Is-ForbiddenPublicPath $row.path){throw ('Private shared path: '+$row.path)}}
 # ZIP is made BEFORE local saves enter staging. Every decompressed entry is
 # hashed again, checking exact names, count, sizes, and SHA-256.
 New-SafeDirectory ([IO.Path]::GetDirectoryName($zipPending))
 Add-Type -AssemblyName System.IO.Compression
 Add-Type -AssemblyName System.IO.Compression.FileSystem
 $stream=[IO.File]::Open($zipPending,[IO.FileMode]::CreateNew,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
 try{
  $zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create,$true)
  try{foreach($row in $publicRows){[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $staging $row.path),('SecondPerson-Chapter1/'+$row.path),[IO.Compression.CompressionLevel]::Optimal)|Out-Null}}
  finally{$zip.Dispose()}
 }finally{$stream.Dispose()}
 $readZip=[IO.Compression.ZipFile]::OpenRead($zipPending)
 try{
  $expected=@{}
  foreach($row in $publicRows){$expected['SecondPerson-Chapter1/'+$row.path]=$row}
  if($readZip.Entries.Count -ne $expected.Count){throw 'ZIP entry count mismatch.'}
  foreach($entry in $readZip.Entries){
   if(!$expected.ContainsKey($entry.FullName) -or (Is-ForbiddenPublicPath $entry.FullName)){throw 'Unexpected/private ZIP entry.'}
   $row=$expected[$entry.FullName]
   if($entry.Length -ne $row.bytes){throw ('ZIP length mismatch: '+$entry.FullName)}
   $entryStream=$entry.Open();$sha=[Security.Cryptography.SHA256]::Create()
   try{$digest=[BitConverter]::ToString($sha.ComputeHash($entryStream)).Replace('-','').ToLowerInvariant()}
   finally{$sha.Dispose();$entryStream.Dispose()}
   if($digest -ne $row.sha256){throw ('ZIP payload mismatch: '+$entry.FullName)}
   $expected.Remove($entry.FullName)
  }
  if($expected.Count -ne 0){throw 'ZIP missing entries.'}
 }finally{$readZip.Dispose()}
 $archiveHash=Hash-File $zipPending
 if($PackageOnly){
  # Independent output branch ends BEFORE any old Windows/UserData operation.
  Require-Stopped
  Require-Rows $staging $publicRows -Exact
  Require-Rows $script:source @($runtime.ToArray())
  $latestProof=Verify-Evidence
  if(($latestProof|ConvertTo-Json -Depth 9 -Compress) -cne ($proof|ConvertTo-Json -Depth 9 -Compress)){throw 'Source evidence changed while packaging.'}
  Require-Stopped
  Move-SafeDirectory $staging $playable
  Require-Rows $playable $publicRows -Exact
  if((Hash-File $zipPending) -ne $archiveHash){throw 'Archive changed before finalization.'}
  $null=Assert-SafePath $zipPath
  [IO.File]::Move($zipPending,$zipPath)
  $receipt=[ordered]@{status='packaged_only';completedUtc=[DateTime]::UtcNow.ToString('O');source=$script:source;playableDirectory=$playable;oldWindowsInspected=$false;oldWindowsModified=$false;userDataCopied=$false;assemblySha256=$proof.assemblySha256;buildReportSha256=$proof.buildReportSha256;suiteReportSha256=$proof.suiteSha256;archive=$zipPath;archiveBytes=(Get-Item -LiteralPath $zipPath).Length;archiveSha256=$archiveHash;archiveEntries=$publicRows.Count;archiveEntryHashesPassed=$true;uploaded=$false;note='Independent clean package; old Windows directory/user files not accessed; existing game not stopped or replaced.'}
  Write-NewText (Join-Path $evidence 'package-receipt.json') ($receipt|ConvertTo-Json -Depth 7)
  $receipt|ConvertTo-Json -Depth 7
  return
 }
 Require-Stopped
 Require-UserSnapshot $script:windows $beforeUser
 if($beforeUser.exists){
  New-SafeDirectory (Join-Path $staging 'UserData')
  foreach($dir in $beforeUser.directories){New-SafeDirectory (Join-Path $staging ('UserData/'+$dir))}
  foreach($row in $beforeUser.files){Copy-Checked (Join-Path $script:windows ('UserData/'+$row.path)) (Join-Path $staging ('UserData/'+$row.path)) $row.sha256}
 }
 Require-UserSnapshot $staging $beforeUser
 Require-Rows $staging $publicRows
 Require-Rows $script:source @($runtime.ToArray())
 $latestProof=Verify-Evidence
 if(($latestProof|ConvertTo-Json -Depth 9 -Compress) -cne ($proof|ConvertTo-Json -Depth 9 -Compress)){throw 'Source evidence changed while staging.'}
 Require-Stopped
 Require-UserSnapshot $script:windows $beforeUser
 Move-SafeDirectory $script:windows $backup
 $oldMoved=$true
 Move-SafeDirectory $staging $script:windows
 $newMoved=$true
 Require-Stopped
 Require-Rows $script:windows $publicRows
 Require-UserSnapshot $script:windows $beforeUser
 Require-UserSnapshot $backup $beforeUser
 $null=Assert-SafePath $zipPending;$null=Assert-SafePath $zipPath
 [IO.File]::Move($zipPending,$zipPath)
 $receipt=[ordered]@{status='promoted_and_zipped';completedUtc=[DateTime]::UtcNow.ToString('O');source=$script:source;target=$script:windows;backup=$backup;assemblySha256=$proof.assemblySha256;buildReportSha256=$proof.buildReportSha256;suiteReportSha256=$proof.suiteSha256;preservedUserFiles=@($beforeUser.files).Count;originalUserFiles=(Join-Path $evidence 'original-user-files.json');archive=$zipPath;archiveBytes=(Get-Item -LiteralPath $zipPath).Length;archiveSha256=$archiveHash;archiveEntries=$publicRows.Count;archiveEntryHashesPassed=$true;uploaded=$false}
 Write-NewText (Join-Path $evidence 'promotion-receipt.json') ($receipt|ConvertTo-Json -Depth 7)
 $receipt|ConvertTo-Json -Depth 7
}
catch{
 $failure=$_.Exception.Message;$rollback='not_needed_old_windows_untouched';$rollbackError=$null
 if($oldMoved){
  try{
   Require-Stopped
   if($newMoved){Move-SafeDirectory $script:windows $failedNew}
   elseif(Test-Path -LiteralPath $script:windows){throw 'Unexpected Windows directory blocks rollback.'}
   Move-SafeDirectory $backup $script:windows
   Require-UserSnapshot $script:windows $beforeUser
   $rollback='old_windows_restored'
  }catch{$rollback='rollback_requires_operator';$rollbackError=$_.Exception.Message}
 }
 $failedStatus=if($PackageOnly){'package_only_failed'}else{'promotion_failed'}
 $failed=[ordered]@{status=$failedStatus;utc=[DateTime]::UtcNow.ToString('O');failure=$failure;rollback=$rollback;rollbackError=$rollbackError;source=$script:source;target=$script:windows;backup=$backup;staging=$staging;failedNew=$failedNew;playableDirectory=$playable;archivePending=$zipPending;archive=$zipPath;note='No directories deleted. Inspect before retry; do not launch during promotion/rollback.'}
 if(Test-Path -LiteralPath $evidence -PathType Container){
  try{Write-NewText (Join-Path $evidence 'promotion-failure.json') ($failed|ConvertTo-Json -Depth 7)}
  catch{Write-Warning ('Failure receipt write failed: '+$_.Exception.Message)}
 }
 $failed|ConvertTo-Json -Depth 7
 throw ($failedStatus+': '+$failure+'; rollback='+$rollback)
}
finally{
 if($ownsMutex){$mutex.ReleaseMutex()}
 $mutex.Dispose()
}
