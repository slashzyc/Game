"""Offline spatial audit of the same meshes/layout used by LaboratoryBuilder.cs.
This Blender assembly is editable and is NOT a Unity scene or runtime screenshot.
"""
import bpy,math,pathlib,sys,json
from mathutils import Vector
ROOT=pathlib.Path(__file__).resolve().parents[2];ART=ROOT/'Assets/SecondPerson/Art';SOURCE=ROOT/'Tools/Art/BlenderSource'
sys.path.insert(0,str(pathlib.Path(__file__).parent));import build_lab_assets as lab
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
lab.materials()
lab.mat('RoomWall',(.44,.50,.51),0,.82);lab.mat('RoomFloor',(.15,.20,.21),0,.59);lab.mat('RoomPlaster',(.67,.69,.67),0,.88)
lab.mat('RoomTrim',(.16,.21,.22),.65,.34);lab.mat('CeilingDiffuser',(.75,.83,.83),0,.45,emission=2)
def pos(v):return (v[0],-v[2],v[1])
def box(n,p,s,m='RoomWall',bevel=.008):return lab.box(n,pos(p),(s[0],s[2],s[1]),m,bevel)
def model(name,p,yaw):
    with bpy.data.libraries.load(str(SOURCE/(name+'.blend')),link=False) as (data,loaded):loaded.objects=data.objects
    objects=[o for o in loaded.objects if o is not None]
    for o in objects:bpy.context.collection.objects.link(o)
    bundle=bpy.data.objects.new(name+'_Placement',None);bpy.context.collection.objects.link(bundle)
    for o in objects:
        if o.parent is None:o.parent=bundle
    bundle.location=pos(p);bundle.rotation_euler.z=math.radians(yaw)
    if name in ['LinZhiyuan','Assistant']:
        rig=next(o for o in objects if o.type=='ARMATURE')
        if rig.animation_data and rig.animation_data.action:bpy.context.scene.frame_set(1)
    return bundle
box('Laboratory slab',(0,-.12,0),(8.2,.24,7.2),'RoomFloor')
box('Corridor slab',(0,-.12,-5.05),(8.2,.24,3.1),'RoomFloor')
for n,p,s in [('NorthWall',(0,1.6,3.6),(8.2,3.2,.2)),('WestWall',(-4.1,1.6,-1.5),(.2,3.2,10.2)),('EastWall',(4.1,1.6,-1.5),(.2,3.2,10.2)),('CorridorWall',(0,1.6,-6.6),(8.2,3.2,.2)),('Ceiling',(0,3.25,-1.5),(8.2,.2,10.2)),('DoorLeftWall',(-2.45,1.6,-3.6),(3.1,3.2,.2)),('ObservationSill',(2.45,.45,-3.6),(3.1,.9,.2)),('ObservationHeader',(2.45,2.8,-3.6),(3.1,.8,.2)),('DoorHeader',(0,2.8,-3.6),(1.8,.8,.22))]:box(n,p,s)
for s in [-1,1]:box('DoorJamb',(s*.9,1.2,-3.58),(.08,2.4,.3),'RoomTrim')
box('DoorTop',(0,2.4,-3.58),(1.88,.08,.3),'RoomTrim')
box('SlidingDoorOpen',(1.78,1.18,-3.59),(1.72,2.34,.12),'SP_Powdercoat')
box('AccessReader',(-1.05,1.25,-3.4),(.18,.28,.05),'SP_Screen')
box('ObservationGlass',(2.45,1.65,-3.6),(3.02,1.48,.012),'SP_Glass',.002)
for i in range(4):box('WindowMullion',(.94+i*1.005,1.65,-3.6),(.045,1.52,.12),'RoomTrim')
for y in [.9,2.4]:box('WindowRail',(2.45,y,-3.6),(3.1,.045,.12),'RoomTrim')
for x in range(-3,4):box('FloorSeam',(x,.001,-1.5),(.003,.001,10),'SP_Rubber',0)
for z in range(-6,4):box('FloorSeam',(0,.001,z),(8,.001,.003),'SP_Rubber',0)
for s in [-1,1]:box('WallSkirting',(s*3.98,.07,-1.5),(.04,.14,10),'RoomTrim')
for z in [-4,-1,2]:
    box('SuspendedFixture',(0,2.95,z),(2.4,.12,.32),'RoomTrim');box('Diffuser',(0,2.88,z),(2.3,.025,.26),'CeilingDiffuser')
    for x in [-.8,.8]:lab.rod('LuminaireSuspension',pos((x,3.15,z)),pos((x,3.0,z)),.004,'SP_Aluminium')
    bpy.ops.object.light_add(type='AREA',location=pos((0,2.85,z)));l=bpy.context.object;l.name='PhysicalCeilingLight';l.data.energy=250;l.data.shape='RECTANGLE';l.data.size=2.3;l.data.size_y=.3;l.data.color=(.80,.90,1)
