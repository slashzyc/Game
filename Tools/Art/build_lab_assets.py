"""Original laboratory assets. Run with Blender 4.5 LTS --background --python.
Output is actual mesh FBX and editable .blend, not a Unity runtime capture.
All source geometry uses meters, Z up, operator-facing side at -Y.
"""
import bpy, math, json, pathlib
from mathutils import Vector, Matrix
ROOT = pathlib.Path(__file__).resolve().parents[2]
ART = ROOT / 'Assets/SecondPerson/Art'
MODELS, SOURCE, PREVIEW = ART/'Models', ROOT/'Tools/Art/BlenderSource', ART/'Previews'
for p in [MODELS,SOURCE,PREVIEW]: p.mkdir(parents=True,exist_ok=True)
M={}
def mat(name,color,metal=0,rough=.5,emission=0,alpha=1):
    m=bpy.data.materials.new(name);m.diffuse_color=(*color,alpha);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,alpha)
    p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough
    p.inputs['Alpha'].default_value=alpha
    if emission:p.inputs['Emission Color'].default_value=(*color,1);p.inputs['Emission Strength'].default_value=emission
    if alpha<1:p.inputs['Transmission Weight'].default_value=.55;m.surface_render_method='DITHERED'
    
    texture=ART/'Textures'/(name+'_BaseColor.png')
    if texture.exists():
        node=m.node_tree.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(texture),check_existing=True);m.node_tree.links.new(node.outputs['Color'],p.inputs['Base Color'])
    roughtex=ART/'Textures'/(name+'_Roughness.png')
    if roughtex.exists():
        node=m.node_tree.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(roughtex),check_existing=True);node.image.colorspace_settings.name='Non-Color';m.node_tree.links.new(node.outputs['Color'],p.inputs['Roughness'])
    M[name]=m;return m
def materials():
    M.clear()
    mat('SP_CeramicPaint',(.56,.60,.61),.05,.38)
    mat('SP_Powdercoat',(.12,.18,.20),.1,.49)
    mat('SP_Aluminium',(.45,.50,.51),.82,.28)
    mat('SP_BrushedSteel',(.26,.30,.31),.86,.32)
    mat('SP_Rubber',(.024,.031,.034),0,.86)
    mat('SP_Copper',(.48,.23,.11),.8,.3)
    mat('SP_Glass',(.22,.38,.40),.02,.1,alpha=.16)
    mat('SP_Screen',(.014,.043,.054),.1,.26)
    mat('SP_Cyan',(.16,.55,.62),.05,.3,emission=1.4)
    mat('SP_WarmLight',(.95,.72,.42),0,.3,emission=2.3)
    mat('SP_Paper',(.83,.79,.65),0,.92)
    mat('SP_Ink',(.035,.055,.057),0,.82)
    mat('SP_Wood',(.31,.18,.10),0,.48)
    mat('SP_Amber',(.65,.34,.08),.2,.4,emission=.5)
    mat('SP_Red',(.35,.065,.045),0,.52)
    for name in ['SP_Wood','SP_Powdercoat','SP_Paper']:
        m=M[name];nt=m.node_tree;p=nt.nodes.get('Principled BSDF')
        noise=nt.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=110
        bump=nt.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.1;bump.inputs['Distance'].default_value=.001
        nt.links.new(noise.outputs['Fac'],bump.inputs['Height']);nt.links.new(bump.outputs['Normal'],p.inputs['Normal'])
def finish(o,name,ma,bevel=0):
    o.name=name;o.data.materials.append(M[ma])
    if bevel:
        b=o.modifiers.new('Manufactured edge radius','BEVEL');b.width=bevel;b.segments=3
        b.affect='EDGES'
        bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=b.name)
    if o.type=='MESH':
        for p in o.data.polygons:p.use_smooth=True
        n=o.modifiers.new('Weighted face normals','WEIGHTED_NORMAL');n.keep_sharp=True;n.weight=40
        try:bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=n.name)
        except RuntimeError:pass
    return o
def box(n,loc,size,ma='SP_CeramicPaint',b=.008):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return finish(o,n,ma,min(b,min(size)*.22))
def cyl(n,loc,r,depth,ma='SP_Aluminium',rot=(0,0,0),verts=48):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=depth,location=loc,rotation=rot)
    return finish(bpy.context.object,n,ma,min(.003,depth*.12,r*.12))
