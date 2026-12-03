[CmdletBinding()]
param([switch]$Run, [switch]$FirstScreens)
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
$editor=Cmd @('editor','status')
$editor | ConvertTo-Json -Depth 15 | Set-Content -LiteralPath (Join-Path $out 'editor-before.json') -Encoding utf8
$initial=Probe 'assert-phase' 'Title'
if(-not $initial.snapshot.checkpointExists) { throw 'A real existing checkpoint is required; this suite does not create a replacement.' }
$save=Join-Path $project 'UserData\Saves\chapter1-checkpoint.json'
$saveHash=(Get-FileHash -LiteralPath $save -Algorithm SHA256).Hash
@{ path=$save; sha256Before=$saveHash; initialLargeText=$initial.snapshot.largeText } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'checkpoint-before.json') -Encoding utf8
try {
    foreach($size in @(@(1920,1080),@(1280,720))) {
        $w=$size[0]; $h=$size[1]; $tag="${w}x${h}"
        $null=Probe 'resize' '' $w $h
        Capture "title-$tag" $w $h
        $null=Probe 'click' '操作与设置'; $null=Probe 'assert-phase' 'Settings'
        Capture "settings-$tag" $w $h
        1..4 | ForEach-Object { Key 'DownArrow' }
        Capture "settings-keyboard-scroll-$tag" $w $h
        $null=Probe 'scroll-actions-bottom'; Capture "settings-actions-bottom-$tag" $w $h
        $null=Probe 'scroll-actions-top'
        $null=Probe 'click-prefix' '文字：'; Capture "settings-alternate-text-$tag" $w $h
        $null=Probe 'click-prefix' '文字：'
        $null=Probe 'click' '返回'; $null=Probe 'assert-phase' 'Title'
        if($FirstScreens) { continue }
        $null=Probe 'click' '继续上次的记录'; $null=Probe 'assert-phase' 'Explore'
        Capture "loaded-explore-$tag" $w $h
        Key 'Escape'; $null=Probe 'assert-phase' 'Pause'
        Capture "pause-$tag" $w $h
        $null=Probe 'click' '读取检查点'; $null=Probe 'assert-phase' 'Explore'
        Key 'Tab'; $null=Probe 'assert-phase' 'Journal'
        Capture "journal-$tag" $w $h
        $null=Probe 'scroll-body-bottom'; Capture "journal-bottom-$tag" $w $h
        $null=Probe 'click' '返回'; $null=Probe 'assert-phase' 'Explore'
        $null=Probe 'dialogue-setup'; $null=Probe 'assert-phase' 'Dialogue'
        $null=Probe 'click' '谈谈第三步推导'
        Capture "long-dialogue-state-setup-$tag" $w $h
        $null=Probe 'scroll-body-bottom'; Capture "long-dialogue-bottom-$tag" $w $h
        $null=Probe 'click' '结束交流'; $null=Probe 'assert-phase' 'Explore'
        foreach($objectId in @('sensor_rack','calibration_station','handwritten_derivation')) {
            $null=Probe 'inspection-setup' $objectId; $null=Probe 'assert-phase' 'Inspect'
            Capture "inspect-$objectId-state-setup-$tag" $w $h
            $null=Probe 'rotate-preview-setup'; $null=Probe 'click' '重置视角'; $null=Probe 'assert-preview-reset'
            Capture "inspect-$objectId-reset-$tag" $w $h
            $null=Probe 'click' '返回'; $null=Probe 'assert-phase' 'Explore'
        }
        Key 'Escape'; $null=Probe 'assert-phase' 'Pause'
        $null=Probe 'click' '返回标题'; $null=Probe 'assert-phase' 'Title'
    }
    if((Get-FileHash -LiteralPath $save -Algorithm SHA256).Hash -ne $saveHash) { throw 'Checkpoint changed unexpectedly during UI validation.' }
    @{ path=$save; sha256After=(Get-FileHash -LiteralPath $save -Algorithm SHA256).Hash; unchanged=$true } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'checkpoint-after.json') -Encoding utf8
    'Flow completed. Screenshot / layout review is still required; inspect *.metrics.json issues.' | Set-Content -LiteralPath (Join-Path $out 'flow-completed.txt') -Encoding utf8
} finally {
    $end=Cmd @('console','get') @('--level','error','--tail','200','--since',"$($console.cursor)",'--since-session',"$($console.session)")
    $end | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath (Join-Path $out 'console-errors-since-start.json') -Encoding utf8
    Write-Output "Evidence: $out"
}





