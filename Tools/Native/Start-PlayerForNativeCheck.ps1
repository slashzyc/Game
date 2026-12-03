param(
 [string]$BuildRoot='D:\UNITY\SecondPersonUnity\Builds\Windows',
 [ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9_-]{0,63}$')][string]$RunId=([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')),
 [ValidateRange(640,7680)][int]$Width=1600,
 [ValidateRange(360,4320)][int]$Height=900
)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($BuildRoot)
if(!$root.StartsWith('D:\UNITY\',[StringComparison]::OrdinalIgnoreCase)){throw 'BuildRoot must remain inside D:\UNITY.'}
$exe=Join-Path $root 'SecondPerson.exe'
if(!(Test-Path -LiteralPath $exe)){throw 'Build Windows first. No program has been started.'}
$evidence=Join-Path $root 'Evidence'
$temp=Join-Path 'D:\UNITY\Temp' ('native-player-'+$RunId)
New-Item -ItemType Directory -Path $evidence,$temp -Force|Out-Null
$log=Join-Path $evidence ('native-'+$RunId+'.log')
$launch=Join-Path $evidence ('native-'+$RunId+'-launch.json')
if((Test-Path -LiteralPath $log) -or (Test-Path -LiteralPath $launch)){throw 'RunId already used; choose a new run id.'}
$oldTemp=$env:TEMP;$oldTmp=$env:TMP
try {
 $env:TEMP=$temp;$env:TMP=$temp
 $argsList=@('-screen-fullscreen','0','-screen-width',[string]$Width,'-screen-height',[string]$Height,'-logFile',('"'+$log+'"'))
 $process=Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList $argsList -WindowStyle Hidden -PassThru
 $result=[ordered]@{startedUtc=[DateTime]::UtcNow.ToString('O');exe=$exe;exeSha256=(Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash;pid=$process.Id;log=$log;temp=$temp;width=$Width;height=$Height;note='Use supported cua.getState/getApp and raise the observed Player window for native interactive verification. No Pipeline or input injection arguments enabled.'}
 $result|ConvertTo-Json -Depth 5|Set-Content -LiteralPath $launch -Encoding utf8
 $result|ConvertTo-Json -Depth 5
} finally {$env:TEMP=$oldTemp;$env:TMP=$oldTmp}
