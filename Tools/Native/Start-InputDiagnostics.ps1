param(
    [Parameter(Mandatory=$true)][string]$BuildRoot,
    [string]$CheckpointDirectory
)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$allowed=[IO.Path]::GetFullPath((Join-Path $projectRoot 'Builds\InputAcceptance')).TrimEnd('\')+'\'
$build=[IO.Path]::GetFullPath($BuildRoot)
if(!$build.StartsWith($allowed,[StringComparison]::OrdinalIgnoreCase)){throw 'Use an isolated directory beneath Builds\InputAcceptance.'}
$exe=Join-Path $build 'SecondPerson.exe'
$report=Join-Path $build 'input-build.json'
if(!(Test-Path -LiteralPath $exe) -or !(Test-Path -LiteralPath $report)){throw 'A successful diagnostic build is required.'}
$meta=Get-Content -LiteralPath $report -Raw|ConvertFrom-Json
if($meta.result -ne 'Succeeded' -or $meta.errors -ne 0){throw 'Diagnostic build has errors.'}
$saves=Join-Path $build 'UserData\Saves'
if($CheckpointDirectory){
 if(Test-Path -LiteralPath $saves){throw 'Existing isolated saves are preserved. Omit CheckpointDirectory to continue them.'}
 New-Item -ItemType Directory -Path (Split-Path $saves -Parent) -Force|Out-Null
 Copy-Item -LiteralPath $CheckpointDirectory -Destination $saves -Recurse
}
$stamp=[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')
$evidence=Join-Path $build 'Evidence'
New-Item -ItemType Directory -Path $evidence -Force|Out-Null
$log=Join-Path $evidence ('player-'+$stamp+'.log')
$previousTemp=$env:TEMP;$previousTmp=$env:TMP
try {
 $env:TEMP='D:\UNITY\Temp';$env:TMP=$env:TEMP
 $player=Start-Process -FilePath $exe -WorkingDirectory $build -ArgumentList @('-input-diagnostics','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',('"'+$log+'"')) -PassThru
 $result=[ordered]@{utc=[DateTime]::UtcNow.ToString('O');pid=$player.Id;exe=$exe;assemblySha256=(Get-FileHash -LiteralPath (Join-Path $build 'SecondPerson_Data\Managed\Assembly-CSharp.dll')).Hash;log=$log;inputLogs=(Join-Path $evidence 'InputDiagnostics');saveDirectory=$saves;note='Development diagnostics, isolated saves, normal OS/UI input only.'}
 $result|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $evidence ('launch-'+$stamp+'.json')) -Encoding utf8
 $result|ConvertTo-Json
} finally {$env:TEMP=$previousTemp;$env:TMP=$previousTmp}