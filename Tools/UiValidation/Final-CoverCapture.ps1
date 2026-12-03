$Run=$true
$ErrorActionPreference='Stop'
$cli='D:\UNITY\Tools\UnityCLI\unity-d.ps1'
$project='D:\UNITY\SecondPersonUnity'
$probe=Join-Path $PSScriptRoot 'SecondPersonUiProbe.cs'
if(-not $Run) {
    Write-Output 'Prepared only. After root completes UI migration and starts its own Play session at Title, invoke with -Run. This tool never starts/stops Editor or Play.'
    exit 0
}
$stamp='20261201-142652'
$out=Join-Path $project ('Evidence\UI\'+$stamp)
New-Item -ItemType Directory -Force -Path $out | Out-Null
$script:sequence=300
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
$null=Probe 'assert-phase' 'Title'
foreach($size in @(@(1280,720),@(1920,1080))) {
 $w=$size[0];$h=$size[1];$tag="${w}x${h}"
 $null=Probe 'resize' '' $w $h
 $null=Probe 'resume-setup';$null=Probe 'inspection-setup' 'handwritten_derivation'
 Capture "final-inspect-handwritten_derivation-state-setup-$tag" $w $h
 $null=Probe 'click' '返回';$null=Probe 'pause-setup';$null=Probe 'click' '返回标题'
}
Capture 'final-title-1920x1080' 1920 1080
