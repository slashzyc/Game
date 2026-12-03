param(
    [Parameter(Mandatory=$true)][string]$Before,
    [Parameter(Mandatory=$true)][string]$After,
    [Parameter(Mandatory=$true)][string]$Output
)
$ErrorActionPreference='Stop'
foreach($path in @($Before,$After,$Output)){if(![IO.Path]::GetFullPath($path).StartsWith('D:\UNITY\',[StringComparison]::OrdinalIgnoreCase)){throw 'Keep settings evidence in D:\UNITY.'}}
$a=Get-Content -LiteralPath $Before -Raw|ConvertFrom-Json
$b=Get-Content -LiteralPath $After -Raw|ConvertFrom-Json
$failures=@()
if(!$a.profile -or $a.profile -ne $b.profile){$failures+='Both snapshots must use the same named isolated settings profile.'}
if($a.editor -or $b.editor){$failures+='An Editor snapshot cannot prove a standalone process restart.'}
if($a.processId -eq $b.processId){$failures+='Before/after must come from different player processes.'}
if($a.storagePath -ne $b.storagePath){$failures+='Storage path changed across restart.'}
if(!$a.storageExists -or !$b.storageExists){$failures+='No persisted preference file.'}
foreach($property in $a.preferences.PSObject.Properties){
 $next=$b.preferences.($property.Name)
 if($property.Value -ne $next){$failures+=('Preference changed: '+$property.Name)}
}
$wantedScale=if($b.preferences.worldDetail -eq 1){0.5}elseif($b.preferences.worldDetail -eq 0){0.75}else{1.0}
if([Math]::Abs($b.actual.renderScale-$wantedScale) -gt 0.001){$failures+='Render scale did not apply the loaded preference.'}
if($b.preferences.shadows -and $b.actual.shadowDistance -le 0){$failures+='Shadow-on preference did not restore a positive URP shadow distance.'}
if(!$b.preferences.shadows -and $b.actual.shadowDistance -ne 0){$failures+='Shadow-off preference did not disable the URP shadow distance.'}
if([Math]::Abs($b.actual.masterVolume-$b.preferences.masterVolume) -gt 0.001 -or [Math]::Abs($b.actual.ambienceVolume-$b.preferences.ambienceVolume) -gt 0.001){$failures+='Audio volumes disagree with loaded preferences.'}
$result=[ordered]@{utc=[DateTime]::UtcNow.ToString('O');passed=($failures.Count -eq 0);failures=$failures;before=$Before;after=$After;profile=$b.profile;scope='Independent-player-process settings persistence and runtime application, not visual shadow or UI usability proof.'}
$result|ConvertTo-Json -Depth 5|Set-Content -LiteralPath $Output -Encoding utf8
$result|ConvertTo-Json -Depth 5
if($failures.Count){throw 'Settings restart check failed. See the output report.'}