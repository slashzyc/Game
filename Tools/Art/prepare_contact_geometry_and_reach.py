from pathlib import Path
import shutil,time
R=Path(__file__).resolve().parents[2];B=R/'Tools/Art/ContactFixBackups'/time.strftime('%Y%m%d-%H%M%S');B.mkdir(parents=True,exist_ok=True)
for rel in ['Tools/Art/ChapterWorldBuilder.body.cs','Assets/SecondPerson/Editor/ChapterWorldBuilder.cs','Tools/Art/build_characters.py','Assets/SecondPerson/Art/Models/LinZhiyuan.fbx','Tools/Art/BlenderSource/LinZhiyuan.blend']:
 p=R/rel;shutil.copy2(p,B/p.name)
p=R/'Tools/Art/ChapterWorldBuilder.body.cs';s=p.read_text(encoding='utf8')
replacements=[('Point(rack.transform,"SensorCradle",new Vector3(.45f,.8f,.1f))','Point(rack.transform,"SensorCradle",new Vector3(.45f,.8f,.32f))'),('new Vector3(.45f,.9f,.1f),new Vector3(.45f,0,.75f)','new Vector3(.45f,.9f,.32f),new Vector3(.45f,0,.67f)'),('apparatus.transform.forward*.63f','apparatus.transform.forward*.45f'),('var power=Prop("PowerCabinet",new Vector3(-8.6f,0,-2.5f)','Prop("OfficeDesk",new Vector3(-8.6f,0,-2.5f),0,new Vector3(1.8f,.78f,.82f),new Vector3(0,.39f,0));var power=Prop("PowerCabinet",new Vector3(-8.6f,.78f,-2.5f)'),('new Vector3(.22f,.65f,.34f),new Vector3(0,0,.65f)','new Vector3(.22f,.65f,.34f),new Vector3(0,-.78f,.75f)'),('new Vector3(-8.77f,.63f,-2.17f)','new Vector3(-8.77f,1.41f,-2.17f)'),('400 → 60 → 12 页\\n第三步：为什么必须这样组合？\\n先把能够核查的内容写清楚。','400 → 60 → 12 页\\n第三步：为什么\\n必须这样组合？\\n先写清核查范围'),('new Vector3(6.46f,1.82f,3.39f),Vector3.back,1.28f,.52f,Ink','new Vector3(6.73f,1.82f,3.39f),Vector3.back,.74f,.55f,new Color(.82f,.80f,.68f)'),('orbit.player=playerObject.transform;','orbit.player=playerObject.transform;orbit.distance=3.15f;orbit.pivotHeight=1.30f;'),('vcam.Lens.FieldOfView=48;','vcam.Lens.FieldOfView=52;')]
for old,new in replacements:
 assert old in s,old;s=s.replace(old,new,1)
p.write_text(s,encoding='utf8')
p=R/'Tools/Art/build_characters.py';s=p.read_text(encoding='utf8');old="    for side,sgn in [('Left',1),('Right',-1)]:";new="""    if kind=='Reach' and rig.name=='LinZhiyuan':
        # A real 15-degree spine bend; hips and planted feet stay unchanged.
        bend=min(1,phase/.30,(1-phase)/.20);bend=max(0,bend);bend=bend*bend*(3-2*bend)
        for name,degrees in [('Spine',7),('Spine1',5),('Spine2',3)]:
            torso=bone(rig,name);torso.rotation_mode='XYZ';torso.rotation_euler.x=math.radians(degrees)*bend
            bpy.context.view_layer.update()
    for side,sgn in [('Left',1),('Right',-1)]:""";assert old in s;s=s.replace(old,new,1);p.write_text(s,encoding='utf8')
print('CONTACT_SOURCE_READY',str(B))
