[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$MotionDirectory,
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9_-]{0,100}$')][string]$Name='motion-review',
    [ValidateSet('candidate','final')][string]$Stage='candidate',
    [string]$Ffmpeg='D:\UNITY\Tools\Media\Python\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe'
)
$ErrorActionPreference='Stop'
$invariant=[Globalization.CultureInfo]::InvariantCulture
function Assert-DUnityPath([string]$Value) {
    $full=[IO.Path]::GetFullPath($Value)
    $allowed=[IO.Path]::GetFullPath('D:\UNITY').TrimEnd('\')
    if($full -ne $allowed -and !$full.StartsWith($allowed+'\',[StringComparison]::OrdinalIgnoreCase)) { throw ('Path must remain in D:\UNITY: '+$full) }
    # Do not let a link/junction route this export or source reads to a different drive.
    $ancestor=$full
    while($ancestor) {
        if(Test-Path -LiteralPath $ancestor) {
            $item=Get-Item -LiteralPath $ancestor -Force
            if(($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw ('Reparse-point path is not accepted: '+$ancestor) }
        }
        $next=Split-Path -Parent $ancestor
        if($next -eq $ancestor) { break }
        $ancestor=$next
    }
    return $full
}
function Concat-Quote([string]$Value) { return "'"+$Value.Replace('\','/').Replace("'","'\''")+"'" }
$source=Assert-DUnityPath $MotionDirectory
$output=Assert-DUnityPath $OutputDirectory
$encoder=Assert-DUnityPath $Ffmpeg
$sequence=Join-Path $source 'motion-frame-sequence.json'
if(!(Test-Path -LiteralPath $sequence -PathType Leaf)) { throw ('Motion sequence missing: '+$sequence) }
if(!(Test-Path -LiteralPath $encoder -PathType Leaf)) { throw ('FFmpeg missing: '+$encoder) }
$images=@(Get-Content -LiteralPath $sequence -Raw | ConvertFrom-Json)
if($images.Count -lt 2) { throw 'At least two timestamped actual frames are required.' }
$width=[int]$images[0].width;$height=[int]$images[0].height
if($width -le 0 -or $height -le 0 -or $width%2 -ne 0 -or $height%2 -ne 0) { throw 'This full-frame compatible H.264 export requires positive even dimensions; no padding or rescaling will be applied.' }
$gaps=[Collections.Generic.List[double]]::new()
$lines=[Collections.Generic.List[string]]::new()
$lines.Add('ffconcat version 1.0')
for($i=0;$i -lt $images.Count;$i++) {
    $item=$images[$i];$path=Assert-DUnityPath ([string]$item.path)
    if(!(Test-Path -LiteralPath $path -PathType Leaf) -or (Get-Item -LiteralPath $path).Length -eq 0) { throw ('Missing/empty frame: '+$path) }
    if([IO.Path]::GetExtension($path) -notmatch '^\.(jpg|jpeg)$') { throw ('Expected original JPEG frame: '+$path) }
    if([int]$item.width -ne $width -or [int]$item.height -ne $height) { throw 'Frame dimensions changed; do not silently resize the evidence.' }
    $time=[double]$item.realtime
    if([double]::IsNaN($time) -or [double]::IsInfinity($time)) { throw ('Invalid timestamp at frame '+$i) }
    $lines.Add('file '+(Concat-Quote $path))
    # An image-demuxer millisecond timebase avoids the usual 25 Hz still-image quantization.
    $lines.Add('option framerate 1000')
    if($i -lt $images.Count-1) {
        $gap=[double]$images[$i+1].realtime-$time
        if($gap -le 0 -or [double]::IsNaN($gap) -or [double]::IsInfinity($gap)) { throw ('Timestamps must strictly increase; index '+$i) }
        $gaps.Add($gap);$lines.Add('duration '+$gap.ToString('F9',$invariant))
    }
}
New-Item -ItemType Directory -Path $output -Force | Out-Null
$stem=$Name+'-'+$Stage
$movie=Join-Path $output ($stem+'.mp4')
$concat=Join-Path $output ($stem+'.ffconcat')
$manifest=Join-Path $output ($stem+'.json')
$encodeLog=Join-Path $output ($stem+'-encode.log')
$verifyLog=Join-Path $output ($stem+'-verify.log')
foreach($file in @($movie,$concat,$manifest,$encodeLog,$verifyLog)) { if(Test-Path -LiteralPath $file) { throw ('Choose a new Name; export will not overwrite: '+$file) } }
[IO.File]::WriteAllLines($concat,$lines,[Text.UTF8Encoding]::new($false))
# VFR preserves the source timestamp gaps. There is no -r output conversion, interpolation,
# crop, scale, stabilization, overlay, music, or artificial duplicate final frame.
$encode=@(& $encoder -hide_banner -nostdin -n -f concat -safe 0 -i $concat -map '0:v:0' -an -c:v libx264 -preset medium -crf 18 -pix_fmt yuv420p -fps_mode vfr -enc_time_base '1:1000' -video_track_timescale 1000 -movflags '+faststart' $movie 2>&1)
$encodeExit=$LASTEXITCODE
$encode | Out-File -LiteralPath $encodeLog -Encoding utf8
if($encodeExit -ne 0 -or !(Test-Path -LiteralPath $movie -PathType Leaf)) { throw ('FFmpeg encode failed; see '+$encodeLog) }
# Decode the MP4 and count its real encoded frames. No source frames may be inserted or dropped.
$verify=@(& $encoder -hide_banner -nostdin -i $movie -map '0:v:0' -an -vf showinfo -fps_mode passthrough -f null NUL -progress 'pipe:1' -nostats 2>&1)
$verifyExit=$LASTEXITCODE
$verify | Out-File -LiteralPath $verifyLog -Encoding utf8
$frameLines=@($verify | ForEach-Object {$_.ToString()} | Where-Object {$_ -match '^frame=\s*\d+\s*$'})
$encodedCount=if($frameLines.Count -gt 0){[int]($frameLines[-1] -replace '^frame=\s*','')}else{-1}
if($verifyExit -ne 0 -or $encodedCount -ne $images.Count) { throw ('Decoded frame count differs: source='+$images.Count+', encoded='+$encodedCount+'. Inspect '+$verifyLog) }
$pts=[Collections.Generic.List[double]]::new()
foreach($line in $verify) {
    if($line.ToString() -match '\bn:\s*\d+\s+pts:\s*-?\d+\s+pts_time:([-+0-9.eE]+)') { $pts.Add([double]::Parse($Matches[1],$invariant)) }
}
if($pts.Count -ne $images.Count) { throw ('Could not verify each decoded presentation timestamp; see '+$verifyLog) }
$maxTimestampError=0.0
for($i=0;$i -lt $images.Count;$i++) {
    $expected=[double]$images[$i].realtime-[double]$images[0].realtime
    $maxTimestampError=[Math]::Max($maxTimestampError,[Math]::Abs($pts[$i]-$expected))
}
if($maxTimestampError -gt .002) { throw ('Export did not preserve recorded timing within 2 ms: '+$maxTimestampError) }
$sorted=@($gaps | Sort-Object)
$first=[double]$images[0].realtime;$last=[double]$images[-1].realtime
$result=[ordered]@{
    stage=$Stage
    createdUtc=[DateTime]::UtcNow.ToString('O')
    sourceSequence=$sequence
    sourceSequenceSha256=(Get-FileHash -LiteralPath $sequence -Algorithm SHA256).Hash
    movie=$movie
    movieSha256=(Get-FileHash -LiteralPath $movie -Algorithm SHA256).Hash
    originalFramesPreserved=$true
    frames=$images.Count
    decodedFrames=$encodedCount
    width=$width
    height=$height
    firstSourceRealtime=$first
    lastSourceRealtime=$last
    actualCapturedSpanSeconds=$last-$first
    sampledIntervalSeconds=[ordered]@{minimum=$sorted[0];median=$sorted[[int][Math]::Floor(($sorted.Count-1)/2)];maximum=$sorted[-1]}
    timestampPrecisionSeconds=.001
    verifiedMaximumTimestampErrorSeconds=$maxTimestampError
    audio=$false
    source='Actual composited Windows Player JPEG frames and their recorded realtime values.'
    purpose='Watch the motion sequence at its recorded elapsed-time pace for visual review.'
    limits='Approximately 10 Hz sampled frames, including capture/encoding overhead; not a native-rate video, smoothness test, audio test, or performance measurement. Each frame is held until the next recorded timestamp. No motion interpolation, rescaling, cropping or inserted frames. Final-frame tail is the image input timebase (about 1 ms), not an additional measured interval. H.264 is lossy; original JPEG evidence remains authoritative.'
    markers=@($images | Group-Object marker | ForEach-Object {[ordered]@{name=$_.Name;frames=$_.Count;firstRealtime=[double]$_.Group[0].realtime;lastRealtime=[double]$_.Group[-1].realtime}})
}
$result | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $manifest -Encoding utf8
$result | ConvertTo-Json -Depth 6
