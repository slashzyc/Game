from pathlib import Path
import json,math,statistics
root=Path('D:/UNITY/SecondPersonUnity')
p=root/'Evidence/Recordings/Input/locomotion-revised-20261203-030447-962.json'
r=json.loads(p.read_text(encoding='utf-8-sig'));out=root/'Evidence/Recordings/SecondPerson_GameView_20261203_030455_043-verification'
records=[]
for it in r['records']:
 if 'input' not in it:continue
 ss=it['input'].get('samples',[])
 if len(ss)<2:continue
 a=[]
 for x,y in zip(ss,ss[1:]):
  if y['frame']!=x['frame']+1:continue
  a.append(dict(frame=y['frame'],leftDy=abs(x['leftFoot']['y']-y['leftFoot']['y']),rightDy=abs(x['rightFoot']['y']-y['rightFoot']['y']),
   yawDelta=abs((y['visualYaw']-x['visualYaw']+180)%360-180)))
 if 'turn' in it['name'] or 'reverse' in it['name']:
  records.append(dict(name=it['name'],consecutivePairs=len(a),maxLeftDy=max(x['leftDy'] for x in a) if a else None,maxRightDy=max(x['rightDy'] for x in a) if a else None,maxYawDelta=max(x['yawDelta'] for x in a) if a else None,largestVerticalPair=sorted(a,key=lambda x:max(x['leftDy'],x['rightDy']),reverse=True)[:3]))
stance=[]
for it in r['records']:
 if it['name'] not in ['walk forward for 3 captured seconds','reverse and walk for 3 captured seconds','fast walk for 3 captured seconds']:continue
 ss=it['input']['samples'];expected=1.8 if 'fast' in it['name'] else 1.4
 for foot in ['leftFoot','rightFoot']:
  steady=[x for x in ss if abs(x['actualSpeed']-expected)<.01 and not x['turningInPlace']]
  if not steady:continue
  low=min(x[foot]['y'] for x in steady);groups=[];g=[]
  for x in ss:
   ok=abs(x['actualSpeed']-expected)<.01 and not x['turningInPlace'] and x[foot]['y']<=low+.012
   if ok and (not g or x['frame']==g[-1]['frame']+1):g.append(x)
   else:
    if len(g)>=3:groups.append(g)
    g=[x] if ok else []
  if len(g)>=3:groups.append(g)
  for g in groups:
   pts=[(x[foot]['x'],x[foot]['z']) for x in g]
   dist=lambda a,b:math.hypot(a[0]-b[0],a[1]-b[1])
   stance.append(dict(operation=it['name'],foot=foot,frames=[g[0]['frame'],g[-1]['frame']],sampleCount=len(g),seconds=(g[-1]['frame']-g[0]['frame'])/30,maxXZSpan=max(dist(a,b) for a in pts for b in pts),netXZ=dist(pts[0],pts[-1]),yLimit=low+.012))
result=dict(turnTransitions=records,lowFootCandidates=stance,
 caveat='Low-foot candidates from humanoid joint position: threshold minimum+12mm; not shoe sole tracking or contact certification. Foot roll changes ankle location. Consecutive 30fps samples only.')
(out/'motion-foot-and-turn-review.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
print(json.dumps(result,indent=2))