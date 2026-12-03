"""Import-back geometry validation with Blender's FBX reader, not Unity import."""
import bpy,pathlib,json,math
from io_scene_fbx import parse_fbx
ROOT=pathlib.Path(__file__).resolve().parents[2];ART=ROOT/'Assets/SecondPerson/Art'
records=[]
movable_limits={
    'PowerCabinet.fbx':{'maximum_height':.80,'maximum_width':.88,'maximum_depth':.75,'children':{'BreakerHandle':'BreakerPivot'}},
    'SampleCabinet.fbx':{'maximum_height':2.17,'maximum_width':1.21,'maximum_depth':.55,'children':{'SlidingGlassLeft':'DoorLeft','SlidingGlassRight':'DoorRight'}},
    'ReturnContainer.fbx':{'maximum_height':.43,'maximum_width':.40,'maximum_depth':.34,'children':{'ReturnLid':'LidHinge'}}
}
for path in sorted((ART/'Models').glob('*.fbx')):
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    for a in list(bpy.data.actions):bpy.data.actions.remove(a)
    bpy.ops.import_scene.fbx(filepath=str(path),use_anim=True)
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    armatures=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
    if armatures:
        idle=next((a for a in bpy.data.actions if 'Idle' in a.name),None)
        if idle:armatures[0].animation_data.action=idle;bpy.context.scene.frame_set(int(idle.frame_range[0]))
    bpy.context.view_layer.update()
    dg=bpy.context.evaluated_depsgraph_get();points=[]
    for o in meshes:
        ev=o.evaluated_get(dg);points.extend(ev.matrix_world@v.co for v in ev.data.vertices)
    minimum=[min(v[i] for v in points) for i in range(3)];maximum=[max(v[i] for v in points) for i in range(3)]
    record={'file':path.name,'reader':'Blender 4.5.17 FBX import (not Unity)','meshes':len(meshes),'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes),'bounds_min_blender':minimum,'bounds_max_blender':maximum,'mesh_uv_count':sum(bool(o.data.uv_layers) for o in meshes),'finite_vertices':all(math.isfinite(c) for v in points for c in v),'materials_present':all(bool(o.data.materials) for o in meshes),'animation_names':[a.name for a in bpy.data.actions],'rig_bones':len(armatures[0].data.bones) if armatures else 0,'anchors':[{'name':o.name,'position':list(o.matrix_world.translation)} for o in bpy.context.scene.objects if o.name in ['SensorSocket','SensorCradle','HandGrip','Connector','DoorLeft','DoorRight','BreakerPivot']]}
    if not armatures:
        tree,_=parse_fbx.parse(str(path))
        objects=next(e for e in tree.elems if e.id==b'Objects')
        root=next(e for e in objects.elems if e.id==b'Model' and e.props[1].split(b'\x00')[0]==path.stem.encode())
        p70=next(e for e in root.elems if e.id==b'Properties70')
        props={p.props[0]:p.props[4:] for p in p70.elems if p.id==b'P'}
        scaling=list(props.get(b'Lcl Scaling',[1.,1.,1.]));rotation=list(props.get(b'Lcl Rotation',[0.,0.,0.]))
        assert all(abs(v-1)<1e-5 for v in scaling),(path.name,'non-unit root scale',scaling)
        assert all(abs(v)<1e-4 for v in rotation),(path.name,'non-zero root rotation',rotation)
        record['fbx_root_scale']=scaling;record['fbx_root_rotation_degrees']=rotation
        record['unity_placement_root_identity_verified']=True
    if path.name in movable_limits:
        limits=movable_limits[path.name]
        assert maximum[2]<=limits['maximum_height'], (path.name,'unexpected component height',maximum[2])
        assert maximum[0]-minimum[0]<=limits['maximum_width'], (path.name,'unexpected width')
        assert maximum[1]-minimum[1]<=limits['maximum_depth'], (path.name,'unexpected depth')
        record['movable_hierarchy_verified']={}
        for child_name,parent_name in limits['children'].items():
            child=bpy.data.objects.get(child_name)
            assert child is not None and child.parent is not None and child.parent.name==parent_name, (path.name,child_name,parent_name)
            record['movable_hierarchy_verified'][child_name]=parent_name
        record['dimensional_limits_passed']=True
    records.append(record);print('FBX_READBACK',path.name,record['meshes'],record['rig_bones'],record['animation_names'],flush=True)
(ART/'Source/FBXReadbackAudit.json').write_text(json.dumps(records,indent=2),encoding='utf8')

