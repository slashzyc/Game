"""Audit saved assets and render contact poses, with honest offline labels."""
import bpy,pathlib,json,math
from mathutils import Vector
ROOT=pathlib.Path(__file__).resolve().parents[2];ART=ROOT/'Assets/SecondPerson/Art';SOURCE=ROOT/'Tools/Art/BlenderSource'
audit=[]
for name in ['LinZhiyuan','Assistant']:
    bpy.ops.wm.open_mainfile(filepath=str(SOURCE/(name+'.blend')))
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    paths=[]
    for im in bpy.data.images:
        if im.source=='FILE':paths.append({'image':im.name,'exists':pathlib.Path(bpy.path.abspath(im.filepath)).exists()})
    assert all(x['exists'] for x in paths),paths
    mesh_objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
    record={'character':name,'kind':'Blender-only verification','image_files':paths,'mesh_count':len(mesh_objects),'bone_count':len(rig.data.bones),'mesh_uv_present':all(bool(o.data.uv_layers) for o in mesh_objects if not o.name.startswith(('Badge','Identity','Glasses'))),'clips':[],'samples':[]}
    for action in bpy.data.actions:
        if action.name not in ['Idle','Walk','Inspect','Reach','Terminal','Turn','Gesture']:continue
        record['clips'].append({'name':action.name,'frame_range':list(action.frame_range)})
        rig.animation_data.action=action
        for frame in [1,int(action.frame_range[1]/2),int(action.frame_range[1])]:
            bpy.context.scene.frame_set(frame)
            dg=bpy.context.evaluated_depsgraph_get();points=[];shoe=[]
            for o in mesh_objects:
                ev=o.evaluated_get(dg)
                pts=[ev.matrix_world@v.co for v in ev.data.vertices];points+=pts
                if 'shoes04' in o.name:shoe+=pts
            record['samples'].append({'clip':action.name,'frame':frame,'height_max':max(v.z for v in points),'lowest_sole':min(v.z for v in shoe),'right_hand':[float(x) for x in rig.pose.bones['mixamorig:RightHand'].head]})
    audit.append(record)
    sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=24;sc.cycles.use_denoising=True;sc.view_settings.view_transform='AgX';sc.render.resolution_x=1000;sc.render.resolution_y=1200;sc.render.resolution_percentage=100
    sc.render.use_stamp=True;sc.render.use_stamp_note=True;sc.render.stamp_note_text='BLENDER POSE AUDIT - NOT UNITY GAMEPLAY';sc.render.stamp_font_size=15
    for prop in ['date','time','frame','render_time','filename','camera','scene']:setattr(sc.render,'use_stamp_'+prop,False)
    for action,frame in [('Walk',8),('Reach',25)]:
        rig.animation_data.action=bpy.data.actions.get(action);sc.frame_set(frame)
        target=Vector((0,0,.9));bpy.ops.object.camera_add(location=(1,-3.3,1.05));cam=bpy.context.object;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=2.05;sc.camera=cam;temporary=[cam]
        for pos,power,size in [((2,-3,4),400,3),((-3,-1,2),160,3),((0,3,3),450,2)]:
            bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(target-o.location).to_track_quat('-Z','Y').to_euler();temporary.append(o)
        sc.render.filepath=str(ART/'Previews'/('Offline_'+name+'_'+action+'.png'));bpy.ops.render.render(write_still=True)
        for o in temporary:bpy.data.objects.remove(o,do_unlink=True)
(ART/'Source/CharacterOfflineAudit.json').write_text(json.dumps(audit,ensure_ascii=False,indent=2),encoding='utf8')
print('OFFLINE_CHARACTER_AUDIT_COMPLETE',flush=True)
