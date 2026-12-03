from pathlib import Path
import json,hashlib,datetime,shutil
R=Path(__file__).resolve().parents[2];A=R/'Assets/SecondPerson/Art';S=A/'Source';backup=sorted((R/'Tools/Art/ContactFixBackups').iterdir())[-1]
for p in [A/'README.md',S/'FinalAssetHashes.json',S/'ChapterAssetHashes.json',S/'ART_READY.txt',S/'CHAPTER_ART_READY.txt']:
 if p.exists() and not (backup/p.name).exists():shutil.copy2(p,backup/p.name)
audit=json.loads((S/'FBXReadbackAudit.json').read_text());reach=json.loads((S/'ReachPoseAudit.json').read_text());assert len(audit)==27
assert reach['protected_actions_unchanged'] and reach['other_fbx_unchanged']==26
assert all(v for n,v in reach['fbx_readback_clip_unchanged'].items() if n!='Reach')
for a in audit:
 assert a['finite_vertices'] and a['materials_present'] and a['mesh_uv_count']==a['meshes'],a['file']
 if a['rig_bones']:assert a['rig_bones']==64 and len(a['animation_names'])==7,a['file']
 else:assert a['unity_placement_root_identity_verified'],a['file']
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
(S/'FinalAssetHashes.json').write_text(json.dumps([dict(name=p.name,bytes=p.stat().st_size,sha256=sha(p)) for p in sorted((A/'Models').glob('*.fbx'))],indent=2),encoding='utf8')
files=list((A/'Models').glob('*.fbx'))+list((A/'Textures').glob('*.png'))+list((R/'Tools/Art/BlenderSource').glob('*.blend'))
(S/'ChapterAssetHashes.json').write_text(json.dumps([dict(path=p.relative_to(R).as_posix(),bytes=p.stat().st_size,sha256=sha(p)) for p in sorted(files)],indent=2),encoding='utf8')
p=A/'README.md';s=p.read_text(encoding='utf8');marker='`ReachPoseAudit.json`'
if marker not in s:
 s=s.replace('完整生成配方：','2026-12-01 实际接触修复：主角 Reach 增加 15° 腰脊前倾，髋部/双脚不下沉；`ReachPoseAudit.json` 校验其余六段源动作及导出后FBX动作逐帧哈希未变化，另外26个FBX未变。传感器实体托座移至桌前缘，已实测旧站姿腕距0.140米；最终新动画的拿取、插入、供电与签字结果仍以实际Unity回归为准。备用电源放在有实体桌面的维护台上，站位仍为地面。\n\n完整生成配方：',1)
 s=s.replace('→merge_chapter_materials→audit_fbx','→merge_chapter_materials→rebake_main_reach→audit_fbx',1);p.write_text(s,encoding='utf8')
ready=datetime.datetime.now(datetime.timezone.utc).isoformat()+'\nCONTACT FIX ASSET READY: LinZhiyuan Reach spine 15 degrees; all six other source/FBX actions unchanged; other 26 FBX unchanged.\n27 FBX readback passed: 23 static identity roots, 4 rigs with 64 bones / 7 actions; external textures/materials preserved.\nBuilder sensor/socket/power desk/board/camera configuration persisted; actual Unity regression owned by root.\n'
for n in ['ART_READY.txt','CHAPTER_ART_READY.txt']:(S/n).write_text(ready,encoding='utf8')
print('CONTACT_FINAL_READY',len(audit),'FBX',len(files),'asset hashes')
