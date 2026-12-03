"""Update final asset hashes, source/license inventory and explicit ready marker after FBX audit."""
from pathlib import Path
import json,hashlib,csv,shutil,time,datetime
R=Path(__file__).resolve().parents[2];A=R/'Assets/SecondPerson/Art';S=A/'Source';B=R/'Tools/Art/BeforeChapterFinal'
for p in [A/'README.md',A/'ASSET_LICENSES.csv',S/'FinalAssetHashes.json',S/'ART_READY.txt']:
 if p.exists() and not (B/p.name).exists():shutil.copy2(p,B/p.name)
audit=json.loads((S/'FBXReadbackAudit.json').read_text());assert len(audit)==27,len(audit)
for a in audit:
 assert a['finite_vertices'] and a['materials_present'] and a['mesh_uv_count']==a['meshes'],a['file']
 if a['rig_bones']:
  assert a['rig_bones']==64 and all(any(n in q for q in a['animation_names']) for n in ['Idle','Walk','Inspect','Reach','Terminal','Turn','Gesture']),a['file']
 else:assert a['unity_placement_root_identity_verified'],a['file']
 p=S/(Path(a['file']).stem+'.json')
 if p.exists():
  d=json.loads(p.read_text());d['final_import_bounds_min_blender']=a['bounds_min_blender'];d['final_import_bounds_max_blender']=a['bounds_max_blender'];p.write_text(json.dumps(d,ensure_ascii=False,indent=2),encoding='utf8')
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
(S/'FinalAssetHashes.json').write_text(json.dumps([dict(name=p.name,bytes=p.stat().st_size,sha256=sha(p)) for p in sorted((A/'Models').glob('*.fbx'))],indent=2),encoding='utf8')
files=list((A/'Models').glob('*.fbx'))+list((A/'Textures').glob('*.png'))+list((R/'Tools/Art/BlenderSource').glob('*.blend'))
(S/'ChapterAssetHashes.json').write_text(json.dumps([dict(path=str(p.relative_to(R)).replace('\\','/'),bytes=p.stat().st_size,sha256=sha(p)) for p in sorted(files)],indent=2),encoding='utf8')
with (A/'ASSET_LICENSES.csv').open(encoding='utf-8-sig',newline='') as f:rows=list(csv.DictReader(f))
known={r['asset'] for r in rows};newprops=['OfficeDesk','OfficeChair','ConferenceTable','ArchiveShelf','ControlConsole','WaterDispenser','CorkBoard','ProjectionScreen','UtilityCart','DoorLeaf','WallControlPanel','BookStack','SampleTray','WaitingBench','PendantLight']
for n in newprops:
 if n not in known:rows.append(dict(asset=n,source='Original mesh by build_chapter_assets.py',source_url='',license='Project original',notes='Real bevelled mesh; editable Blender source; original CH PBR maps'))
for n in ['Director','Reviewer']:
 if n not in known:rows.append(dict(asset=n,source='Official MakeHuman system assets via MPFB2',source_url='https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html',license='CC0-1.0',notes='Complete rigged adult human; project-authored clothing recolor, ID badge, hair adjustment and seven animation clips'))
with (A/'ASSET_LICENSES.csv').open('w',encoding='utf-8',newline='') as f:
 w=csv.DictWriter(f,fieldnames=['asset','source','source_url','license','notes']);w.writeheader();w.writerows(rows)
for sub,n in [('clothes','male_elegantsuit01'),('clothes','female_elegantsuit01'),('hair','short04'),('hair','short03'),('skins','old_asian_male'),('skins','middleage_asian_female')]:
 for ext in ['.mhclo','.mhmat']:
  for p in (R.parent/'Tools/makehuman-assets'/sub).rglob(n+ext):shutil.copy2(p,A/'Licenses'/('Chapter_'+p.name))
readme=A/'README.md';old=readme.read_text(encoding='utf-8-sig');old=old.replace('# 实验室代表场景三维资源','# 第一章三维资源与六区场景')
intro='''
当前完整章节资源为27个FBX：23个真实道具网格和4个Humanoid（林致远、陈岚、负责人沈衡、评审许遥），外置贴图与67条材质记录。15件新增家具含办公桌椅、会议桌、档案架、双屏控制台、饮水机、软木板、投影幕、清洁推车、实体门、墙面控制板、书册、样本托盘、等候椅及吊灯。正文下方早期实验室表格保留为子集说明。

完整场景生成入口是 `SecondPerson.EditorTools.ChapterWorldBuilder.Build`，保存 `Scenes/ChapterOne.unity` 与 `Prefabs/ChapterOne.prefab`。已有场景不会被Build覆盖；Rebuild先备份。六区通过中央走廊相连，实验室和控制室另有直接维护门形成环路，24基础热点+3NPC+实验室物理门共28交互。所有地面y=0连续，门净宽约1.4m。

模型/贴图完整性与根单位由 `Source/FBXReadbackAudit.json` 校验；这份检查使用Blender导入器，不能替代实际Unity验证。`ChapterTurnAudit.json`记录四人1.2秒交替短步和未修改Walk关键帧；World heading由运行时控制，仍需实机观察转向接触。`ChapterAssetHashes.json`包含模型、贴图和可编辑源文件的SHA256。新负责人和评审离线图明确标注“BLENDER ASSET PREVIEW - NOT UNITY GAMEPLAY”。实际Unity结果以工程Evidence/Chapter目录和主代理审计为准。

完整生成配方：原lab生成器→freeze_character_macros→generate_chapter_textures→build_chapter_assets→build_chapter_characters→refine_reviewer_fringe→rebake_chapter_turn→finalize_chapter_meshes→merge_chapter_materials→audit_fbx→finalize_chapter_delivery。所有输出均在D盘工程内。旧 `LaboratoryAssembly.blend` 仍只是原代表场景离线装配，并非六区Unity场景。

'''
idx=old.find('\n');readme.write_text(old[:idx+1]+intro+old[idx+1:],encoding='utf8')
ready=datetime.datetime.now(datetime.timezone.utc).isoformat()+'\n27 FBX / 23 static unit roots / 4 rigs with 64 bones and 7 clips.\n23 original/static assets + 4 CC0-based adult characters.\nFinal materials/textures external; Blender readback passed; Unity runtime validation owned by root.\n'
(S/'ART_READY.txt').write_text(ready,encoding='utf8');(S/'CHAPTER_ART_READY.txt').write_text(ready,encoding='utf8')
print('FINAL_CHAPTER_ART_READY',len(audit),'FBX;',len(files),'hashed files; 4 humanoids; all meshes have UV/materials')
