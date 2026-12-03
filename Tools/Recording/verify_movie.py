"""Decode and inspect an actual Recorder movie. Never fabricates a gameplay clip."""
from pathlib import Path
import argparse, subprocess, re, json, hashlib, datetime

p=argparse.ArgumentParser()
p.add_argument('movie',type=Path)
a=p.parse_args()
movie=a.movie.resolve()
workspace=Path(r'D:\UNITY').resolve()
if not movie.is_relative_to(workspace) or not movie.is_file():
 raise SystemExit('Choose an existing movie inside D:\\UNITY')
ffmpeg=next(Path(r'D:\UNITY\Tools\Media\Python\imageio_ffmpeg\binaries').glob('*.exe'))
out=movie.parent/(movie.stem+'-verification')
out.mkdir(exist_ok=True)
def run(args,limit=180):
 r=subprocess.run([str(ffmpeg),'-hide_banner',*args],capture_output=True,text=True,encoding='utf-8',errors='replace',timeout=limit)
 return r
meta=run(['-i',str(movie)])
(out/'streams.txt').write_text(meta.stderr,encoding='utf-8')
duration=re.search(r'Duration:\s*(\d+):(\d+):(\d+(?:\.\d+)?)',meta.stderr)
seconds=sum(float(v)*scale for v,scale in zip(duration.groups(),[3600,60,1])) if duration else None
video=next((s.strip() for s in meta.stderr.splitlines() if 'Video:' in s),'')
audio=next((s.strip() for s in meta.stderr.splitlines() if 'Audio:' in s),'')
decode=run(['-v','error','-i',str(movie),'-map','0:v:0','-f','null','-'])
(out/'decode.txt').write_text(decode.stderr,encoding='utf-8')
frames=[]
if seconds:
 for index,t in enumerate([min(2,seconds*.1),seconds*.20,seconds*.40,seconds*.60,seconds*.80,max(0,seconds-1)]):
  target=out/f'frame-{index+1:02d}-{t:05.1f}s.png'
  r=run(['-y','-ss',str(t),'-i',str(movie),'-frames:v','1','-update','1',str(target)])
  frames.append({'seconds':t,'file':str(target),'exists':target.exists(),'exitCode':r.returncode})
volume=None
if audio:
 r=run(['-i',str(movie),'-vn','-af','volumedetect','-f','null','-'])
 (out/'audio-volume.txt').write_text(r.stderr,encoding='utf-8')
 found=re.search(r'max_volume:\s*([\d.+-]+) dB',r.stderr)
 volume=float(found.group(1)) if found else None
result=dict(checkedUtc=datetime.datetime.now(datetime.timezone.utc).isoformat(),source=str(movie),bytes=movie.stat().st_size,sha256=hashlib.sha256(movie.read_bytes()).hexdigest(),durationSeconds=seconds,videoStream=video,audioStream=audio,audioPeakDb=volume,decodeExitCode=decode.returncode,decodeErrors=decode.stderr.strip(),sampleFrames=frames,scope='Actual media decoding/stream inspection. Sampled frames still need visual review; audio peak does not establish subjective sound quality.')
(out/'verification.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(result,ensure_ascii=False,indent=2))
if decode.returncode or not video or not seconds: raise SystemExit(1)
