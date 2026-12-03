import bpy,pathlib,json,hashlib,math
R=pathlib.Path(__file__).resolve().parents[2];S=R/'Assets/SecondPerson/Art/Source';backup=sorted((R/'Tools/Art/ContactFixBackups').glob('*/LinZhiyuan.fbx'))[-1]
def read(path):
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 for a in list(bpy.data.actions):bpy.data.actions.remove(a)
 bpy.ops.import_scene.fbx(filepath=str(path),use_anim=True)
 return {a.name.split('|')[-1]:{f.data_path+'#'+str(f.array_index):[(float(p.co.x),float(p.co.y)) for p in f.keyframe_points] for f in a.fcurves} for a in bpy.data.actions}
before=read(backup);after=read(R/'Assets/SecondPerson/Art/Models/LinZhiyuan.fbx');comparison={}
for n in before:
 b,a=before[n],after[n];assert b.keys()==a.keys(),n
 diffs=[]
 for k in b:
  assert len(b[k])==len(a[k]),(n,k)
  for bp,ap in zip(b[k],a[k]):
   assert bp[0]==ap[0]
   diffs.append((abs(bp[1]-ap[1]),k,bp,ap))
 diffs.sort(reverse=True)
 comparison[n]={'maximum_absolute_delta':diffs[0][0],'changed_samples':sum(v[0]!=0 for v in diffs),'samples_over_1e_5':sum(v[0]>1e-5 for v in diffs),'largest':diffs[:3]}
print('CLIP_COMPARISON',json.dumps(comparison),flush=True)
(S/'ReachExportComparison.json').write_text(json.dumps(comparison,indent=2),encoding='utf8')
