"""Author a separate, in-place jogging gait; leaves character mesh and existing takes intact."""
import bpy, math, ast, pathlib
from mathutils import Vector, Matrix
ROOT=pathlib.Path(__file__).resolve().parents[2]
source=ROOT/'Tools/Art/BlenderSource/LinZhiyuan.blend'
bpy.ops.wm.open_mainfile(filepath=str(source))
# Reuse only deterministic two-bone IK utilities, not the full asset generator.
tree=ast.parse((ROOT/'Tools/Art/build_characters.py').read_text(encoding='utf-8-sig'))
for node in tree.body:
    if isinstance(node,ast.FunctionDef) and node.name in ('bone','placebone','limb','rest_reset'):
        exec(compile(ast.Module(body=[node],type_ignores=[]),'rig_helpers','exec'))
rig=bpy.data.objects.get('LinZhiyuan')
assert rig and rig.type=='ARMATURE'
rig.animation_data_clear()
for a in list(bpy.data.actions):bpy.data.actions.remove(a)
rig.animation_data_create();action=bpy.data.actions.new('Run');rig.animation_data.action=action;action.use_fake_user=True
frames=18
for frame in range(1,frames+2):
    phase=(frame-1)/frames
    rest_reset(rig)
    h=bone(rig,'Hips');mat=h.matrix.copy()
    # Small flight/compression phases; the camera never inherits this vertical motion.
    mat.translation.z-=.067+.020*math.cos(phase*4*math.pi)
    h.matrix=mat;bpy.context.view_layer.update()
    for name,amount in [('Spine',.055),('Spine1',.035),('Spine2',.025)]:
        b=bone(rig,name);b.rotation_mode='XYZ';b.rotation_euler.x=amount
    bpy.context.view_layer.update()
    for side,sgn in [('Left',1),('Right',-1)]:
        p=(phase+(0 if side=='Left' else .5))%1
        # A .222 second stance travels .7104m at 3.2m/s. Swing recovers the knee.
        if p<.37:
            y=-.3552+.7104*p/.37;lift=.006
        else:
            q=(p-.37)/.63;y=.3552-.7104*(q*q*(3-2*q));lift=.205*math.sin(math.pi*q)
        foot=bone(rig,side+'Foot');ankle=foot.bone.head_local.copy();ankle.y+=y;ankle.z+=lift+.016
        limb(rig,side+'UpLeg',side+'Leg',ankle,(sgn*.15,-1,.55))
        footmat=foot.bone.matrix_local.copy();footmat.translation=bone(rig,side+'Leg').tail.copy();foot.matrix=footmat
        # Bent elbows and opposing compact arm swing, unlike the relaxed walk take.
        hand=Vector((sgn*.245,-.18+sgn*.17*math.sin(phase*2*math.pi),1.02))
        limb(rig,side+'Arm',side+'ForeArm',hand,(sgn*.39,.22,.97))
        for finger in ['Index','Middle','Ring','Pinky']:
            for joint in [1,2,3]:
                b=bone(rig,side+'Hand'+finger+str(joint));b.rotation_mode='XYZ';b.rotation_euler.x=.18 if joint==1 else .24
    bpy.context.view_layer.update()
    for b in rig.pose.bones:
        b.rotation_mode='QUATERNION'
        b.keyframe_insert(data_path='location',frame=frame);b.keyframe_insert(data_path='rotation_quaternion',frame=frame);b.keyframe_insert(data_path='scale',frame=frame)
bpy.context.scene.render.fps=30;bpy.context.scene.frame_start=1;bpy.context.scene.frame_end=19
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);bpy.context.view_layer.objects.active=rig
# Export one existing skinned body as the bind-pose reference. Only the clip is used in game.
reference=next(o for o in bpy.context.scene.objects if o.type=='MESH' and o.name=='LinZhiyuan_Body')
reference.select_set(True)
out=ROOT/'Assets/SecondPerson/Art/Animations/Run/LinZhiyuan.fbx';out.parent.mkdir(parents=True,exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(out),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,axis_forward='-Z',axis_up='Y',bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,armature_nodetype='NULL',use_armature_deform_only=False)
print('RUN_EXPORTED',str(out),'seconds',frames/30,flush=True)
