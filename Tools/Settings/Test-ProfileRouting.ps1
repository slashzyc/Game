param([string]$UnityRoot='D:\UNITY\Tools\UnityToolchain\6000.3.29f1')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$assembly=Join-Path $root 'Evidence\EngineAdapterCheck.dll'
if(!(Test-Path -LiteralPath $assembly)){throw 'Run Tools/CheckEngineAdapters.ps1 first.'}
[Reflection.Assembly]::LoadFrom((Join-Path $UnityRoot 'Editor\Data\Managed\UnityEngine\UnityEngine.CoreModule.dll'))|Out-Null
$loaded=[Reflection.Assembly]::LoadFrom($assembly)
$method=$loaded.GetType('SecondPerson.UnityRuntime.GamePreferences').GetMethod('ParseProfile')
$tests=New-Object 'System.Collections.Generic.List[object]'
function Good([string]$name,[string[]]$arguments,[string]$expected){
 $actual=$method.Invoke($null,@(,$arguments));if($actual -ne $expected){throw ($name+': wrong routed profile '+$actual)}
 $tests.Add([pscustomobject]@{name=$name;passed=$true;result=$actual})
}
function Bad([string]$name,[string[]]$arguments){
 $rejected=$false
 try{$null=$method.Invoke($null,@(,$arguments))}catch{if($_.Exception.InnerException -is [ArgumentException] -or $_.Exception.InnerException.InnerException -is [ArgumentException]){$rejected=$true}else{throw}}
 if(!$rejected){throw ($name+': invalid isolated profile was silently accepted')}
 $tests.Add([pscustomobject]@{name=$name;passed=$true;result='ArgumentException'})
}
Good 'ordinary startup' @('game.exe') ''
Good 'named isolated profile' @('game.exe','-settings-profile','acceptance-review_03') 'acceptance-review_03'
Good 'maximum length' @('-settings-profile',('a'*64)) ('a'*64)
Good 'other unrelated flag' @('-logFile','log.txt') ''
Bad 'duplicate different profiles' @('-settings-profile','acceptance-a','-settings-profile','acceptance-b')
Bad 'duplicate identical profiles' @('-settings-profile','acceptance-a','-settings-profile','acceptance-a')
Bad 'missing argument' @('-settings-profile')
Bad 'empty argument' @('-settings-profile','')
Bad 'next flag is not a value' @('-settings-profile','-save-profile','acceptance-a')
Bad 'single hyphen is not a profile' @('-settings-profile','-')
Bad 'equals syntax' @('-settings-profile=acceptance-a')
Bad 'double-dash syntax' @('--settings-profile','acceptance-a')
Bad 'double-dash equals syntax' @('--settings-profile=acceptance-a')
Bad 'maximum length exceeded' @('-settings-profile',('a'*65))
Bad 'parent path' @('-settings-profile','..')
Bad 'absolute drive path' @('-settings-profile','C:\UserData')
Bad 'relative nested path' @('-settings-profile','acceptance-a/b')
Bad 'trailing whitespace' @('-settings-profile','acceptance-a ')
Bad 'non-ascii character' @('-settings-profile','验收')
foreach($device in @('CON','prn','Aux','NUL','COM1','com9','LPT1','lpt9')){Bad ('reserved Windows device '+$device) @('-settings-profile',$device)}
Good 'device-like safe name' @('-settings-profile','acceptance-CON') 'acceptance-CON'
$result=[ordered]@{utc=[DateTime]::UtcNow.ToString('O');passed=$true;checks=$tests.Count;assembly=$assembly;assemblySha256=(Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash;scope='Production GamePreferences.ParseProfile executed through the real offline-compiled Unity runtime assembly. No Unity process, preferences load/write, checkpoint changes, or native gameplay.';tests=@($tests.ToArray())}
$result|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $root 'Evidence\settings-profile-tests.json') -Encoding utf8
'PASS: '+$tests.Count+' settings-profile routing checks.'
'No settings or save files were opened or written.'