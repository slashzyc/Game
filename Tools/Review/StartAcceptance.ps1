param(
 [Parameter(Mandatory=$true)][string]$BuildRoot,
 [Parameter(Mandatory=$true)][string]$Mode,
 [Parameter(Mandatory=$true)][ValidatePattern('^acceptance-[A-Za-z0-9_-]{1,50}$')][string]$Profile,
 [int]$Width=0,
 [int]$Height=0
)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$build=[IO.Path]::GetFullPath($BuildRoot)
$allowed=[IO.Path]::GetFullPath((Join-Path $projectRoot 'Builds\ReviewRelease')).TrimEnd('\')+'\'
if(!$build.StartsWith($allowed,[StringComparison]::OrdinalIgnoreCase)){throw 'Acceptance build must be in this project ReviewRelease directory.'}
if($Mode -notmatch '^[A-Za-z]+$'){throw 'Invalid acceptance mode'}
$report=Get-Content -LiteralPath (Join-Path $build 'review-build.json') -Raw | ConvertFrom-Json
if($report.result -ne 'Succeeded' -or $report.errors -ne 0){throw 'Successful build required'}
$exe=Join-Path $build 'SecondPerson.exe'
$stamp=[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')
$logs=Join-Path $build 'Evidence\AcceptanceLaunches'
New-Item -ItemType Directory -Path $logs -Force | Out-Null
$log=Join-Path $logs ($stamp+'-'+$Mode+'.log')
$arguments=@('-chapter-acceptance',$Mode,'-save-profile',$Profile,'-settings-profile',$Profile,'-logFile',('"'+$log+'"'))
if($Width -gt 0 -and $Height -gt 0){$arguments+=@('-screen-fullscreen','0','-screen-width',[string]$Width,'-screen-height',[string]$Height)}
$oldTemp=$env:TEMP;$oldTmp=$env:TMP
try {
 $env:TEMP='D:\UNITY\Temp';$env:TMP=$env:TEMP
 # Visible interactive game is required for the authorized normal-input acceptance run.
 $process=Start-Process -FilePath $exe -WorkingDirectory $build -ArgumentList $arguments -PassThru
 $identity=[ordered]@{utc=[DateTime]::UtcNow.ToString('O');pid=$process.Id;mode=$Mode;profile=$Profile;exe=$exe;assemblySha256=(Get-FileHash -LiteralPath (Join-Path $build 'SecondPerson_Data\Managed\Assembly-CSharp.dll')).Hash;log=$log;scope='Release Windows player; isolated engine virtual input acceptance, not native Windows keyboard proof'}
 $identity|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $logs ($stamp+'-'+$Mode+'.json')) -Encoding utf8
 $identity|ConvertTo-Json
} finally {$env:TEMP=$oldTemp;$env:TMP=$oldTmp}