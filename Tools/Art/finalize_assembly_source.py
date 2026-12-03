"""Retain the rendered static poses in the offline assembly; motion lives in character sources."""
import bpy,pathlib
ROOT=pathlib.Path(__file__).resolve().parents[2]
path=ROOT/'Tools/Art/BlenderSource/LaboratoryAssembly.blend'
bpy.ops.wm.open_mainfile(filepath=str(path))
for rig in [o for o in bpy.context.scene.objects if o.type=='ARMATURE']:
    poses={b.name:b.matrix_basis.copy() for b in rig.pose.bones}
    rig.animation_data_clear()
    for b in rig.pose.bones:b.matrix_basis=poses[b.name]
for action in list(bpy.data.actions):bpy.data.actions.remove(action)
bpy.context.scene['artifact_type']='Offline Blender layout and static pose audit; not Unity runtime'
bpy.context.scene['animation_source']='Character .blend files and Assets/SecondPerson/Art/Models/*.fbx contain final seven clips'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(path))
