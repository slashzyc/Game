from pathlib import Path
import json,shutil
R=Path(__file__).resolve().parents[2];A=R/'Assets/SecondPerson/Art'
records=json.loads((A/'Source/UnityMaterials.json').read_text())['materials'];out={x['name']:x for x in records}
for name in ['Director','Reviewer']:
 p=A/'Source'/(name+'_Materials.json')
 for d in json.loads(p.read_text()):
  ts=d.get('textures',{});cut=any(k in d['name'].lower() for k in ['short04','short03','bob01','bob02','eyebrow','eyelash','high-poly'])
  out[d['name']]=dict(name=d['name'],baseColor=d['baseColor'],metallic=d['metallic'],roughness=d['roughness'],baseColorTexture=ts.get('Base Color',''),normalTexture=next((v for v in ts.values() if 'normal' in v.lower()),''),alphaClip=cut,emission=0)
for d in json.loads((A/'Source/ChapterMaterials.json').read_text())['materials']:out[d['name']]=d
for d in out.values():
 if d.get('baseColorTexture') and not d['name'].startswith(('SP_','CH_')):d['baseColor']=[1,1,1,1]
 for k in ['baseColorTexture','normalTexture']:
  assert not d.get(k) or (A/'Textures'/d[k]).exists(),(d['name'],k,d.get(k))
(A/'Source/UnityMaterials.json').write_text(json.dumps({'materials':list(out.values())},ensure_ascii=False,indent=2),encoding='utf8');print('Material manifest records',len(out))
