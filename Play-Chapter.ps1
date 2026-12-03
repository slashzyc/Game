param([switch]$Windowed)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSCommandPath
$exe=Join-Path $projectRoot 'Builds\Windows\SecondPerson.exe'
# A verified independent delivery can be selected without replacing a running old build.
$activeManifest=Join-Path $projectRoot 'Builds\active-player.json'
if(Test-Path -LiteralPath $activeManifest -PathType Leaf){
    $active=Get-Content -LiteralPath $activeManifest -Raw -Encoding UTF8|ConvertFrom-Json
    $candidate=[IO.Path]::GetFullPath((Join-Path $projectRoot ([string]$active.relativeExe)))
    $buildBase=[IO.Path]::GetFullPath((Join-Path $projectRoot 'Builds')).TrimEnd('\')+'\'
    if(!$candidate.StartsWith($buildBase,[StringComparison]::OrdinalIgnoreCase) -or [IO.Path]::GetFileName($candidate) -ne 'SecondPerson.exe'){throw '游戏版本入口超出项目 Builds 目录。'}
    $assembly=Join-Path (Split-Path $candidate -Parent) 'SecondPerson_Data\Managed\Assembly-CSharp.dll'
    if(!(Test-Path -LiteralPath $assembly -PathType Leaf) -or (Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash -ine $active.assemblySha256){throw '当前游戏版本校验不符，请检查 active-player.json。'}
    $exe=$candidate
}
if(-not(Test-Path -LiteralPath $exe)){throw 'Windows 游戏包尚未构建完成。请先使用 打开第二人称.cmd 打开工程。'}
$tempRoot='D:\UNITY\Temp'
New-Item -ItemType Directory -Path $tempRoot -Force | Out-Null
$env:TEMP=$tempRoot
$env:TMP=$tempRoot
$evidence=Join-Path (Split-Path -Parent $exe) 'Evidence'
New-Item -ItemType Directory -Path $evidence -Force | Out-Null
$log=Join-Path $evidence ('player-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.log')
$playerArgs=@('-logFile',('"'+$log+'"'))
if($Windowed){$playerArgs+=@('-screen-fullscreen','0')}
# This launch is a user-facing interactive game, so its window is intentionally visible.
Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList $playerArgs
