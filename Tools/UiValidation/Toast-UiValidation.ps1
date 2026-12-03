$Run=$true
$ErrorActionPreference='Stop'
$cli='D:\UNITY\Tools\UnityCLI\unity-d.ps1'
$project='D:\UNITY\SecondPersonUnity'
$probe=Join-Path $PSScriptRoot 'SecondPersonUiProbe.cs'
if(-not $Run) {
    Write-Output 'Prepared only. After root completes UI migration and starts its own Play session at Title, invoke with -Run. This tool never starts/stops Editor or Play.'
    exit 0
}
$stamp=Get-Date -Format 'yyyyMMdd-HHmmss'
$out=Join-Path $project ('Evidence\UI\'+$stamp)
New-Item -ItemType Directory -Force -Path $out | Out-Null
$script:sequence=0
function Cmd([string[]]$Tokens,[string[]]$Parameters=@()) {
    $script:sequence++
    $base=@('command')+$Tokens+@('--project-path',$project,'--format','json','--result-only')
    if($Parameters.Count) { $base+=@('--')+$Parameters }
    $stderr=Join-Path $out ('{0:D3}-stderr.txt' -f $script:sequence)
    $raw=& $cli @base 2> $stderr
    $code=$LASTEXITCODE
    $text=$raw -join [Environment]::NewLine
    $text | Set-Content -LiteralPath (Join-Path $out ('{0:D3}-response.json' -f $script:sequence)) -Encoding utf8
    if($code -ne 0) { throw "CLI failed ($code): $($Tokens -join ' '); see $stderr" }
    if([string]::IsNullOrWhiteSpace($text)) { return $null }
    return ($text | ConvertFrom-Json)
}
function Probe([string]$Operation,[string]$Value='', [int]$Width=0,[int]$Height=0) {
    $json=ConvertTo-Json -InputObject @($Operation,$Value,$Width,$Height) -Compress
    $r=Cmd @('script','run') @('--file',$probe,'--entry','SecondPersonUiProbe.Run','--args',$json,'--timeout','20')
    return $r.result
}
function Capture([string]$Name,[int]$Width,[int]$Height) {
    $p=Probe 'snapshot'
    if($p.snapshot.screenWidth -ne $Width -or $p.snapshot.screenHeight -ne $Height) { throw 'Actual Screen size changed before capture.' }
    $p | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath (Join-Path $out ($Name+'.metrics.json')) -Encoding utf8
    $r=Cmd @('capture','game_view') @('--source','screen','--width',"$Width",'--height',"$Height",'--output-path',(Join-Path $out ($Name+'.png')))
    if($r.width -ne $Width -or $r.height -ne $Height -or $r.source -ne 'screen') { throw 'Capture source / dimensions mismatch.' }
    Write-Output "$Name captured; layout issues: $(@($p.snapshot.issues).Count)"
}
function Key([string]$Name) { $null=Cmd @('runtime','simulate_key') @('--key',$Name,'--action','press'); $null=Probe 'snapshot' }
$console=Cmd @('console','status')
$null=Probe 'assert-phase' 'Title'
$save=Join-Path $project 'UserData\Saves\chapter1-checkpoint.json';$before=(Get-FileHash -LiteralPath $save -Algorithm SHA256).Hash
try {
 $null=Probe 'resize' '' 1920 1080
 $loaded=Probe 'click' '继续上次的记录'
 if(-not $loaded.snapshot.toastState.active){throw 'Expected real checkpoint-restored toast immediately after Continue.'}
 Capture 'final-continue-toast-1920x1080' 1920 1080
 $null=Probe 'inspection-setup' 'handwritten_derivation'
 $cleared=Probe 'assert-no-toast'
 $cleared|ConvertTo-Json -Depth 30|Set-Content -LiteralPath (Join-Path $out 'present-cleared-old-toast.json') -Encoding utf8
 $notification=Probe 'notify-ui-test'
 if($notification.snapshot.toastState.overlappingButtons.Count -gt 0){throw 'Modal toast overlaps an active button.'}
 Capture 'final-modal-toast-position-1920x1080' 1920 1080
 $after=(Get-FileHash -LiteralPath $save -Algorithm SHA256).Hash
 @{sha256Before=$before;sha256After=$after;unchanged=$before -eq $after}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'checkpoint-after.json') -Encoding utf8
 if($before -ne $after){throw 'Checkpoint changed.'}
 'Real Continue toast observed; Present cleared previous-page toast; explicitly labeled Notify UI test does not overlap active Return or any action button. No Save invoked.'|Set-Content -LiteralPath (Join-Path $out 'flow-completed.txt') -Encoding utf8
} finally {
 $end=Cmd @('console','get') @('--level','error','--tail','200','--since',"$($console.cursor)",'--since-session',"$($console.session)")
 $end|ConvertTo-Json -Depth 20|Set-Content -LiteralPath (Join-Path $out 'console-errors-since-start.json') -Encoding utf8
 Write-Output "Evidence: $out"
}