box('BulletinBoard',(0,1.55,-6.44),(2.6,1.25,.08),'SP_Powdercoat')
for i in range(4):box('PinnedNotice',(-.88+i*.58,1.55,-6.38),(.46,.69,.002),'SP_Paper',0)
lab.text('LabNumber','L / 02',pos((0,2.5,3.47)),.22,'SP_Ink',(math.pi/2,0,math.pi),align='CENTER')
lab.text('LabTitle','MATERIALS / RESEARCH + REVIEW',pos((0,2.2,3.47)),.072,'SP_Ink',(math.pi/2,0,math.pi),align='CENTER')
model('LabApparatus',(0,0,1.9),180)
model('CalibrationStation',(-2.6,0,-.15),90)
model('Workbench',(-2.6,0,2.25),90)
desk=model('Workbench',(2.5,0,-.8),-90)
for child in desk.children_recursive:
    if child.name.startswith('Notes') or child.name.startswith('HandwrittenEquation'):child.hide_render=True;child.hide_viewport=True
page=box('ManuscriptSurface',(2.4,.802,-1.45),(.3,.003,.42),'SP_Paper',0);page.rotation_euler.z=math.radians(-99)
model('TaskLamp',(2.72,.80,-.30),-90)
model('SensorS17',(-2.5,.80,1.8),90)
model('PowerCabinet',(2.8,0,2.65),180)
model('SampleCabinet',(-3.66,0,.8),90)
model('ReturnContainer',(-2.6,0,-2.25),0)
model('LinZhiyuan',(1.15,0,-1.4),0)
model('Assistant',(.8,0,-.1),200)
bpy.ops.object.light_add(type='AREA',location=pos((2.47,1.42,-.3)));l=bpy.context.object;l.name='WarmTaskLamp';l.data.energy=30;l.data.size=.2;l.data.color=(1,.73,.43)
bpy.context.scene.world.use_nodes=True;bpy.context.scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.15,.19,.21,1);bpy.context.scene.world.node_tree.nodes['Background'].inputs[1].default_value=.12
sc=bpy.context.scene;sc.unit_settings.system='METRIC';sc.render.engine='CYCLES';sc.cycles.samples=48;sc.cycles.use_denoising=True;sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
sc.render.resolution_x=1920;sc.render.resolution_y=1080;sc.render.resolution_percentage=100
sc.render.use_stamp=True;sc.render.use_stamp_note=True;sc.render.stamp_note_text='BLENDER SPATIAL AUDIT - NOT UNITY RUNTIME';sc.render.stamp_font_size=20
for prop in ['date','time','frame','render_time','filename','camera','scene']:setattr(sc.render,'use_stamp_'+prop,False)
bpy.ops.object.camera_add();camera=bpy.context.object;camera.name='EyeHeightAuditCamera';camera.data.lens=26;sc.camera=camera
# Eye-height views reachable on the proposed floor plan. No cutaway walls.
views=[('Room',(0,1.60,-2.8),(0,1.05,.7),24),('Equipment',(1.7,1.60,.25),(-.1,1.25,1.9),38),('Character',(1.0,1.60,.4),(1.15,1.43,-1.4),40),('Doorway',(0,1.60,-5.5),(0,1.25,.4),27)]
requested=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
rendered_views=[]
for name,p,target,lens in views:
    camera.location=pos(p);camera.rotation_euler=(Vector(pos(target))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.lens=lens
    sc.render.filepath=str(ART/'Previews'/('Offline_Laboratory_'+name+'.png'))
    if name=='Room':bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'LaboratoryAssembly.blend'))
    if not requested or name in requested:
        bpy.ops.render.render(write_still=True);rendered_views.append(name)
(ART/'Source'/'AssemblyAudit.json').write_text(json.dumps({'kind':'Blender offline spatial audit; NOT Unity evidence','layout_source':'Assets/SecondPerson/Editor/LaboratoryBuilder.cs','camera_eye_height_m':1.6,'views':[v[0] for v in views],'rendered_views_this_run':rendered_views,'previous_views_may_predate_movable_part_fix':bool(requested),'limitations':['No Unity collision or camera operation tested','Offline Cycles lighting differs from URP','No runtime state or UI present']},indent=2),encoding='utf8')

