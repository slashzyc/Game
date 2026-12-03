"""Rebake checked procedural motion after adjusting stance reach, preserving meshes."""
import bpy,pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parents[2];ART=ROOT/'Assets/SecondPerson/Art';SOURCE=ROOT/'Tools/Art/BlenderSource'
sys.path.insert(0,str(pathlib.Path(__file__).parent));import build_characters as build
for name,height in [('LinZhiyuan',1.75),('Assistant',1.66)]:
    bpy.ops.wm.open_mainfile(filepath=str(SOURCE/(name+'.blend')))
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    for action in list(bpy.data.actions):
        if action.name=='Walk':bpy.data.actions.remove(action)
    build.make_actions(rig,height,only=['Walk'])
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=str(ART/'Models'/(name+'.fbx')),use_selection=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_step=1,bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y',path_mode='RELATIVE',use_mesh_modifiers=True)
    bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/(name+'.blend')))
    print('ANIMATION_REBAKED',name,flush=True)
