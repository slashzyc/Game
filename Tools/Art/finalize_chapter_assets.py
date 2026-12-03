from pathlib import Path
import json,shutil,time
R=Path(__file__).resolve().parents[2];A=R/'Assets/SecondPerson/Art';B=R/'Tools/Art/SceneBackups'/time.strftime('%Y%m%d-%H%M%S');B.mkdir(parents=True,exist_ok=True)
for rel in ['Assets/SecondPerson/Editor/ChapterWorldBuilder.cs','Tools/Art/ChapterWorldBuilder.body.cs','Assets/SecondPerson/Art/Source/UnityMaterials.json','Tools/Art/build_chapter_characters.py']:
 p=R/rel
 if p.exists():shutil.copy2(p,B/p.name)
p=R/'Tools/Art/ChapterWorldBuilder.body.cs';s=p.read_text(encoding='utf-8-sig')
for a,b in [('plate.transform.right*(-.46f)','(Quaternion.LookRotation(-normal)*Vector3.right)*(-.46f)'),('new Vector3(-1.411f,1.56f,5.53f)','new Vector3(-1.411f,1.56f,4.67f)'),('new Vector3(-4,2.6f,10.65f)','new Vector3(-6.85f,2.6f,10.65f)'),('new Vector3(-5.93f,1.73f,-3.39f)','new Vector3(-5.07f,1.73f,-3.39f)'),('new Vector3(-5.2f,1.85f,-3.83f)','new Vector3(-6.4f,1.85f,-3.83f)'),('new Vector3(7.74f,1.82f,3.39f)','new Vector3(6.46f,1.82f,3.39f)'),('new Vector3(6.98f,2.22f,10.51f)','new Vector3(4.42f,2.22f,10.51f)')]:
 assert a in s,a;s=s.replace(a,b)
p.write_text(s,encoding='utf8')
# Reusable merge preserves scalar roughness; no roughness map dependency.
records=json.loads((A/'Source/UnityMaterials.json').read_text())['materials'];out={x['name']:x for x in records}
for name in ['Director','Reviewer']:
 p=A/'Source'/(name+'_Materials.json')
 for d in json.loads(p.read_text()):
  ts=d.get('textures',{});cut=any(k in d['name'].lower() for k in ['short04','bob01','bob02','eyebrow','eyelash'])
  out[d['name']]=dict(name=d['name'],baseColor=d['baseColor'],metallic=d['metallic'],roughness=d['roughness'],baseColorTexture=ts.get('Base Color',''),normalTexture=next((v for v in ts.values() if 'normal' in v.lower()),''),alphaClip=cut,emission=0)
for d in json.loads((A/'Source/ChapterMaterials.json').read_text())['materials']:out[d['name']]=d
for d in out.values():
 for k in ['baseColorTexture','normalTexture']:
  assert not d.get(k) or (A/'Textures'/d[k]).exists(),(d['name'],k,d.get(k))
(A/'Source/UnityMaterials.json').write_text(json.dumps({'materials':list(out.values())},ensure_ascii=False,indent=2),encoding='utf8');print('Material manifest records',len(out))
