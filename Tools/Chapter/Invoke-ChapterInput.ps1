param([Parameter(Mandatory=$true)][string]$Operation,[string]$Arguments='{}',[string]$Tag='input',[string]$OutputDirectory='D:\UNITY\SecondPersonUnity\Evidence\Chapter\Input')
$ErrorActionPreference='Stop'
$project='D:\UNITY\SecondPersonUnity'
$cli='D:\UNITY\Tools\UnityCLI\unity-d.ps1'
New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
$stamp=[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')
$path=Join-Path $OutputDirectory ($stamp+'-'+$Tag+'.json')
$argsJson=ConvertTo-Json -InputObject @($Operation,$Arguments) -Compress
$raw=& $cli command script run --project-path $project --format json --result-only --timeout 60 -- --file (Join-Path $project 'Tools\Locomotion\ChapterInputDriver.cs') --entry 'ChapterInputDriver.Run' --args $argsJson --timeout 45
$exitCode=$LASTEXITCODE
$text=$raw -join [Environment]::NewLine
$text|Set-Content -LiteralPath $path -Encoding utf8
if($exitCode -ne 0){throw ('Input driver failed; evidence='+$path)}
$value=$text|ConvertFrom-Json
$r=if($value.result){$value.result}else{$value}
$snap=if($r.after){$r.after}else{$r}
[pscustomobject]@{evidence=$path;operation=$Operation;outcome=$r.outcome;snapshot=$snap;sampleCount=@($r.samples).Count;footsteps=@($r.footsteps).Count}|ConvertTo-Json -Depth 12
