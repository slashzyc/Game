from pathlib import Path
import json,shutil,time
R=Path(__file__).resolve().parents[2];B=R/'Tools/Art/SceneBackups'/time.strftime('%Y%m%d-%H%M%S');B.mkdir(parents=True,exist_ok=True)
for rel in ['Tools/Art/ChapterWorldBuilder.body.cs','Tools/Art/merge_chapter_materials.py','Tools/Art/export_unity_material_manifest.py','Assets/SecondPerson/Art/Source/UnityMaterials.json']:
 p=R/rel;shutil.copy2(p,B/p.name)
p=R/'Tools/Art/ChapterWorldBuilder.body.cs';s=p.read_text(encoding='utf8')
for old,new in [('new Color(.37f,.43f,.44f)','new Color(.43f,.48f,.49f)'),('new Color(.23f,.27f,.28f)','new Color(.29f,.34f,.35f)'),('new Color(.12f,.13f,.13f)','new Color(.16f,.17f,.17f)'),('new Color(.81f,.9f,1),3,7,LightType.Spot,s==1)','new Color(.81f,.9f,1),3.6f,7,LightType.Spot,s==1)'),('l.spotAngle=112;','l.spotAngle=132;')]:
 assert old in s,old;s=s.replace(old,new)
needle=' static void Corridor()'
insert=''' static void WindowLight(float z,string name)
 {
  var light=LightAt(name+"窗侧漫射光",new Vector3(9.32f,2.32f,z),new Color(.78f,.87f,1),6.0f,8.0f,LightType.Spot,true);
  light.transform.rotation=Quaternion.LookRotation(new Vector3(-4.0f,-1.0f,0));light.spotAngle=135;light.innerSpotAngle=112;light.shadowStrength=.45f;light.shadowBias=.035f;light.shadowNormalBias=.25f;
 }
'''
s=s.replace(needle,insert+needle,1)
needle='ExteriorWindowWall(9.7f,3.6f,10.8f,7.5f,"会议室窗");'
assert needle in s;s=s.replace(needle,needle+'WindowLight(1,"办公室");WindowLight(7.5f,"会议室");',1)
p.write_text(s,encoding='utf8')
# The connected Blender image replaces the Principled default color; Unity must not multiply by .5.
p=R/'Tools/Art/merge_chapter_materials.py';s=p.read_text(encoding='utf8');needle="for d in out.values():\n for k in ['baseColorTexture','normalTexture']:"
replacement="for d in out.values():\n if d.get('baseColorTexture') and not d['name'].startswith(('SP_','CH_')):d['baseColor']=[1,1,1,1]\n for k in ['baseColorTexture','normalTexture']:"
assert needle in s;s=s.replace(needle,replacement);p.write_text(s,encoding='utf8')
p=R/'Tools/Art/export_unity_material_manifest.py';s=p.read_text(encoding='utf8');s=s.replace("'baseColor':d['baseColor']","'baseColor':([1,1,1,1] if textures.get('Base Color','') else d['baseColor'])");p.write_text(s,encoding='utf8')
