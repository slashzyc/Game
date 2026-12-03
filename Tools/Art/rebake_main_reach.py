"""Only rebake LinZhiyuan Reach, preserve all six other action signatures."""
import bpy,sys,pathlib,json,hashlib,math,datetime
sys.path.insert(0,str(pathlib.Path(__file__).parent))
import build_characters as c
R=c.ROOT; A=c.ART; S=R/'Tools/Art/BlenderSource'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def signature(action):
 return hashlib.sha256(repr([(f.data_path,f.array_index,[(tuple(p.co),p.interpolation) for p in f.keyframe_points]) for f in action.fcurves]).encode()).hexdigest()
other_fbx={p.name:sha(p) for p in (A/'Models').glob('*.fbx') if p.stem!='LinZhiyuan'}
bpy.ops.wm.open_mainfile(filepath=str(S/'LinZhiyuan.blend'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
assert rig.name=='LinZhiyuan',rig.name
before={a.name:signature(a) for a in bpy.data.actions if a.name!='Reach'}
assert len(before)==6,before
bpy.data.actions.remove(bpy.data.actions['Reach'])
c.make_actions(rig,1.75,only=['Reach'])
after={a.name:signature(a) for a in bpy.data.actions if a.name!='Reach'}
assert before==after,'A protected action changed'
rig.animation_data.action=bpy.data.actions['Reach']
samples={}
for frame in [1,20,30,49]:
 bpy.context.scene.frame_set(frame);bpy.context.view_layer.update()
 samples[str(frame)]={name:list(c.bone(rig,name).head) for name in ['Hips','LeftFoot','RightFoot','LeftArm','RightArm','RightHand']}
 samples[str(frame)]['spine_quaternion_wxyz']={name:list(c.bone(rig,name).rotation_quaternion) for name in ['Spine','Spine1','Spine2']}
start=samples['1'];held=samples['20']
fixed={n:max(abs(held[n][i]-start[n][i]) for i in range(3)) for n in ['Hips','LeftFoot','RightFoot']}
assert all(v<1e-5 for v in fixed.values()),fixed
shoulder_delta=[held['RightArm'][i]-start['RightArm'][i] for i in range(3)]
assert shoulder_delta[1]<-.07 and shoulder_delta[2]<-.015,('Spine lean not baked',shoulder_delta)
rig.animation_data.action=bpy.data.actions['Idle'];bpy.context.scene.frame_set(1)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(A/'Models/LinZhiyuan.fbx'),use_selection=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_step=1,bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y',path_mode='RELATIVE',use_mesh_modifiers=True)
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(S/'LinZhiyuan.blend'))
assert all(sha(A/'Models'/n)==v for n,v in other_fbx.items()),'Another FBX changed'
record={'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'scope':'Blender source and FBX export; actual Unity contact validation pending','character':'LinZhiyuan','action':'Reach','duration_seconds':1.6,'spine_bend_degrees':{'Spine':7,'Spine1':5,'Spine2':3},'protected_actions_unchanged':before==after,'protected_action_sha256':before,'other_fbx_unchanged':len(other_fbx),'fixed_bone_max_displacement_m':fixed,'right_shoulder_delta_blender_m':shoulder_delta,'samples':samples}
(A/'Source/ReachPoseAudit.json').write_text(json.dumps(record,indent=2),encoding='utf8')
print('REACH_EXPORTED',json.dumps({k:record[k] for k in ['protected_actions_unchanged','other_fbx_unchanged','fixed_bone_max_displacement_m','right_shoulder_delta_blender_m']}),flush=True)
# Offline pose evidence only: no preview camera/lights are stored in .blend or FBX.
rig.animation_data.action=bpy.data.actions['Reach'];bpy.context.scene.frame_set(20)
c.lab.M={m.name.split('.')[0]:m for m in bpy.data.materials}
c.render_preview('LinZhiyuan_Reach',rig,side=5.5)
print('REACH_PREVIEW_READY',flush=True)
