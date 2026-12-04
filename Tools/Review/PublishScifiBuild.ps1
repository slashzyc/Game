#requires -Version 5.1
<#
Default: read-only validation of an explicitly selected Scifi candidate and its suite.
-PackageOnly creates a NEW playable directory plus a verified ZIP. This script has
no promotion branch and never inspects, migrates or overwrites Builds/Windows or
its user files. No Unity/Git/upload/process launch or kill; nothing is deleted.
#>
[CmdletBinding()]
param(
 [Parameter(Mandatory=$true)][ValidateNotNullOrEmpty()][string]$SourceRoot,
 [Parameter(Mandatory=$true)][ValidateNotNullOrEmpty()][string]$SuiteReport,
 [switch]$PackageOnly
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$allowedRoot='D:\UNITY'
$nl=[Environment]::NewLine
$requiredModes=@('Motion','Quality','ScifiC','ScifiOffice','ScifiA','ScifiB','CPrepare','CResumeVerify')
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
function Verify-Evidence {
 $beforeSuite=Hash-File $script:suitePath
 $report=Read-Json $script:buildReportPath
 $suite=Read-Json $script:suitePath
 if($report.result -ne 'Succeeded' -or $report.errors -ne 0 -or $report.warnings -ne 0 -or $report.unity -ne '6000.3.29f1'){throw 'Require clean successful Unity 6000.3.29f1 build.'}
 if((Assert-SafePath ([string]$report.output)) -ine $script:source){throw 'BuildReport output differs from SourceRoot.'}
 if($report.bytes -le 0 -or @($report.messages).Count -ne 0){throw 'BuildReport size/messages are not the expected clean result.'}
 if([string]$suite.runId -notmatch '^[A-Za-z0-9][A-Za-z0-9_.-]{0,80}$' -or $suite.status -ne 'passed_engine_virtual_input_suite' -or $suite.failure -or !$suite.completedUtc){throw 'Suite needs a safe nonempty runId and complete passing status.'}
 if((Assert-SafePath ([string]$suite.build)) -ine $script:source){throw 'Suite belongs to another build.'}
 if((@($suite.modes) -join '|') -cne ($requiredModes -join '|') -or @($suite.stages).Count -ne $requiredModes.Count){throw ('All '+$requiredModes.Count+' Scifi suite stages, in the specified order, are mandatory.')}
 $assembly=Hash-File (Join-Path $script:source 'SecondPerson_Data\Managed\Assembly-CSharp.dll')
 if($suite.assemblySha256 -ine $assembly){throw 'Suite DLL differs from current source.'}
 $start=[DateTimeOffset]::Parse($suite.startedUtc);$end=[DateTimeOffset]::Parse($suite.completedUtc)
 if([DateTimeOffset]::Parse($report.utc) -gt $start -or $end -lt $start){throw 'Build/suite chronology is invalid.'}
 $proofs=[Collections.Generic.List[object]]::new();$pids=[Collections.Generic.HashSet[int]]::new();$last=$start
 for($i=0;$i -lt $requiredModes.Count;$i++){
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
 return [pscustomobject]@{sourceBuild=(Split-Path $script:source -Leaf);runId=[string]$suite.runId;unity=[string]$report.unity;buildReportSha256=(Hash-File $script:buildReportPath);suiteSha256=$beforeSuite;assemblySha256=$assembly;buildUtc=$report.utc;suiteCompletedUtc=$suite.completedUtc;stages=$proofs.ToArray();scope=$suite.scope}
}
$project=Assert-SafePath (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent)
$script:source=Require-Within $SourceRoot (Join-Path $project 'Builds\ReviewRelease')
# No code path resolves or accesses the existing Builds/Windows directory.
$script:suitePath=Require-Within $SuiteReport (Join-Path $script:source 'Evidence')
if([IO.Path]::GetExtension($script:suitePath) -ine '.json'){throw 'SuiteReport must be a JSON file within this candidate Evidence directory.'}
$script:buildReportPath=Assert-SafePath (Join-Path $script:source 'review-build.json')
$proof=Verify-Evidence
Require-Stopped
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
$plan=[ordered]@{status='verified_ready_not_packaged';source=$script:source;sourceBuild=$proof.sourceBuild;runId=$proof.runId;product='SecondPerson-Chapter1-Scifi';unity=$proof.unity;suiteStages=$requiredModes.Count;requiredModes=$requiredModes;assemblySha256=$proof.assemblySha256;runtimeFiles=$runtime.Count;runtimeBytes=($runtime|Measure-Object bytes -Sum).Sum;excludedSourceFiles=$excluded.Count;oldWindowsInspected=$false;oldWindowsModified=$false;userDataCopied=$false;scope=$proof.scope;note='Default read-only. -PackageOnly creates an independent Scifi package. No migration, upload or native keyboard certification.'}
if(!$PackageOnly){$plan|ConvertTo-Json -Depth 5;return}

$mutex=[Threading.Mutex]::new($false,'Local\SecondPerson_PublishScifiBuild')
$ownsMutex=$false
$stamp=[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')+'-'+[Guid]::NewGuid().ToString('N').Substring(0,8)
$staging=Assert-SafePath (Join-Path $project ('Builds\ScifiPackageStaging\'+$stamp))
$playable=Assert-SafePath (Join-Path $project ('Builds\ReleaseArtifacts\SecondPerson-Chapter1-Scifi-'+$stamp))
$evidence=Assert-SafePath (Join-Path $project ('Evidence\ScifiPackages\'+$stamp))
$plan['target']=$playable
$plan.status='verified_ready_to_package_only'
$zipPath=Assert-SafePath (Join-Path $project ('Builds\ReleaseArtifacts\SecondPerson-Chapter1-Scifi-Windows-'+$stamp+'.zip'))
$zipPending=Assert-SafePath ($zipPath+'.pending')
try{
 try{$ownsMutex=$mutex.WaitOne(0)}catch [Threading.AbandonedMutexException]{$ownsMutex=$true}
 if(!$ownsMutex){throw 'Another Scifi packaging operation is running.'}
 $freshPaths=@($staging,$evidence,$zipPath,$zipPending,$playable)
 foreach($fresh in $freshPaths){if(Test-Path -LiteralPath $fresh){throw ('Output exists: '+$fresh)}}
 Require-Stopped
 New-SafeDirectory $staging;New-SafeDirectory $evidence
 Write-NewText (Join-Path $evidence 'preflight.json') ($plan|ConvertTo-Json -Depth 7)
 foreach($row in $runtime){Copy-Checked (Join-Path $script:source $row.path) (Join-Path $staging $row.path) $row.sha256}
 Copy-Checked $script:buildReportPath (Join-Path $staging 'review-build.json') $proof.buildReportSha256
 Copy-Checked $script:suitePath (Join-Path $evidence ('suite-'+$proof.runId+'.json')) $proof.suiteSha256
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
 $readme=@('《第二人称》第一章《签字》 · Scifi 顺序行动版','','解压完整文件夹后双击 StartGame.cmd。无需 Unity Editor、联网、API 或账号。','启动器沿用已保存的显示设置；可用 StartGame.cmd -Windowed 指定窗口模式。','WASD移动，Shift奔跑，鼠标环顾，E互动，Tab日志，Esc返回/暂停。','详细玩法见 如何游玩.txt，素材与字体、音频许可见 Licenses。','请保留完整游戏目录，运行后的保存、设置、日志与临时文件写入游戏目录。','本共享包不包含任何玩家存档或测试档案。','') -join $nl
 Write-NewText (Join-Path $staging 'README.txt') $readme $true
 $publicRows=@(Get-HashRows $staging)
 $manifest=[ordered]@{schema='secondperson.verified-scifi-package.v1';preparedUtc=[DateTime]::UtcNow.ToString('O');sourceBuild=$proof.sourceBuild;runId=$proof.runId;product='SecondPerson-Chapter1-Scifi';unity=$proof.unity;buildReportSha256=$proof.buildReportSha256;suiteReportSha256=$proof.suiteSha256;assemblySha256=$proof.assemblySha256;buildUtc=$proof.buildUtc;suiteCompletedUtc=$proof.suiteCompletedUtc;stages=$proof.stages;files=$publicRows;scope=$proof.scope;note='Local archive preparation; no native keyboard or online publication claim.'}
 Write-NewText (Join-Path $staging 'scifi-package-manifest.json') ($manifest|ConvertTo-Json -Depth 9)
 $publicRows=@(Get-HashRows $staging)
 foreach($row in $publicRows){if(Is-ForbiddenPublicPath $row.path){throw ('Private shared path: '+$row.path)}}
 # No local saves ever enter staging. Every decompressed ZIP entry is
 # hashed again, checking exact names, count, sizes, and SHA-256.
 New-SafeDirectory ([IO.Path]::GetDirectoryName($zipPending))
 Add-Type -AssemblyName System.IO.Compression
 Add-Type -AssemblyName System.IO.Compression.FileSystem
 $stream=[IO.File]::Open($zipPending,[IO.FileMode]::CreateNew,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
 try{
  $zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create,$true)
  try{foreach($row in $publicRows){[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $staging $row.path),('SecondPerson-Chapter1-Scifi/'+$row.path),[IO.Compression.CompressionLevel]::Optimal)|Out-Null}}
  finally{$zip.Dispose()}
 }finally{$stream.Dispose()}
 $readZip=[IO.Compression.ZipFile]::OpenRead($zipPending)
 try{
  $expected=@{}
  foreach($row in $publicRows){$expected['SecondPerson-Chapter1-Scifi/'+$row.path]=$row}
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
 # Finalize independent output; no old Windows/UserData operation exists in this script.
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
  $receipt=[ordered]@{status='packaged_only';completedUtc=[DateTime]::UtcNow.ToString('O');source=$script:source;sourceBuild=$proof.sourceBuild;runId=$proof.runId;product='SecondPerson-Chapter1-Scifi';playableDirectory=$playable;oldWindowsInspected=$false;oldWindowsModified=$false;userDataCopied=$false;assemblySha256=$proof.assemblySha256;buildReportSha256=$proof.buildReportSha256;suiteReportSha256=$proof.suiteSha256;archive=$zipPath;archiveBytes=(Get-Item -LiteralPath $zipPath).Length;archiveSha256=$archiveHash;archiveEntries=$publicRows.Count;archiveEntryHashesPassed=$true;uploaded=$false;note='Independent clean package; old Windows directory/user files not accessed; existing game not stopped or replaced.'}
  Write-NewText (Join-Path $evidence 'package-receipt.json') ($receipt|ConvertTo-Json -Depth 7)
  $receipt|ConvertTo-Json -Depth 7
  return
}
catch{
 $failure=$_.Exception.Message
 $failed=[ordered]@{status='scifi_package_only_failed';utc=[DateTime]::UtcNow.ToString('O');failure=$failure;source=$script:source;sourceBuild=$proof.sourceBuild;runId=$proof.runId;staging=$staging;playableDirectory=$playable;archivePending=$zipPending;archive=$zipPath;oldWindowsInspected=$false;oldWindowsModified=$false;userDataCopied=$false;note='No directories deleted and no old game/user files accessed. Partial outputs are preserved for inspection; retry uses new output paths.'}
 if(Test-Path -LiteralPath $evidence -PathType Container){
  try{Write-NewText (Join-Path $evidence 'package-failure.json') ($failed|ConvertTo-Json -Depth 7)}
  catch{Write-Warning ('Failure receipt write failed: '+$_.Exception.Message)}
 }
 $failed|ConvertTo-Json -Depth 7
 throw ('scifi_package_only_failed: '+$failure)
}

finally{
 if($ownsMutex){$mutex.ReleaseMutex()}
 $mutex.Dispose()
}
