import bpy,math,pathlib
p=pathlib.Path(__file__).resolve().parents[2]/'Tools/Art/BlenderSource/LinZhiyuan.blend'
bpy.ops.wm.open_mainfile(filepath=str(p));rig=bpy.data.objects['LinZhiyuan']
for b in rig.pose.bones:b.matrix_basis.identity()
bpy.context.view_layer.update();before=rig.pose.bones['mixamorig:RightArm'].head.copy()
for n,degrees in [('Spine',7),('Spine1',5),('Spine2',3)]:
 b=rig.pose.bones['mixamorig:'+n];b.rotation_mode='XYZ';b.rotation_euler.x=math.radians(degrees);bpy.context.view_layer.update()
after=rig.pose.bones['mixamorig:RightArm'].head.copy()
print('SPINE_LOCAL_X_TEST shoulder_before=',list(before),'after=',list(after),'delta=',list(after-before),flush=True)
