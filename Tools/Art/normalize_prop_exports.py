"""Normalize static FBX root transforms; never touch character rigs or .meta files."""
import bpy,pathlib,shutil,json,math
from io_scene_fbx import parse_fbx
from mathutils import Matrix
ROOT=pathlib.Path(__file__).resolve().parents[2]
ART=ROOT/'Assets/SecondPerson/Art';SOURCE=ROOT/'Tools/Art/BlenderSource'
BACKUP=ROOT/'Tools/Art/BeforeUnitFix';STAGING=ROOT/'Tools/Art/UnitFixed'
BACKUP.mkdir(exist_ok=True);STAGING.mkdir(exist_ok=True)
names=['PowerCabinet','SampleCabinet','ReturnContainer']
records=[]
for name in names:
    original=ART/'Models'/(name+'.fbx');source=SOURCE/(name+'.blend')
    for existing in [original,source]:
        backup=BACKUP/existing.name
        if not backup.exists():shutil.copy2(existing,backup)
    bpy.ops.wm.open_mainfile(filepath=str(source))
    bpy.context.view_layer.update()
    baseline=[]
    for ob in bpy.context.scene.objects:
        if ob.type=='MESH':baseline.extend(ob.matrix_world@v.co for v in ob.data.vertices)
    before_lo=[min(p[i] for p in baseline) for i in range(3)];before_hi=[max(p[i] for p in baseline) for i in range(3)]
    for ob in bpy.context.scene.objects:
        if ob.parent:
            world=ob.matrix_world.copy();parent_world=ob.parent.matrix_world.copy()
            ob.matrix_parent_inverse=Matrix.Identity(4);ob.matrix_basis=parent_world.inverted()@world
            bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='SELECT')
    export_root=bpy.data.objects[name]
    child_worlds={ob:ob.matrix_world.copy() for ob in export_root.children}
    export_root.matrix_world=Matrix.Rotation(math.pi/2,4,'X')
    bpy.context.view_layer.update()
    for ob,world in child_worlds.items():
        ob.matrix_parent_inverse=Matrix.Identity(4);ob.matrix_basis=export_root.matrix_world.inverted()@world
        bpy.context.view_layer.update()
    output=STAGING/(name+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(output),use_selection=True,object_types={'EMPTY','MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=False,path_mode='RELATIVE')
    tree,_=parse_fbx.parse(str(output))
    objects=next(e for e in tree.elems if e.id==b'Objects')
    root=next(e for e in objects.elems if e.id==b'Model' and e.props[1].split(b'\x00')[0]==name.encode())
    p70=next(e for e in root.elems if e.id==b'Properties70')
    props={p.props[0]:p.props[4:] for p in p70.elems if p.id==b'P'}
    scaling=list(props.get(b'Lcl Scaling',[1.,1.,1.]));rotation=list(props.get(b'Lcl Rotation',[0.,0.,0.]))
    assert all(abs(v-1)<1e-5 for v in scaling),(name,scaling)
    assert all(abs(v)<1e-4 for v in rotation),(name,rotation)
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    bpy.ops.import_scene.fbx(filepath=str(output),use_anim=False)
    bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get()
    points=[]
    for ob in bpy.context.scene.objects:
        if ob.type=='MESH':
            ev=ob.evaluated_get(dg);points.extend(ev.matrix_world@v.co for v in ev.data.vertices)
    lo=[min(p[i] for p in points) for i in range(3)];hi=[max(p[i] for p in points) for i in range(3)]
    assert max(abs(lo[i]-before_lo[i]) for i in range(3))<1e-4,(name,'changed minimum',before_lo,lo)
    assert max(abs(hi[i]-before_hi[i]) for i in range(3))<1e-4,(name,'changed maximum',before_hi,hi)
    records.append({'model':name,'fbx_root_scale':scaling,'fbx_root_rotation_degrees':rotation,'bounds_min_blender':lo,'bounds_max_blender':hi})
    print('NORMALIZED_STAGED',name,lo,hi,flush=True)
# Commit the complete set only after every staged root has been checked.
for name in names:shutil.copy2(STAGING/(name+'.fbx'),ART/'Models'/(name+'.fbx'))
(ART/'Source/UnitNormalizationAudit.json').write_text(json.dumps(records,indent=2),encoding='utf8')
print('STATIC_FBX_NORMALIZATION_COMMITTED',len(records),flush=True)


