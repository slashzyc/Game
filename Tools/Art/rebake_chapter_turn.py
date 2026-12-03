"""Rebake only Turn. Walk keyframes must remain byte-signature identical."""
import bpy,sys,pathlib,shutil,json,hashlib
sys.path.insert(0,str(pathlib.Path(__file__).parent))
import build_characters as c
R=c.ROOT;A=c.ART;S=R/'Tools/Art/BlenderSource';B=R/'Tools/Art/BeforeChapterFinal';B.mkdir(parents=True,exist_ok=True)
def signature(action):
 return hashlib.sha256(repr([(f.data_path,f.array_index,[(tuple(p.co),p.interpolation) for p in f.keyframe_points]) for f in action.fcurves]).encode()).hexdigest()
records=[]
for name,height in [('LinZhiyuan',1.75),('Assistant',1.66),('Director',1.75),('Reviewer',1.66)]:
 for p in [S/(name+'.blend'),A/'Models'/(name+'.fbx')]:
  dest=B/('preTurn_'+p.name)
  if not dest.exists():shutil.copy2(p,dest)
 bpy.ops.wm.open_mainfile(filepath=str(S/(name+'.blend')))
 rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');walk=bpy.data.actions.get('Walk');before=signature(walk)
 for action in list(bpy.data.actions):
  if action.name=='Turn':bpy.data.actions.remove(action)
 c.make_actions(rig,height,only=['Turn']);assert before==signature(walk),'Walk was changed'
 turn=bpy.data.actions.get('Turn');rig.animation_data.action=turn;feet={s:[] for s in ['Left','Right']}
 for frame in range(1,38):
  bpy.context.scene.frame_set(frame);bpy.context.view_layer.update()
  for side in feet:feet[side].append(list(c.bone(rig,side+'Foot').head))
 rig.animation_data.action=bpy.data.actions.get('Idle');bpy.context.scene.frame_set(1)
 bpy.ops.object.select_all(action='SELECT')
 bpy.ops.export_scene.fbx(filepath=str(A/'Models'/(name+'.fbx')),use_selection=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_step=1,bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y',path_mode='RELATIVE',use_mesh_modifiers=True)
 bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(S/(name+'.blend')))
 records.append({'name':name,'walk_keyframes_unchanged':True,'walk_signature':before,'turn_seconds':1.2,'turn_foot_vertical_excursion_m':{s:max(v[2] for v in pts)-min(v[2] for v in pts) for s,pts in feet.items()},'root_yaw_animation':False,'note':'Small alternating turn steps; Unity player rotation controls world heading. Requires actual motion review.'})
 print('TURN_READY',name,flush=True)
(A/'Source/ChapterTurnAudit.json').write_text(json.dumps(records,indent=2),encoding='utf8')
