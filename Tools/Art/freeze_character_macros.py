"""Freeze CC0 generator shape keys into the mesh, retaining the original rig/actions.
This removes redundant FBX shape-animation tracks; source parameters remain in build_characters.py.
"""
import bpy,pathlib
ROOT=pathlib.Path(__file__).resolve().parents[2];ART=ROOT/'Assets/SecondPerson/Art';SOURCE=ROOT/'Tools/Art/BlenderSource'
for name in ['LinZhiyuan','Assistant']:
    bpy.ops.wm.open_mainfile(filepath=str(SOURCE/(name+'.blend')))
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    rig.data.pose_position='REST';bpy.context.view_layer.update()
    for obj in list(bpy.context.scene.objects):
        if obj.type=='MESH' and obj.data.shape_keys:
            evaluated=obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
            coords=[v.co.copy() for v in evaluated.data.vertices]
            assert len(coords)==len(obj.data.vertices),'Unexpected topology modifier'
            obj.shape_key_clear()
            for v,co in zip(obj.data.vertices,coords):v.co=co
            obj.data.update()
    rig.data.pose_position='POSE';rig.animation_data.action=bpy.data.actions.get('Idle');bpy.context.scene.frame_set(1)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=str(ART/'Models'/(name+'.fbx')),use_selection=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_step=1,bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y',path_mode='RELATIVE',use_mesh_modifiers=True)
    bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/(name+'.blend')))
    print('MACROS_FROZEN',name,flush=True)
