"""Flatten Blender manifests to a JsonUtility-compatible material array."""
import json,pathlib
ROOT=pathlib.Path(__file__).resolve().parents[2];ART=ROOT/'Assets/SecondPerson/Art'
result={}
for name in ['LinZhiyuan','Assistant']:
    path=ART/'Source'/(name+'_Materials.json');entries=json.loads(path.read_text(encoding='utf8'))
    for d in entries:
        cutout=any(k in d['name'].lower() for k in ['short01','ponytail01','eyebrow','eyelash','high-poly'])
        d['alphaClip']=cutout
        textures=d.get('textures',{})
        result[d['name']]={'name':d['name'],'baseColor':([1,1,1,1] if textures.get('Base Color','') else d['baseColor']),'metallic':d['metallic'],'roughness':d['roughness'],'baseColorTexture':textures.get('Base Color',''),'normalTexture':next((v for v in textures.values() if 'normal' in v.lower()),''),'alphaClip':cutout}
    path.write_text(json.dumps(entries,ensure_ascii=False,indent=2),encoding='utf8')
for d in json.loads((ART/'Source/PropMaterials.json').read_text(encoding='utf8')):
    result[d['name']]={'name':d['name'],'baseColor':([1,1,1,1] if textures.get('Base Color','') else d['baseColor'])+[d['alpha']],'metallic':d['metallic'],'roughness':d['roughness'],'baseColorTexture':d.get('baseColorTexture',''),'normalTexture':'','alphaClip':False,'emission':d.get('emission',0)}
for d in result.values():
    for key in ['baseColorTexture','normalTexture']:
        assert not d[key] or (ART/'Textures'/d[key]).exists(),(d['name'],d[key])
(ART/'Source/UnityMaterials.json').write_text(json.dumps({'materials':list(result.values())},ensure_ascii=False,indent=2),encoding='utf8')
print('JsonUtility material records:',len(result))
