"""Raise the swept fringe above both eyes in the editable mesh; preserve rig and actions."""
import bpy,sys,pathlib,shutil,json
from mathutils import Vector
sys.path.insert(0,str(pathlib.Path(__file__).parent));import build_characters as c
R=c.ROOT;A=c.ART;S=R/'Tools/Art/BlenderSource';B=R/'Tools/Art/BeforeChapterFinal'
for p in [S/'Reviewer.blend',A/'Models/Reviewer.fbx']:
 if not (B/('preFringe_'+p.name)).exists():shutil.copy2(p,B/('preFringe_'+p.name))
bpy.ops.wm.open_mainfile(filepath=str(S/'Reviewer.blend'));rig=bpy.data.objects['Reviewer'];rig.data.pose_position='REST';bpy.context.view_layer.update()
eye=(rig.matrix_world@rig.data.bones['mixamorig:LeftEye'].head_local+rig.matrix_world@rig.data.bones['mixamorig:RightEye'].head_local)*.5
hair=bpy.data.objects['Reviewer_short03'];count=0
for v in hair.data.vertices:
 p=hair.matrix_world@v.co
 if abs(p.x)<.105 and p.y<eye.y-.008 and eye.z-.09<p.z<eye.z+.055:
  weight=min(1,max(0,(.105-abs(p.x))/.025))
  p.z+=max(0,eye.z+.055-p.z)*weight
  v.co=hair.matrix_world.inverted()@p;count+=1
hair.data.update();rig.data.pose_position='POSE';rig.animation_data.action=bpy.data.actions.get('Idle');bpy.context.scene.frame_set(1)
bpy.ops.object.select_all(action='SELECT');bpy.ops.export_scene.fbx(filepath=str(A/'Models/Reviewer.fbx'),use_selection=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_step=1,bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y',path_mode='RELATIVE',use_mesh_modifiers=True)
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(S/'Reviewer.blend'));c.lab.M={m.name.split('.')[0]:m for m in bpy.data.materials};c.render_preview('Reviewer',rig);c.render_preview('Reviewer',rig,True)
(A/'Source/ReviewerFringeEdit.json').write_text(json.dumps({'changed_vertices':count,'rest_eye_midpoint':list(eye),'clearance_m':.055,'source':'Editable real hair mesh, source CC0 short03. No face/body/rig edits.'},indent=2),encoding='utf8')
print('FRINGE_CLEARANCE',count,flush=True)
