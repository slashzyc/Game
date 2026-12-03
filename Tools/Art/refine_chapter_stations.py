from pathlib import Path
import shutil,time
R=Path(__file__).resolve().parents[2];p=R/'Tools/Art/ChapterWorldBuilder.body.cs';b=R/'Tools/Art/SceneBackups'/time.strftime('%Y%m%d-%H%M%S');b.mkdir(parents=True,exist_ok=True);shutil.copy2(p,b/p.name)
s=p.read_text(encoding='utf8')
for a,c in [('new Vector3(.65f,0,1.05f)','new Vector3(.65f,0,.92f)'),('new Vector3(.65f,.81f,.43f)','new Vector3(.65f,.81f,.50f)'),('new Vector3(.35f,0,.78f)','new Vector3(.35f,0,.74f)'),('new Vector3(.35f,.787f,.16f)','new Vector3(.35f,.787f,.30f)'),('new Vector3(0,0,1.1f)','new Vector3(0,0,.73f)'),('new Vector3(0,0,.88f)','new Vector3(0,0,.65f)')]:
 assert a in s,a;s=s.replace(a,c)
p.write_text(s,encoding='utf8')
