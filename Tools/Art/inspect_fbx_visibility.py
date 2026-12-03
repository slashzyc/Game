"""Read-only FBX transform and visibility diagnostic; no asset re-export."""
import bpy,json,pathlib
from io_scene_fbx import parse_fbx
ROOT=pathlib.Path(__file__).resolve().parents[2]
records=[]
for name in ['Workbench','LabApparatus','SampleCabinet','LinZhiyuan']:
    path=ROOT/'Assets/SecondPerson/Art/Models'/(name+'.fbx')
    tree,_=parse_fbx.parse(str(path))
    objects=next(e for e in tree.elems if e.id==b'Objects')
    models=[]
    for model in objects.elems:
        if model.id!=b'Model':continue
        p70=next((e for e in model.elems if e.id==b'Properties70'),None)
        props={}
        if p70:
            for p in p70.elems:
                if p.id==b'P' and p.props[0] in [b'Visibility',b'Visibility Inheritance',b'Lcl Scaling',b'Lcl Translation',b'Lcl Rotation']:
                    props[p.props[0].decode()]=[x.decode(errors='replace') if isinstance(x,bytes) else x for x in p.props[4:]]
        models.append({'name':model.props[1].decode(errors='replace'),'properties':props})
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    bpy.ops.import_scene.fbx(filepath=str(path),use_anim=False)
    bpy.context.view_layer.update()
    objects=list(bpy.context.scene.objects)
    record={'file':path.name,'fbx_models':models,'blender_hidden_count':sum(o.hide_render or o.hide_viewport for o in objects),'blender_root_transforms':[{'name':o.name,'scale':list(o.scale),'location':list(o.location)} for o in objects if o.parent is None]}
    records.append(record)
(ROOT/'Tools/Art/FBXVisibilityAudit.json').write_text(json.dumps(records,indent=2),encoding='utf8')
