from pathlib import Path
import shutil,time
R=Path(__file__).resolve().parents[2];p=R/'Tools/Art/ChapterWorldBuilder.body.cs';B=R/'Tools/Art/SceneBackups'/time.strftime('%Y%m%d-%H%M%S');B.mkdir(parents=True,exist_ok=True);shutil.copy2(p,B/p.name);s=p.read_text(encoding='utf8')
for a,b in [('new Vector3(-5.5f,0,5.1f)','new Vector3(-5.5f,0,5.65f)'),('new Vector3(-5.9f,0,2.6f)','new Vector3(-3.35f,0,2.6f)'),('new Vector3(5.15f,0,2.65f),155','new Vector3(5.15f,0,2.65f),90'),('new Vector3(7.5f,0,9.6f),210','new Vector3(7.5f,0,9.6f),240')]:
 assert a in s,a;s=s.replace(a,b)
p.write_text(s,encoding='utf8')
