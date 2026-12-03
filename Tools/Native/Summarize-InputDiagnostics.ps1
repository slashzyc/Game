param(
    [Parameter(Mandatory=$true)][string]$LogPath,
    [Parameter(Mandatory=$true)][string]$OutputPath
)
$ErrorActionPreference='Stop'
foreach($path in @($LogPath,$OutputPath)){
 if(![IO.Path]::GetFullPath($path).StartsWith('D:\UNITY\',[StringComparison]::OrdinalIgnoreCase)){throw 'Keep diagnostic files under D:\UNITY.'}
}
$rows=@(Get-Content -LiteralPath $LogPath|Where-Object {$_}|ForEach-Object {$_|ConvertFrom-Json})
$raw=@($rows|Where-Object kind -eq 'raw_keys')
$actions=@($rows|Where-Object kind -eq 'action')
$keys=[ordered]@{}
foreach($key in @('W','A','S','D','LeftShift','RightShift','E','Tab','Escape')){
 $changes=@($raw|ForEach-Object {$_.data.changes}|Where-Object key -eq $key)
 $keys[$key]=[ordered]@{down=@($changes|Where-Object {$_.value -gt 0.5}).Count;up=@($changes|Where-Object {$_.value -le 0.5}).Count}
}
$transitions=@();$lastPhase=$null
foreach($row in $rows|Where-Object kind -eq 'state_changed'){
 if($row.data.phase -ne $lastPhase){$transitions+=@{utc=$row.utc;frame=$row.frame;from=$lastPhase;to=$row.data.phase;focused=$row.focused;waitingForNeutral=$row.data.waitingForNeutral};$lastPhase=$row.data.phase}
}
$summary=[ordered]@{
 generatedUtc=[DateTime]::UtcNow.ToString('O');source=[IO.Path]::GetFullPath($LogPath);sourceSha256=(Get-FileHash -LiteralPath $LogPath).Hash
 recordCount=$rows.Count;build=($rows|Where-Object kind -eq 'build'|Select-Object -First 1).data
 firstUtc=$rows[0].utc;lastUtc=$rows[-1].utc;lastFrame=$rows[-1].frame
 recordKinds=@($rows|Group-Object kind|ForEach-Object {@{kind=$_.Name;count=$_.Count}})
 gameKeys=$keys
 actions=@($actions|Group-Object {$_.data.action+'/'+$_.data.phase}|ForEach-Object {@{actionPhase=$_.Name;count=$_.Count}})
 phaseTransitions=$transitions
 configuration=($rows|Where-Object kind -eq 'configuration'|Select-Object -Last 1).data
 evidenceBoundary='Counts describe Unity Input System observations only. Source attribution requires the corresponding CUA action log or user-reported manual interval. Frame count is not a performance test. No pass/fail is inferred automatically.'
}
$summary|ConvertTo-Json -Depth 12|Set-Content -LiteralPath $OutputPath -Encoding utf8
[pscustomobject]@{output=$OutputPath;records=$rows.Count;rawEvents=$raw.Count;actionEvents=$actions.Count;transitions=$transitions.Count}|ConvertTo-Json