def tor(n,loc,r,t,ma='SP_Aluminium',rot=(math.pi/2,0,0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=t,major_segments=64,minor_segments=12,location=loc,rotation=rot)
    return finish(bpy.context.object,n,ma)
def tube(n,points,r,ma='SP_Rubber'):
    c=bpy.data.curves.new(n,'CURVE');c.dimensions='3D';c.resolution_u=12;c.bevel_depth=r;c.bevel_resolution=3
    s=c.splines.new('BEZIER');s.bezier_points.add(len(points)-1)
    for p,co in zip(s.bezier_points,points):p.co=co;p.handle_left_type='AUTO';p.handle_right_type='AUTO'
    o=bpy.data.objects.new(n,c);bpy.context.collection.objects.link(o);o.data.materials.append(M[ma]);return o
def rod(n,a,b,r,ma='SP_Aluminium'):
    a,b=Vector(a),Vector(b);o=cyl(n,(a+b)/2,r,(b-a).length,ma);o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();return o
def text(n,body,loc,size=.035,ma='SP_Ink',rot=(math.pi/2,0,0),align='LEFT'):
    c=bpy.data.curves.new(n,'FONT');c.body=body;c.size=size;c.extrude=.0003;c.align_x=align;c.align_y='CENTER'
    o=bpy.data.objects.new(n,c);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=rot;o.data.materials.append(M[ma]);return o
def bolt(n,loc,rot=(math.pi/2,0,0)):
    cyl(n+'_washer',loc,.012,.003,'SP_BrushedSteel',rot)
    o=cyl(n,Vector(loc)+Vector((0,-.002,0)),.007,.006,'SP_Aluminium',rot,6)
def empty(n,loc):
    o=bpy.data.objects.new(n,None);bpy.context.collection.objects.link(o);o.location=loc;o.empty_display_size=.05;return o

def parent_keep_world(child,parent):
    # Newly created empties need dependency-graph evaluation before their world
    # matrices can be used. Otherwise child translation is applied twice.
    bpy.context.view_layer.update()
    world=child.matrix_world.copy()
    child.parent=parent
    child.matrix_parent_inverse=parent.matrix_world.inverted()
    child.matrix_basis=world
    bpy.context.view_layer.update()
    assert max(abs(child.matrix_world[r][c]-world[r][c]) for r in range(4) for c in range(4))<1e-5, child.name
def screen(n,loc,w=.4,h=.25):
    x,y,z=loc
    box(n+'_Bezel',(x,y,z),(w+.045,.042,h+.045),'SP_Rubber',.012)
    box(n+'_Display',(x,y-.023,z),(w,.004,h),'SP_Screen',.004)
    text(n+'_Label','MATERIALS / 2041',(x-w*.43,y-.028,z+h*.32),w*.052,'SP_Cyan')
    for i in range(4):
        box(n+'_Rule'+str(i),(x,y-.029,z+.015-i*.028),(w*.82,.001,.0014),'SP_Cyan',0)
    text(n+'_State','STANDBY',(x-w*.43,y-.031,z-h*.29),w*.06,'SP_Cyan')
def base_table(w=2.4,d=1.3,z=.86):
    box('InstrumentTop',(0,0,z),(w,d,.1),'SP_BrushedSteel',.018)
    box('TopInsert',(0,0,z+.055),(w-.08,d-.08,.018),'SP_Powdercoat',.008)
    for x in [-w/2+.11,w/2-.11]:
        for y in [-d/2+.11,d/2-.11]:
            box('LoadBearingLeg',(x,y,z/2),(.075,.075,z-.08),'SP_BrushedSteel',.009)
            cyl('LevelingFoot',(x,y,.038),.065,.065,'SP_Rubber')
    for y in [-d/2+.12,d/2-.12]:box('CrossMember',(0,y,.2),(w-.2,.05,.065),'SP_Aluminium')
    for x in [-w/2+.12,w/2-.12]:box('SideBrace',(x,0,.24),(.05,d-.2,.06),'SP_Aluminium')
def apparatus():
    base_table()
    box('ControlCabinet',(.70,.04,.49),(.65,.94,.58),'SP_CeramicPaint',.025)
    box('CabinetDoor',(.70,-.445,.49),(.59,.02,.52),'SP_Powdercoat',.01)
    box('CabinetHandle',(.93,-.47,.56),(.016,.026,.15),'SP_Aluminium',.005)
    for i in range(12):box('CabinetVent'+str(i),(.62,-.458,.30+i*.015),(.30,.003,.006),'SP_Rubber',.001)
    # Chamber is genuinely hollow: annular mesh rather than an opaque full cylinder.
    cx,cy,cz=-.34,.04,1.35
    verts=[];faces=[];N=128
    for y in [-.35,.35]:
        for r in [.36,.325]:
            for i in range(N):a=2*math.pi*i/N;verts.append((cx+r*math.cos(a),cy+y,cz+r*math.sin(a)))
    for ringA,ringB in [(0,2),(1,3),(0,1),(2,3)]:
        for i in range(N):j=(i+1)%N;faces.append((ringA*N+i,ringA*N+j,ringB*N+j,ringB*N+i))
    me=bpy.data.meshes.new('ChamberWall');me.from_pydata(verts,[],faces);me.update();o=bpy.data.objects.new('VacuumChamberShell',me);bpy.context.collection.objects.link(o);o.data.materials.append(M['SP_BrushedSteel'])
    for p in o.data.polygons:p.use_smooth=True
    for y in [-.33,.39]:
        tor('ChamberFlange',(cx,y,cz),.355,.037)
        for i in range(12):a=2*math.pi*i/12;bolt('FlangeBolt',(cx+.355*math.cos(a),y-.035,cz+.355*math.sin(a)))
    for x in [cx-.27,cx+.27]:
        box('VibrationIsolator',(x,.04,.97),(.18,.45,.1),'SP_Rubber')
        box('ChamberSaddle',(x,.04,1.04),(.1,.38,.16),'SP_Aluminium',.022)
    cyl('ViewportGlass',(cx,-.373,cz),.315,.009,'SP_Glass',(math.pi/2,0,0))
    tor('ViewportSeal',(cx,-.376,cz),.315,.009,'SP_Rubber')
    cyl('RearCap',(cx,.405,cz),.325,.022,'SP_Aluminium',(math.pi/2,0,0))
    box('SampleStage',(cx,-.01,1.17),(.23,.23,.045),'SP_Copper')
    box('SampleCoupon',(cx,-.035,1.20),(.07,.07,.015),'SP_CeramicPaint',.002)
    for x in [cx-.13,cx+.13]:
        for z in [1.23,1.28,1.33,1.38,1.43]:tor('CoilTurn',(x,.05,z),.07,.009,'SP_Copper',(0,math.pi/2,0))
    cyl('TopValve',(cx,.06,1.76),.06,.18,'SP_BrushedSteel')
    tor('ValveHandwheel',(cx,.06,1.87),.087,.012,'SP_Red',(0,0,0))
    for a in [0,math.pi/2]:rod('ValveSpoke',(cx-.07*math.cos(a),.06-.07*math.sin(a),1.87),(cx+.07*math.cos(a),.06+.07*math.sin(a),1.87),.007,'SP_Red')
    screen('Controller',(.69,-.41,1.35),.48,.31)
    box('ControllerStem',(.69,-.37,1.09),(.07,.07,.35),'SP_Aluminium')
    box('ControlShelf',(.69,-.41,.98),(.7,.40,.075),'SP_Powdercoat')
    for i in range(3):cyl('Selector'+str(i),(.44+i*.11,-.60,1.0),.026,.021,'SP_Rubber',(math.pi/2,0,0))
    cyl('PowerIndicator',(.98,-.598,1.0),.011,.01,'SP_Cyan',(math.pi/2,0,0))
    box('SensorSocketHousing',(.64,-.57,1.073),(.16,.12,.11),'SP_Aluminium',.012)
    cyl('SensorSocketBore',(.64,-.57,1.135),.025,.012,'SP_Rubber')
    empty('SensorSocket',(.64,-.57,1.14))
    text('SocketMark','S-17',(.57,-.633,1.075),.022)
    tube('SensorSignalCable',[(.64,-.51,1.07),(.72,-.22,.97),(.18,.15,.97),(.02,.30,1.14)],.012)
    tube('VacuumFeed',[(-.70,.2,1.35),(-.93,.23,1.25),(-.94,.4,.45),(-.72,.32,.3)],.035)
    box('VacuumPump',(-.59,.24,.37),(.43,.53,.27),'SP_Powdercoat',.035)
    for i in range(9):box('PumpCoolingFin',(-.83+i*.055,.24,.38),(.014,.57,.29),'SP_BrushedSteel',.003)
    for x in [-1.11,1.11]:
        for y in [-.57,.57]:bolt('TopFastener',(x,y,.922),(0,0,0))
    box('EquipmentPlate',(-.65,-.659,.86),(.68,.012,.055),'SP_Paper',.003)
    text('EquipmentID','QC / MATERIALS  |  07',(-.95,-.668,.86),.026)
    text('SafetyLabel','VENT BEFORE OPENING',(-.60,-.416,1.68),.022,'SP_Paper')
def sensor():
    cyl('SensorConnector',(0,0,.018),.019,.036,'SP_Copper')
    cyl('SensorBody',(0,0,.095),.036,.135,'SP_Aluminium')
    for z in [.035,.055,.13,.153]:tor('GripRib',(0,0,z),.036,.003,'SP_Rubber',(0,0,0))
    box('SensorIdentity',(0,-.035,.1),(.041,.006,.07),'SP_Paper',.003)
    text('SensorSerial','S-17',(0,-.039,.112),.014,'SP_Ink',align='CENTER')
    text('SensorRange','0-80',(0,-.039,.091),.009,'SP_Ink',align='CENTER')
    cyl('SensorCap',(0,0,.174),.03,.025,'SP_Powdercoat')
    cyl('SensorOptic',(0,0,.194),.018,.018,'SP_Glass')
    tor('OpticalRim',(0,0,.198),.018,.004,'SP_Aluminium',(0,0,0))
    empty('HandGrip',(0,0,.1));empty('Connector',(0,0,0))
def calibration():
    base_table(1.3,.7,.88)
    box('CeramicReference',(0,.08,.965),(.65,.4,.055),'SP_CeramicPaint',.015)
    box('CradleBase',(0,-.18,.95),(.23,.23,.04),'SP_Powdercoat')
    for x in [-.067,.067]:box('CradleJaw',(x,-.18,.994),(.035,.1,.06),'SP_Rubber')
    empty('SensorCradle',(0,-.18,1.0))
    screen('ReferenceMeter',(.40,.16,1.115),.26,.17)
    box('MeterStand',(.4,.18,.99),(.06,.06,.16),'SP_Aluminium')
    for y in [.02,.13]:
        cyl('ReferenceSocket',(-.19,y,1.01),.035,.035,'SP_Aluminium')
        cyl('ReferenceRecess',(-.19,y,1.033),.022,.012,'SP_Rubber')
    tube('MeterCable',[(.35,.18,1.05),(.22,.28,1),(.04,.28,.96),(-.19,.13,1)],.009)
    box('CalibrationSheet',(-.38,-.19,.942),(.27,.25,.002),'SP_Paper',0)
    text('CalibrationDate','CAL 2041-09',(-.50,-.27,.945),.022,'SP_Ink',(0,0,0))
    for i in range(6):box('RecordLine',(-.38,-.23+i*.03,.944),(.21,.001,.001),'SP_Ink',0)
def workbench():
    box('WalnutDeskTop',(0,0,.77),(1.8,.78,.055),'SP_Wood',.013)
    for x in [-.76,.76]:
        for y in [-.28,.28]:box('DeskLeg',(x,y,.37),(.045,.045,.74),'SP_Powdercoat')
    box('RearCableTray',(0,.28,.65),(1.52,.1,.07),'SP_Powdercoat')
    box('DrawerCabinet',(.51,.02,.42),(.51,.60,.62),'SP_CeramicPaint',.02)
    for z in [.24,.44,.64]:
        box('DrawerFace',(.51,-.289,z),(.48,.024,.18),'SP_Powdercoat')
        rod('DrawerPull',(.35,-.317,z+.04),(.67,-.317,z+.04),.008)
    screen('DesktopMonitor',(-.23,.20,1.10),.55,.32)
    box('MonitorStem',(-.23,.22,.92),(.045,.04,.25),'SP_Aluminium')
    box('MonitorFoot',(-.23,.19,.809),(.28,.18,.015),'SP_BrushedSteel')
    box('Keyboard',(-.23,-.13,.81),(.46,.16,.022),'SP_Rubber')
    for row in range(4):
        for col in range(13):box('Key',(-.43+col*.032,-.19+row*.033,.825),(.025,.026,.009),'SP_CeramicPaint',.002)
    box('MousePad',(.17,-.11,.801),(.18,.20,.003),'SP_Powdercoat')
    box('Mouse',(.16,-.10,.82),(.052,.084,.035),'SP_Rubber',.015)
    for i in range(4):box('Notes',(-.65,-.1+i*.002,.802+i*.001),(.24,.28,.001),'SP_Paper',0)
    text('HandwrittenEquation','dF = - S dT',(-.75,-.12,.81),.024,'SP_Ink',(0,0,0))
    rod('Pencil',(-.77,-.28,.81),(-.53,-.20,.81),.004,'SP_Wood')
    cyl('Cup',(.68,-.12,.86),.041,.11,'SP_CeramicPaint')
    cyl('Coffee',(.68,-.12,.917),.036,.001,'SP_Wood')
    tor('CupHandle',(.73,-.12,.86),.031,.006,'SP_CeramicPaint',(math.pi/2,0,0))
def tasklamp():
    cyl('LampBase',(0,0,.018),.13,.036,'SP_Powdercoat')
    rod('LampLowerArm',(0,0,.045),(.04,.02,.42),.013,'SP_BrushedSteel')
    cyl('LowerPivot',(.04,.02,.42),.032,.06,'SP_Aluminium',(math.pi/2,0,0))
    rod('LampUpperArm',(.04,.02,.42),(-.19,.02,.62),.013,'SP_BrushedSteel')
    box('LampShade',(-.25,.02,.625),(.26,.14,.055),'SP_Powdercoat',.017)
    box('LampDiffuser',(-.25,.02,.596),(.235,.115,.006),'SP_WarmLight',.003)
    tube('LampFlex',[(.035,.04,.04),(.08,.05,.30),(.07,.05,.42),(-.10,.05,.55),(-.22,.05,.62)],.004)
def powercabinet():
    box('PowerCabinetBody',(0,0,.39),(.8,.6,.70),'SP_CeramicPaint',.028)
    for x in [-.31,.31]:
        for y in [-.22,.22]:cyl('RubberFoot',(x,y,.025),.04,.05,'SP_Rubber')
    box('FrontServiceDoor',(0,-.307,.39),(.73,.022,.63),'SP_Powdercoat',.015)
    for x in [-.32,.32]:
        for z in [.13,.65]:bolt('DoorFastener',(x,-.322,z))
    box('BreakerBacking',(-.18,-.325,.55),(.12,.02,.17),'SP_Rubber',.008)
    lever=box('BreakerHandle',(-.18,-.36,.58),(.07,.045,.08),'SP_Amber',.009)
    pivot=empty('BreakerPivot',(-.18,-.34,.55))
    parent_keep_world(lever,pivot)
    for i in range(3):cyl('StatusLamp',(.10+i*.07,-.33,.61),.012,.008,'SP_Cyan' if i==0 else 'SP_Rubber',(math.pi/2,0,0))
    text('PowerLabel','BACKUP / 04',(-.06,-.338,.54),.024,'SP_Paper')
    for z in [.16,.18,.20,.22,.24,.26,.28]:
        box('CoolingSlot',(0,-.322,z),(.48,.006,.007),'SP_Rubber',.002)
    box('WarningPlate',(.12,-.327,.40),(.26,.007,.063),'SP_Paper',.002)
    text('WarningText','ISOLATE BEFORE SERVICE',(-.002,-.333,.4),.011,'SP_Ink')
    for x in [-.29,.29]:
        rod('TopHandleLeg',(x,-.05,.74),(x,-.05,.78),.011)
        rod('TopHandleLeg',(x,.12,.74),(x,.12,.78),.011)
        rod('TopHandleGrip',(x,-.05,.78),(x,.12,.78),.013,'SP_Rubber')
    tube('PowerCable',[(.30,.20,.64),(.40,.30,.61),(.44,.30,.30),(.37,.25,.06),(.1,.23,.06)],.018)
def samplecabinet():
    for x in [-.585,.585]:box('CabinetSide',(x,0,1.10),(.03,.48,2.12),'SP_CeramicPaint',.009)
    box('CabinetBack',(0,.225,1.10),(1.14,.03,2.12),'SP_Powdercoat')
    for z in [.055,2.145]:box('CabinetEnd',(0,0,z),(1.2,.48,.03),'SP_CeramicPaint',.008)
    for z in [.25,.69,1.13,1.57,2.01]:
        box('Shelf',(0,0,z),(1.13,.43,.022),'SP_Aluminium',.004)
        box('ShelfLip',(0,-.215,z+.018),(1.13,.012,.04),'SP_Powdercoat',.002)
    for row,z in enumerate([.29,.73,1.17,1.61]):
        for col,x in enumerate([-.43,-.21,.01,.23,.45]):
            box('SampleTray',(x,-.03,z),(.17,.26,.022),'SP_Powdercoat',.007)
            for y in [-.10,.04]:
                cyl('SealedSampleVial',(x,y,z+.1),.034,.17,'SP_Glass')
                cyl('VialBase',(x,y,z+.023),.034,.018,'SP_Aluminium')
                cyl('VialLid',(x,y,z+.187),.038,.026,'SP_Powdercoat')
                box('VialPaperLabel',(x,y-.034,z+.10),(.045,.003,.045),'SP_Paper',.001)
            text('TrayCode',f'{row+1}{col+1}',(x-.025,-.168,z+.018),.022,'SP_Paper')
    for side,x in [('Left',-.29),('Right',.29)]:
        parts=[]
        parts.append(box('SlidingGlass'+side,(x,-.252,1.11),(.54,.009,1.93),'SP_Glass',.002))
        for dx in [-.275,.275]:parts.append(box('DoorFrame'+side,(x+dx,-.26,1.11),(.018,.025,1.97),'SP_Aluminium',.004))
        for z in [.13,2.09]:parts.append(box('DoorRail'+side,(x,-.26,z),(.55,.025,.018),'SP_Aluminium',.003))
        parts.append(rod('DoorHandle'+side,(x+(.22 if side=='Left' else -.22),-.285,1.04),(x+(.22 if side=='Left' else -.22),-.285,1.22),.01,'SP_Powdercoat'))
        e=empty('Door'+side,(x,-.25,1.1))
        for o in parts:parent_keep_world(o,e)
    text('CabinetID','MATERIAL ARCHIVE / CONTROLLED SAMPLES',(-.53,-.255,2.12),.025,'SP_Ink')
def recycling():
    box('BinBottom',(0,0,.035),(.38,.32,.04),'SP_Powdercoat',.014)
    for x in [-.185,.185]:box('BinSide',(x,0,.22),(.018,.32,.37),'SP_CeramicPaint',.006)
    for y in [-.15,.15]:box('BinSide',(0,y,.22),(.36,.018,.37),'SP_CeramicPaint',.006)
    lid=box('ReturnLid',(0,.06,.415),(.39,.22,.02),'SP_Powdercoat',.008)
    hinge=empty('LidHinge',(0,.16,.415))
    parent_keep_world(lid,hinge)
    box('ReturnSlot',(0,-.10,.41),(.31,.075,.012),'SP_Rubber',.004)
    box('ReturnLabel',(0,-.162,.27),(.25,.006,.1),'SP_Paper',.003)
    text('ReturnText','SAMPLE RETURN',(-.11,-.167,.285),.025)
    text('ReturnSubText','KEEP TRACEABILITY',(-.11,-.167,.25),.017)
def export_static_fbx(path,root):
    # Blender's space baking misrotates grandchildren under moving Empty nodes.
    # For the three articulated props, move only the export root coordinate frame
    # while preserving child world matrices; restore the editable source afterward.
    nested=root.name in {'PowerCabinet','SampleCabinet','ReturnContainer'}
    bpy.context.view_layer.update()
    saved={o:(o.matrix_basis.copy(),o.matrix_parent_inverse.copy()) for o in bpy.context.scene.objects}
    try:
        if nested:
            for ob in bpy.context.scene.objects:
                if ob.parent:
                    world=ob.matrix_world.copy();parent_world=ob.parent.matrix_world.copy()
                    ob.matrix_parent_inverse=Matrix.Identity(4);ob.matrix_basis=parent_world.inverted()@world
                    bpy.context.view_layer.update()
            child_worlds={ob:ob.matrix_world.copy() for ob in root.children}
            root.matrix_world=Matrix.Rotation(math.pi/2,4,'X');bpy.context.view_layer.update()
            for ob,world in child_worlds.items():
                ob.matrix_parent_inverse=Matrix.Identity(4);ob.matrix_basis=root.matrix_world.inverted()@world
                bpy.context.view_layer.update()
        bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'EMPTY','MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=not nested,path_mode='RELATIVE')
    finally:
        for ob,(basis,parent_inverse) in saved.items():ob.matrix_parent_inverse=parent_inverse;ob.matrix_basis=basis
        bpy.context.view_layer.update()

def finish_asset(name,fn):
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    for old_material in list(bpy.data.materials):
        if old_material.users==0:bpy.data.materials.remove(old_material)
    materials();fn()
    if name in ['SampleCabinet','ReturnContainer']:
        x,y,h,r=(.49,.18,.04,.03) if name=='SampleCabinet' else (.145,.12,.015,.02)
        for i,(xx,yy) in enumerate([(-x,-y),(-x,y),(x,-y),(x,y)]):
            cyl('FloorSupport_'+str(i),(xx,yy,h/2),r,h,'SP_Rubber')
    meshes=[]
    for o in list(bpy.context.scene.objects):
        if o.type in {'CURVE','FONT'}:
            bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.convert(target='MESH')
        if o.type=='MESH':
            meshes.append(o)
            if not o.data.uv_layers:
                bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.015);bpy.ops.object.mode_set(mode='OBJECT')
    root=empty(name,(0,0,0))
    for o in list(bpy.context.scene.objects):
        if o!=root and o.parent is None:o.parent=root
    bpy.context.scene.unit_settings.system='METRIC'
    bpy.ops.object.select_all(action='SELECT')
    export_static_fbx(MODELS/(name+'.fbx'),root)
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/(name+'.blend')))
    stats={'name':name,'objects':len(meshes),'vertices':sum(len(o.data.vertices) for o in meshes),'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes),'source_axes':'Z up; front -Y','fbx_axes':'-Z forward / Y up'}
    (ART/'Source'/(name+'.json')).write_text(json.dumps(stats,indent=2),encoding='utf8');print('ASSET_READY',stats,flush=True)
    # A neutral asset preview only. Never evidence of Unity import or gameplay.
    for o in bpy.context.scene.objects:o.select_set(False)
    size=max(max(o.dimensions) for o in meshes);target=Vector((0,0,.9 if name=='LabApparatus' else .65 if name in ['Workbench','CalibrationStation'] else .30 if name=='TaskLamp' else .10))
    distance=4.1 if name=='LabApparatus' else 3.0 if name in ['Workbench','CalibrationStation'] else 1.3 if name=='TaskLamp' else .55
    
    if name in ['SampleCabinet','PowerCabinet','ReturnContainer']:
        target=Vector((0,0,{'SampleCabinet':1.1,'PowerCabinet':.4,'ReturnContainer':.21}[name]));distance={'SampleCabinet':3.2,'PowerCabinet':1.8,'ReturnContainer':1.05}[name]
    bpy.ops.object.camera_add(location=target+Vector((distance*.67,-distance,distance*.55)));cam=bpy.context.object;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=distance*.92;bpy.context.scene.camera=cam
    for loc,power,sz in [((2,-3,4),800,3),((-3,-1,2),450,3),((0,3,3),900,2)]:
        bpy.ops.object.light_add(type='AREA',location=loc);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=sz;l.rotation_euler=(target-l.location).to_track_quat('-Z','Y').to_euler()
    box('PreviewFloor',(0,0,-.035),(200,200,.05),'SP_Powdercoat',0)
    sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=32;sc.world.color=(.17,.17,.17);sc.view_settings.view_transform='AgX';sc.render.resolution_x=1600;sc.render.resolution_y=1200;sc.render.resolution_percentage=100
    sc.render.use_stamp=True;sc.render.use_stamp_note=True;sc.render.stamp_note_text='BLENDER ASSET PREVIEW - NOT UNITY GAMEPLAY';sc.render.stamp_font_size=18;sc.render.use_stamp_date=False;sc.render.use_stamp_time=False;sc.render.use_stamp_frame=False;sc.render.use_stamp_render_time=False;sc.render.use_stamp_filename=False;sc.render.use_stamp_camera=False;sc.render.use_stamp_scene=False
    sc.render.filepath=str(PREVIEW/('Offline_'+name+'.png'));bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    import sys
    entries=[('LabApparatus',apparatus),('SensorS17',sensor),('CalibrationStation',calibration),('Workbench',workbench),('TaskLamp',tasklamp),('PowerCabinet',powercabinet),('SampleCabinet',samplecabinet),('ReturnContainer',recycling)]
    only=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    for n,f in entries:
        if not only or n in only:finish_asset(n,f)


