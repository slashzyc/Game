"""Additional CC0-based chapter NPCs. Source generator remains unchanged."""
import sys,pathlib,bpy,json,math
sys.path.insert(0,str(pathlib.Path(__file__).parent))
import build_characters as c
ROOT=c.ROOT; ART=c.ART
CURRENT=''
oldtext=c.lab.text
oldexport=c.material_export
oldpreview=c.render_preview

def badge(n,body,*args,**kwargs):
    if n=='BadgeName':body='LEAD' if CURRENT=='Director' else 'REVIEW'
    return oldtext(n,body,*args,**kwargs)
c.lab.text=badge

def material_export(name):
    for m in bpy.data.materials:
        if not m.use_nodes:continue
        bs=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
        if not bs:continue
        if any(k in m.name for k in ['short04','short03']):
            bs.inputs['Roughness'].default_value=.8
            bs.inputs['Specular IOR Level'].default_value=.16
            if name=='Director':
                # A separate diffuse bitmap preserves alpha and gives visibly graying hair.
                tex=next((n for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image and any(l.to_socket.name=='Base Color' for l in n.outputs['Color'].links)),None)
                if tex:
                    im=tex.image.copy();pixels=list(im.pixels[:])
                    for i in range(0,len(pixels),4):
                        lum=sum(pixels[i:i+3])/3
                        for k in range(3):pixels[i+k]=.14+.48*lum
                    im.pixels[:]=pixels;im.filepath_raw=str(ART/'Textures'/'Director_GrayHair_BaseColor.png');im.file_format='PNG';im.save();tex.image=im
        if name=='Reviewer' and 'female_elegantsuit01' in m.name:
            tex=next((n for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image and any(l.to_socket.name=='Base Color' for l in n.outputs['Color'].links)),None)
            if tex:
                im=tex.image.copy();pixels=list(im.pixels[:])
                for i in range(0,len(pixels),4):
                    lum=.21*pixels[i]+.72*pixels[i+1]+.07*pixels[i+2]
                    pixels[i]=.14+.18*lum;pixels[i+1]=.09+.14*lum;pixels[i+2]=.07+.13*lum
                im.pixels[:]=pixels;im.filepath_raw=str(ART/'Textures'/'Reviewer_BrownFormal_BaseColor.png');im.file_format='PNG';im.save();tex.image=im
            bs.inputs['Roughness'].default_value=.79
        if m.name.endswith('.body'):bs.inputs['Roughness'].default_value=.67
    oldexport(name)
c.material_export=material_export
c.render_preview=lambda *args,**kwargs:None

for args in [('Director',1,.82,'male_elegantsuit01','short04','old_asian_male'),('Reviewer',0,.70,'female_elegantsuit01','short03','middleage_asian_female')]:
    only=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    if only and args[0] not in only:continue
    CURRENT=args[0];c.make_character(*args)
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    rig.data.pose_position='REST';bpy.context.view_layer.update()
    for obj in list(bpy.context.scene.objects):
        if obj.type=='MESH' and obj.data.shape_keys:
            ev=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());coords=[v.co.copy() for v in ev.data.vertices]
            assert len(coords)==len(obj.data.vertices)
            obj.shape_key_clear()
            for v,co in zip(obj.data.vertices,coords):v.co=co
            obj.data.update()
    rig.data.pose_position='POSE';rig.animation_data.action=bpy.data.actions.get('Idle');bpy.context.scene.frame_set(1)
    for im in bpy.data.images:
        if im.source=='FILE' and im.filepath:
            p=pathlib.Path(bpy.path.abspath(im.filepath))
            if p.exists() and p.parent==ART/'Textures':im.filepath=bpy.path.relpath(str(p),start=str(ROOT/'Tools/Art/BlenderSource'))
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=str(ART/'Models'/(CURRENT+'.fbx')),use_selection=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_step=1,bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y',path_mode='RELATIVE',use_mesh_modifiers=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Tools/Art/BlenderSource'/(CURRENT+'.blend')))
    # One neutral full-body render for each new character, clearly labelled Blender.
    oldpreview(CURRENT,rig)
    print('CHAPTER_CHARACTER_READY',CURRENT,flush=True)
