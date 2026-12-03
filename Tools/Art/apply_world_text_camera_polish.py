"""Apply only the authorized B2 world-text / normal meeting-camera fixes."""
from pathlib import Path
import shutil,datetime,hashlib,json
R=Path(__file__).resolve().parents[2];stamp=datetime.datetime.now().strftime('%Y%m%d-%H%M%S');B=R/'Tools/Art/SceneBackups'/('WorldTextCamera-'+stamp);B.mkdir(parents=True,exist_ok=True)
for rel in ['Tools/Art/ChapterWorldBuilder.body.cs','Assets/SecondPerson/Editor/ChapterWorldBuilder.cs']:
 p=R/rel;shutil.copy2(p,B/p.name)
p=R/'Tools/Art/ChapterWorldBuilder.body.cs';s=p.read_text(encoding='utf8');before=s
changes=[
('WorldText("维护简报","本轮设备记录\\nS-17 / 零点 +0.02\\n校准修正 −0.02\\n操作与委托分别留痕",new Vector3(-5.07f,1.73f,-3.39f),Vector3.forward,.86f,.56f,Ink);','WorldText("维护简报","本轮设备记录\\nS-17 / 零点 +0.02\\n校准修正 −0.02\\n操作与委托留痕",new Vector3(-5.13f,1.73f,-3.39f),Vector3.forward,.74f,.56f,new Color(.82f,.80f,.68f));'),
('WorldText("边界图注","已有观测覆盖\\n292—302 K\\n\\n空白格 = 尚未充分测试",new Vector3(-6.4f,1.85f,-3.83f),Vector3.back,1.2f,.62f,Ink);','WorldText("边界图注","已有观测覆盖\\n292—302 K\\n空白格：\\n尚未充分测试",new Vector3(-6.17f,1.85f,-3.83f),Vector3.back,.74f,.48f,new Color(.82f,.80f,.68f));'),
('Vector3.right,.86f,.28f,Ink);','Vector3.right,.86f,.28f,new Color(.008f,.012f,.014f));'),
('Vector3.up,.25f,.34f,Ink,','Vector3.up,.25f,.34f,new Color(.008f,.012f,.014f),'),
('Vector3.back,2.56f,1.42f,Ink,','Vector3.back,2.56f,1.42f,new Color(.008f,.012f,.014f),'),
('Vector3.up,.252f,.36f,Ink);','Vector3.up,.252f,.36f,new Color(.008f,.012f,.014f));'),
('WorldPoint("会议机位",new Vector3(8.2f,1.85f,4.6f))','WorldPoint("会议机位",new Vector3(8.2f,1.85f,8.7f))'),
('WorldPoint("会议焦点",new Vector3(5.9f,1.1f,7.3f))','WorldPoint("会议焦点",new Vector3(6.45f,1.03f,6.70f))')]
for old,new in changes:
 assert s.count(old)==1,(old,s.count(old));s=s.replace(old,new,1)
# Guard the two intentionally unchanged groups.
assert next(x for x in before.splitlines() if 'chapter.noticeText=WorldText' in x)==next(x for x in s.splitlines() if 'chapter.noticeText=WorldText' in x)
assert before.count('Readout')==s.count('Readout')
assert 'for(int i=0;i<13;i++)Box("边界观测点"' in s
p.write_text(s,encoding='utf8')
record={'backup':str(B),'changed_calls':len(changes),'scope':'Two corkboard columns; four light-surface text calls; meeting camera + look anchors only','notice_unchanged':True,'readout_unchanged':True,'boundary_13_points_preserved':True,'body_sha256':hashlib.sha256(p.read_bytes()).hexdigest()}
(R/'Evidence/Chapter/Visual/world-text-camera-source-fix.json').write_text(json.dumps(record,ensure_ascii=False,indent=2),encoding='utf8')
print('WORLD_TEXT_CAMERA_BODY_READY',B)
