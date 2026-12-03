import bpy,pathlib
base=pathlib.Path.cwd()/'SecondPersonUnity/Tools/Art/BlenderSource'
for n in ['Assistant','LinZhiyuan']:
 bpy.ops.wm.open_mainfile(filepath=str(base/(n+'.blend')))
 r=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
 print(n,[(b.name,tuple(b.head_local),tuple(r.pose.bones[b.name].head)) for b in r.data.bones if b.name in ['mixamorig:Hips','mixamorig:Spine2','mixamorig:Head']],flush=True)
 print('Images',[(im.name,im.filepath,bpy.path.abspath(im.filepath)) for im in bpy.data.images if im.source=='FILE'][:5],flush=True)
 for o in bpy.context.scene.objects:
  if o.type=='MESH' and 'Body' in o.name:
   print('bodydims',o.dimensions[:], 'dataZ',min(v.co.z for v in o.data.vertices),max(v.co.z for v in o.data.vertices),flush=True)
