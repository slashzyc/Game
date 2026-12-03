import bpy,pathlib,json,hashlib
R=pathlib.Path(__file__).resolve().parents[2];S=R/'Assets/SecondPerson/Art/Source'
backup=sorted((R/'Tools/Art/ContactFixBackups').glob('*/LinZhiyuan.fbx'))[-1]
def read(path):
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 for a in list(bpy.data.actions):bpy.data.actions.remove(a)
 bpy.ops.import_scene.fbx(filepath=str(path),use_anim=True)
 return {a.name.split('|')[-1]:hashlib.sha256(repr(sorted([(f.data_path,f.array_index,[(tuple(p.co),p.interpolation) for p in f.keyframe_points]) for f in a.fcurves])).encode()).hexdigest() for a in bpy.data.actions}
before=read(backup);after=read(R/'Assets/SecondPerson/Art/Models/LinZhiyuan.fbx')
comparison={n:before[n]==after[n] for n in before}
assert comparison['Reach']==False,comparison
assert all(equal for n,equal in comparison.items() if n!='Reach'),comparison
p=S/'ReachPoseAudit.json';d=json.loads(p.read_text());d['fbx_readback_clip_unchanged']=comparison;d['fbx_readback_protected_clip_sha256']={n:after[n] for n in after if n!='Reach'};p.write_text(json.dumps(d,indent=2),encoding='utf8')
print('EXPORTED_FBX_CLIP_PROTECTION',comparison,flush=True)
