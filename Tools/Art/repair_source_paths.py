"""Make moved editable Blender source files self-contained relative to project textures."""
import bpy,pathlib,json
ROOT=pathlib.Path(__file__).resolve().parents[2];ART=ROOT/'Assets/SecondPerson/Art';SOURCE=ROOT/'Tools/Art/BlenderSource'
names=['LabApparatus','SensorS17','CalibrationStation','Workbench','TaskLamp','PowerCabinet','SampleCabinet','ReturnContainer','LinZhiyuan','Assistant','LaboratoryAssembly']
records=[]
for name in names:
    path=SOURCE/(name+'.blend')
    if not path.exists():raise FileNotFoundError(path)
    bpy.ops.wm.open_mainfile(filepath=str(path))
    for image in bpy.data.images:
        if image.source!='FILE':continue
        candidate=ART/'Textures'/pathlib.Path(bpy.path.abspath(image.filepath)).name
        if candidate.exists():image.filepath=bpy.path.relpath(str(candidate));image.reload()
        else:raise FileNotFoundError((name,image.name,image.filepath))
    paths=[image for image in bpy.data.images if image.source=='FILE']
    assert all(image.filepath.startswith('//') for image in paths), name
    records.append({'source':name+'.blend','external_images':len(paths),'relative_paths':True,'all_images_resolved_in_project':True})
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(path))
    print('PATHS_VALID',name,flush=True)


(ART/'Source/BlenderPathAudit.json').write_text(json.dumps(records,indent=2),encoding='utf8')

