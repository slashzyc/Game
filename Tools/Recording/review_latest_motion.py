from pathlib import Path
import json,subprocess,math,statistics
from PIL import Image,ImageDraw
root=Path('D:/UNITY/SecondPersonUnity')
source=root/'Evidence/Recordings/Input/locomotion-revised-20261203-030447-962.json'
r=json.loads(source.read_text(encoding='utf-8-sig'))
out=Path(r['movie']).with_suffix('')
out=out.parent/(out.name+'-verification')
frames=out/'continuous-6fps';frames.mkdir(exist_ok=True)
ffmpeg=next(Path('D:/UNITY/Tools/Media/Python/imageio_ffmpeg/binaries').glob('*.exe'))
cmd=[str(ffmpeg),'-hide_banner','-loglevel','error','-y','-i',r['movie'],'-t','15','-vf','fps=6,crop=480:720:700:340','-frames:v','90',str(frames/'f%03d.png')]
p=subprocess.run(cmd,capture_output=True,text=True,timeout=90);(out/'continuous-extraction.log').write_text(p.stderr,encoding='utf-8')
assert p.returncode==0,p.stderr
files=sorted(frames.glob('f*.png'));sheets=[]
for start in range(0,len(files),18):
 chunk=files[start:start+18];canvas=Image.new('RGB',(6*240,3*384),(22,25,27));draw=ImageDraw.Draw(canvas)
 for j,file in enumerate(chunk):
  im=Image.open(file).convert('RGB').resize((240,360))
  x=(j%6)*240;y=(j//6)*384
  canvas.paste(im,(x,y+24));draw.text((x+5,y+5),f'{(start+j)/6:.3f}s | actual Game View',(225,230,230))
 sheet=out/f'continuous-sheet-{start//18+1:02d}.jpg';canvas.save(sheet,quality=94);sheets.append(str(sheet))
def vecdist(a,b):return math.hypot(a['x']-b['x'],a['z']-b['z'])
records=[]
for item in r['records']:
 if 'input' not in item:continue
 ss=item['input'].get('samples',[]);ss=ss if isinstance(ss,list) else [ss]
 if not ss:continue
 steady=[s for s in ss if s['actualSpeed']>1.35 and not s.get('turningInPlace',False)]
 records.append(dict(name=item['name'],firstFrame=ss[0]['frame'],lastFrame=ss[-1]['frame'],sampleCount=len(ss),
  minSpeed=min(s['actualSpeed'] for s in ss),maxSpeed=max(s['actualSpeed'] for s in ss),
  steadyMeanSpeed=statistics.mean(s['actualSpeed'] for s in steady) if steady else None,
  maxAbsTurnRate=max(abs(s['turnRate']) for s in ss),turningFrames=sum(s.get('turningInPlace',False) for s in ss),
  animationTimeRange=[ss[0]['animationTime'],ss[-1]['animationTime']],
  leftYRange=[min(s['leftFoot']['y'] for s in ss),max(s['leftFoot']['y'] for s in ss)],
  rightYRange=[min(s['rightFoot']['y'] for s in ss),max(s['rightFoot']['y'] for s in ss)],
  rootPath=sum(vecdist(a['position'],b['position']) for a,b in zip(ss,ss[1:])),
  frameDts=sorted(set(round(s['dt'],7) for s in ss)),footsteps=len(item['input'].get('footsteps',[]))))
result=dict(source=str(source),movie=r['movie'],records=records,sheets=sheets,
 note='Decoded frames cropped only for visual review; source movie unchanged. Bone Y is ankle/foot joint, not shoe sole. Recorder constant 30 fps is not runtime performance.')
(out/'motion-metrics.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(result,ensure_ascii=False,indent=2))
