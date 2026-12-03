import bpy,sys,pathlib,shutil
from mathutils import Vector
sys.path.insert(0,str(pathlib.Path(__file__).parent));import build_lab_assets as a
R=a.ROOT;A=a.ART;S=a.SOURCE;B=R/'Tools/Art/BeforeChapterFinal';B.mkdir(parents=True,exist_ok=True)
for name in ['BookStack','ConferenceTable','UtilityCart','SampleTray','SampleCabinet','ReturnContainer']:
 for p in [S/(name+'.blend'),A/'Models'/(name+'.fbx')]:
  dest=B/('preGround_'+p.name)
  if not dest.exists():shutil.copy2(p,dest)
 bpy.ops.wm.open_mainfile(filepath=str(S/(name+'.blend')));root=bpy.data.objects[name];a.M={m.name.split('.')[0]:m for m in bpy.data.materials}
 if 'SP_Rubber' not in a.M:a.mat('SP_Rubber',(.024,.031,.034),0,.86)
 if name in ['SampleCabinet','ReturnContainer']:
  if not bpy.data.objects.get('FloorSupport_0'):
   x,y,h,r=(.49,.18,.04,.03) if name=='SampleCabinet' else (.145,.12,.015,.02)
   for i,(xx,yy) in enumerate([(-x,-y),(-x,y),(x,-y),(x,y)]):
    o=a.cyl('FloorSupport_'+str(i),(xx,yy,h/2),r,h,'SP_Rubber');a.parent_keep_world(o,root)
 else:
  bpy.context.view_layer.update();minz=min((o.matrix_world@Vector(v)).z for o in bpy.context.scene.objects if o.type=='MESH' for v in o.bound_box)
  for o in list(root.children):o.location.z-=minz
 bpy.context.view_layer.update();bpy.ops.object.select_all(action='SELECT');a.export_static_fbx(A/'Models'/(name+'.fbx'),root);bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(S/(name+'.blend')));print('GROUNDED',name,flush=True)
