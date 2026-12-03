param([switch]$Windowed)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSCommandPath
$exe=Join-Path $projectRoot 'Builds\Windows\SecondPerson.exe'
if(-not(Test-Path -LiteralPath $exe)){throw 'Windows 游戏包尚未构建完成。请先使用 打开第二人称.cmd 打开工程。'}
$tempRoot='D:\UNITY\Temp'
New-Item -ItemType Directory -Path $tempRoot -Force | Out-Null
$env:TEMP=$tempRoot
$env:TMP=$tempRoot
$evidence=Join-Path (Split-Path -Parent $exe) 'Evidence'
New-Item -ItemType Directory -Path $evidence -Force | Out-Null
$log=Join-Path $evidence ('player-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.log')
$playerArgs=@('-logFile',('"'+$log+'"'),'-screen-width','1920','-screen-height','1080')
if($Windowed){$playerArgs+=@('-screen-fullscreen','0')}else{$playerArgs+=@('-screen-fullscreen','1')}
# This launch is a user-facing interactive game, so its window is intentionally visible.
Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList $playerArgs
