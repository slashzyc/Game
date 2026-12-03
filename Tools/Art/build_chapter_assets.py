"""Original chapter furniture kit. Metric editable meshes, texture-backed surfaces, unit-root FBX.
All objects have real manufacturing thickness, bevels and constructed supports.
Blender Z-up; front -Y. No room or chair is represented by a single primitive.
"""
import bpy,sys,pathlib,math,json
from mathutils import Vector
sys.path.insert(0,str(pathlib.Path(__file__).parent))
import build_lab_assets as a
ROOT=a.ROOT;ART=a.ART
B=a.box;C=a.cyl;R=a.rod;T=a.tube

def materials():
    a.materials()
    for s in json.loads((ART/'Source/ChapterMaterials.json').read_text())['materials']:
        m=a.mat(s['name'],(.5,.5,.5),s['metallic'],s['roughness'])
        n=m.node_tree.nodes.new('ShaderNodeTexImage');n.image=bpy.data.images.load(str(ART/'Textures'/s['normalTexture']),check_existing=True);n.image.colorspace_settings.name='Non-Color'
        normal=m.node_tree.nodes.new('ShaderNodeNormalMap');normal.inputs['Strength'].default_value=.5;m.node_tree.links.new(n.outputs['Color'],normal.inputs['Color']);m.node_tree.links.new(normal.outputs['Normal'],m.node_tree.nodes.get('Principled BSDF').inputs['Normal'])

def label(n,body,loc,w=.15):a.text(n,body,loc,w/len(body)*1.4,'SP_Ink')
def feet(x,y,z=.025):
    for xx in [-x,x]:
        for yy in [-y,y]:C('Rubber leveling foot',(xx,yy,z),.032,z*2,'SP_Rubber')
def handle(x,y,z,w=.15):
    R('Handle stand',(x-w/2,y+.015,z),(x-w/2,y-.025,z),.007);R('Handle stand',(x+w/2,y+.015,z),(x+w/2,y-.025,z),.007);R('Brushed pull',(x-w/2,y-.025,z),(x+w/2,y-.025,z),.009)
def drawers(x,y,z,w=.37):
    B('Drawer carcass',(x,y,z),(w,.58,.57),'SP_CeramicPaint',.012)
    for i in range(3):
        zz=z-.18+i*.18;B('Drawer face',(x,y-.301,zz),(w-.025,.026,.162),'CH_Oak',.008);handle(x,y-.323,zz+.03,.13)
        B('Card label',(x+.08,y-.34,zz-.025),(.075,.002,.027),'SP_Paper',.001)

def officedesk():
    B('Solid oak worktop',(0,0,.75),(1.8,.82,.055),'CH_Oak',.025)
    B('Front apron',(0,.12,.64),(1.65,.035,.14),'SP_Powdercoat')
    for x in [-.79,.79]:
        for y in [-.29,.29]:R('Welded square leg',(x,y,.04),(x,y,.72),.024,'SP_BrushedSteel')
    feet(.79,.29)
    drawers(-.55,.045,.37,.40)
    for x in [-.65,.65]:
        C('Cable grommet',(x,.29,.783),.033,.008,'SP_Rubber');C('Grommet center',(x,.29,.789),.018,.005,'SP_Ink')
    T('Power cable',[(.66,.3,.76),(.7,.43,.66),(.65,.42,.08),(.84,.43,.03)],.007)
    B('Cable tray',(0,.30,.64),(1.2,.12,.045),'SP_Aluminium')
    B('Desk organizer',(.65,.14,.81),(.25,.23,.035),'SP_Powdercoat')
    for i in range(4):B('Filed paper',(.65,.14,.831+i*.001),(.21,.19,.001),'SP_Paper',.0002)
    a.empty('WritingSurface',(-.40,-.13,.782))

def chair():
    C('Gas lift',(0,0,.25),.028,.33,'SP_Aluminium');C('Lift sleeve',(0,0,.21),.043,.23,'SP_Rubber')
    for i in range(5):
        q=i*math.tau/5;end=(.30*math.cos(q),.30*math.sin(q),.085);R('Cast base spoke',(0,0,.12),end,.022,'SP_Aluminium')
        C('Caster wheel',(end[0],end[1],.045),.045,.035,'SP_Rubber',(math.pi/2,0,q),32)
    B('Moulded seat pan',(0,0,.437),(.49,.49,.045),'SP_Powdercoat',.04)
    B('Upholstered seat',(0,-.015,.476),(.48,.47,.065),'CH_Fabric',.04)
    T('Backrest yoke',[(0,.18,.39),(0,.28,.53),(0,.27,.78)],.023,'SP_Aluminium')
    back=B('Contoured upholstered back',(0,.245,.795),(.46,.075,.49),'CH_Fabric',.035);back.rotation_euler.x=-.12
    for x in [-.285,.285]:
        T('Arm support',[(x*.8,.12,.43),(x,.14,.55),(x,-.04,.63)],.013,'SP_Powdercoat')
        B('Arm soft pad',(x,-.03,.65),(.065,.28,.033),'SP_Rubber',.014)
    R('Adjustment lever',(.16,.05,.42),(.29,.04,.39),.007,'SP_BrushedSteel');B('Lever grip',(.29,.02,.39),(.035,.07,.018),'SP_Rubber')

def conference():
    B('Conference oak top',(0,0,.765),(3.0,1.2,.07),'CH_Oak',.035)
    B('Black edge band',(0,0,.729),(2.97,1.17,.015),'SP_Powdercoat')
    for x in [-.92,.92]:
        B('Pedestal',(x,0,.38),(.10,.54,.65),'SP_BrushedSteel',.015)
        B('T foot',(x,0,.055),(.65,.74,.06),'SP_Powdercoat',.025)
        for y in [-.29,.29]:C('Floor pad',(x,y,.018),.055,.028,'SP_Rubber')
    B('Recessed cable trough',(0,.05,.806),(1.2,.12,.008),'SP_Rubber',.005)
    for x in [-.41,.41]:B('Flush connector cover',(x,.05,.812),(.18,.09,.008),'SP_Aluminium',.003)
    a.empty('SigningContact',(.65,-.43,.807))

def bookshelf():
    for x in [-.67,.67]:
        B('Shelf upright',(x,0,1.09),(.045,.43,2.12),'SP_Powdercoat');C('Shelf foot',(x,0,.023),.038,.045,'SP_Rubber')
        for z in [.3,.65,1,1.35,1.7,2.04]:
            C('Frame fastener',(x,-.221,z),.005,.003,'SP_Aluminium',(math.pi/2,0,0),8)
    B('Shelf back',(0,.205,1.09),(1.35,.022,2.1),'SP_Powdercoat')
    for row,z in enumerate([.09,.49,.89,1.29,1.69,2.08]):
        B('Folded steel shelf',(0,0,z),(1.31,.40,.024),'SP_CeramicPaint')
        B('Shelf lip',(0,-.201,z-.012),(1.31,.012,.046),'SP_CeramicPaint')
        if row==5:continue
        if row%2==0:
            for j in range(9):
                x=-.55+j*.13;ma=['SP_Powdercoat','CH_Oak','SP_CeramicPaint'][j%3]
                B('Archive binder',(x,.005,z+.175),(.085,.31,.31),ma,.004)
                B('Spine paper label',(x,-.155,z+.20),(.055,.003,.12),'SP_Paper',.001)
                C('Binder pull',(x,-.159,z+.075),.012,.004,'SP_Aluminium',(math.pi/2,0,0),24)
        else:
            for j in [-1,1]:
                x=j*.32;B('Acid free document box',(x,0,z+.145),(.53,.34,.26),'CH_Cardboard')
                B('Document box lid',(x,0,z+.283),(.55,.36,.028),'CH_Cardboard')
                B('Archive label',(x,-.176,z+.15),(.25,.002,.07),'SP_Paper',.001);label('Series number','2041 / '+str(row)+('A' if j<0 else 'B'),(x-.105,-.179,z+.15),.21)

def console():
    B('Console work surface',(0,0,.80),(2.0,.80,.07),'SP_Powdercoat',.025)
    for x in [-.79,.79]:
        B('Equipment pedestal',(x,.09,.39),(.29,.63,.72),'SP_CeramicPaint',.02)
        for i in range(7):B('Vent slot',(x,-.234,.27+i*.032),(.19,.004,.008),'SP_Rubber',.001)
        handle(x,-.25,.62,.16)
    feet(.79,.25)
    for x in [-.49,.49]:
        C('Screen post',(x,.24,.99),.021,.30);B('Screen foot',(x,.23,.844),(.28,.22,.016),'SP_Aluminium')
        a.screen('ConsoleLeft' if x<0 else 'ConsoleRight',(x,.25,1.20),.70,.41)
        B('Keyboard frame',(x,-.18,.858),(.52,.17,.035),'SP_Rubber',.012)
        for j in range(12):
            for k in range(4):B('Keycap',(x-.225+j*.041,-.235+k*.034,.881),(.034,.026,.008),'SP_CeramicPaint',.002)
    for x in [-.13,0,.13]:C('Status switch',(x,-.31,.853),.016,.014,'SP_Amber')
    T('Screen data cable',[(-.49,.27,1.05),(-.49,.37,.83),(-.5,.40,.15),(-.73,.40,.04)],.006)

def water():
    B('Dispenser body',(0,0,.54),(.38,.39,1.04),'SP_CeramicPaint',.025)
    B('Service door',(0,-.202,.31),(.31,.025,.54),'SP_Powdercoat',.014);handle(.08,-.222,.46,.08)
    B('Cup alcove back',(0,-.206,.81),(.30,.012,.25),'SP_Rubber')
    B('Drip tray',(0,-.24,.675),(.31,.16,.027),'SP_Aluminium')
    for x in [-.075,.075]:
        C('Tap',(x,-.23,.91),.018,.045,'SP_Aluminium',(math.pi/2,0,0));B('Tap paddle',(x,-.25,.94),(.032,.03,.047),'SP_Red' if x<0 else 'SP_Cyan')
    C('Water bottle neck',(0,0,1.10),.07,.12,'SP_CeramicPaint')
    C('Water bottle',(0,0,1.27),.145,.30,'SP_Glass');C('Bottle cap',(0,0,1.43),.12,.018,'SP_Cyan')
    for z in [1.16,1.23,1.30,1.37]:a.tor('Bottle moulding',(0,0,z),.145,.006,'SP_CeramicPaint',(0,0,0))
    feet(.135,.135)

def board():
    B('Cork backing',(0,0,.60),(1.60,.05,1.10),'CH_Cork',.012)
    for x in [-.82,.82]:B('Oak board frame',(x,-.01,.60),(.045,.065,1.18),'CH_Oak',.008)
    for z in [.02,1.18]:B('Oak board frame',(0,-.01,z),(1.68,.065,.045),'CH_Oak',.008)
    for i,(x,z) in enumerate([(-.54,.82),(.53,.78),(-.51,.30),(.48,.29)]):
        p=B('Pinned memo',(x,-.033,z),(.23,.003,.28),'SP_Paper',.001);p.rotation_euler.y=(-.05 if i%2 else .04)
        C('Push pin',(x,-.043,z+.12),.008,.012,'SP_Red' if i%2 else 'SP_Cyan',(math.pi/2,0,0),16)
        for k in range(4):B('Printed rule',(x,-.037,z+.06-k*.034),(.17,.001,.002),'SP_Ink',0)
    a.empty('CenterTextSurface',(0,-.04,.72))

def projection():
    B('Projection fabric',(0,0,1.5),(2.8,.025,1.62),'SP_Paper',.004)
    for x in [-1.43,1.43]:B('Black projection border',(x,0,1.5),(.05,.035,1.7),'SP_Rubber')
    for z in [.65,2.35]:C('Screen roller',(0,0,z),.036,2.94,'SP_Powdercoat',(0,math.pi/2,0))
    for x in [-1.25,1.25]:R('Screen wall bracket',(x,.02,2.35),(x,.17,2.35),.018)
    a.empty('ProjectionSurface',(0,-.019,1.5))

def cart():
    for z in [.17,.76]:
        B('Trolley shelf',(0,0,z),(.74,.44,.035),'SP_Aluminium',.012)
        for y in [-.225,.225]:B('Shelf rail',(0,y,z+.035),(.75,.015,.07),'SP_Powdercoat')
    for x in [-.33,.33]:
        for y in [-.18,.18]:
            R('Cart upright',(x,y,.10),(x,y,.85),.015);C('Rubber castor',(x,y,.065),.058,.04,'SP_Rubber',(math.pi/2,0,0),32)
    T('Push handle',[(.33,-.19,.82),(.43,-.19,.95),(.43,.19,.95),(.33,.19,.82)],.018,'SP_Powdercoat')
    for x in [-.22,0,.22]:
        C('Cleaning bottle',(x,0,.88),.055,.18,'SP_CeramicPaint');C('Bottle cap',(x,0,.98),.028,.025,'SP_Cyan');B('Bottle label',(x,-.055,.88),(.06,.002,.07),'SP_Paper',.001)
    B('Folded cleaning cloth',(.15,.02,.21),(.30,.25,.04),'CH_Fabric',.012)
    C('Supply bucket',(-.2,0,.34),.125,.29,'SP_Powdercoat');a.tor('Bucket rim',(-.2,0,.49),.125,.009,'SP_Aluminium',(0,0,0))

def door():
    # A solid lower panel with an actual glazed upper opening, built from stiles and rails.
    B('Door lower panel',(0,0,.73),(1.38,.065,1.42),'CH_Oak',.012)
    for x in [-.575,.575]:B('Door stile',(x,0,1.85),(.23,.065,.80),'CH_Oak')
    B('Door top rail',(0,0,2.245),(1.38,.065,.09),'CH_Oak')
    B('Door window',(0,0,1.84),(.92,.018,.70),'SP_Glass')
    for x in [-.47,.47]:B('Window gasket',(x,0,1.84),(.025,.074,.74),'SP_Rubber',.002)
    for z in [1.47,2.21]:B('Window gasket',(0,0,z),(.96,.074,.025),'SP_Rubber',.002)
    for y in [-.06,.06]:
        C('Door escutcheon',(.49,y,1.05),.04,.012,'SP_Aluminium',(math.pi/2,0,0));R('Lever handle',(.49,y,1.05),(.34,y,1.05),.012)
    for z in [.25,1.1,2.0]:C('Door hinge',(-.69,.02,z),.014,.085,'SP_BrushedSteel')
    B('Kick plate',(0,-.037,.16),(1.22,.005,.22),'SP_Aluminium')

def panel():
    B('Panel body',(0,0,.23),(.34,.065,.46),'SP_Powdercoat',.018)
    a.screen('PanelReadout',(0,-.046,.30),.24,.15)
    for x in [-.085,0,.085]:C('Panel button',(x,-.06,.105),.018,.016,'SP_Red' if x<0 else 'SP_Cyan',(math.pi/2,0,0))
    for x in [-.145,.145]:
        for z in [.025,.435]:C('Panel screw',(x,-.036,z),.006,.003,'SP_Aluminium',(math.pi/2,0,0),8)

def books():
    for i in range(4):
        w=.31-i*.014;d=.23+i*.006;z=.015+i*.036
        B('Book lower cover',(0,0,z),(w,d,.006),'CH_Oak' if i%2 else 'SP_Powdercoat',.002)
        B('Cream page block',(0,.004,z+.016),(w-.009,d-.008,.026),'SP_Paper',.002)
        B('Book upper cover',(0,0,z+.033),(w,d,.006),'CH_Oak' if i%2 else 'SP_Powdercoat',.002)
        B('Book bound spine',(-w/2+.003,0,z+.016),(.01,d,.035),'SP_CeramicPaint',.003)
    B('Loose annotation',(0,0,.151),(.27,.20,.002),'SP_Paper',.001)
    for i in range(7):B('Printed paragraph',(-.01,.065-i*.02,.153),(.19,.002,.001),'SP_Ink',0)

def tray():
    B('Foam tray base',(0,0,.035),(.42,.29,.06),'SP_Powdercoat',.012)
    for x in [-.205,.205]:B('Raised case side',(x,0,.075),(.012,.29,.08),'SP_Aluminium')
    for y in [-.14,.14]:B('Raised case side',(0,y,.075),(.42,.012,.08),'SP_Aluminium')
    for x in [-.14,0,.14]:
        for y in [-.07,.07]:
            C('Sample foil cup',(x,y,.075),.035,.025,'SP_Copper');B('Sample coupon',(x,y,.094),(.035,.028,.012),'SP_CeramicPaint',.002)
    B('TrayLid',(0,0,.128),(.43,.30,.016),'SP_Powdercoat',.009)
    a.empty('TrayCenter',(0,0,.10))

def bench():
    for x in [-.65,.65]:
        for y in [-.2,.2]:R('Bench leg',(x,y,.035),(x,y,.41),.025,'SP_Aluminium')
    feet(.65,.2)
    B('Bench support',(0,0,.395),(1.48,.49,.045),'SP_Powdercoat')
    for x in [-.52,0,.52]:
        B('Separate seat cushion',(x,0,.46),(.5,.54,.105),'CH_Fabric',.035)
        ob=B('Separate back cushion',(x,.24,.74),(.5,.10,.46),'CH_Fabric',.03);ob.rotation_euler.x=-.1
    for x in [-.79,.79]:T('Bench arm',[(x,.20,.39),(x,.22,.67),(x,-.20,.67),(x,-.20,.41)],.018,'SP_Aluminium')

def lampbar():
    B('Extruded pendant',(0,0,.06),(1.5,.22,.12),'SP_Aluminium',.018)
    B('Opal diffuser',(0,0,-.004),(1.42,.17,.014),'SP_WarmLight',.005)
    for x in [-.58,.58]:R('Pendant suspension',(x,0,.12),(x,0,.32),.004,'SP_BrushedSteel')

ENTRIES=[('OfficeDesk',officedesk),('OfficeChair',chair),('ConferenceTable',conference),('ArchiveShelf',bookshelf),('ControlConsole',console),('WaterDispenser',water),('CorkBoard',board),('ProjectionScreen',projection),('UtilityCart',cart),('DoorLeaf',door),('WallControlPanel',panel),('BookStack',books),('SampleTray',tray),('WaitingBench',bench),('PendantLight',lampbar)]

def finish(name,fn):
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    for m in list(bpy.data.materials):
        if m.users==0:bpy.data.materials.remove(m)
    materials();fn()
    for o in list(bpy.context.scene.objects):
        if o.type in {'CURVE','FONT'}:
            bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.convert(target='MESH')
    if name in ['BookStack','ConferenceTable','UtilityCart','SampleTray']:
        bpy.context.view_layer.update()
        minz=min((o.matrix_world@Vector(v)).z for o in bpy.context.scene.objects if o.type=='MESH' for v in o.bound_box)
        for o in bpy.context.scene.objects:o.location.z-=minz
    # Retain named screens, moving lid and semantic anchors. Merge static geometry by surface.
    groups={}
    for o in list(bpy.context.scene.objects):
        if o.type=='MESH' and not any(k in o.name for k in ['_Display','TrayLid']):groups.setdefault(o.data.materials[0].name,[]).append(o)
    for ma,obs in groups.items():
        if len(obs)>1:
            bpy.ops.object.select_all(action='DESELECT')
            for o in obs:o.select_set(True)
            bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.join();obs[0].name=name+'_'+ma
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    for o in meshes:
        # Consistent world-scale texture UVs; box projections have no Blender-only textures.
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
        if not o.data.uv_layers:
            bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.01);bpy.ops.object.mode_set(mode='OBJECT')
    root=a.empty(name,(0,0,0))
    for o in list(bpy.context.scene.objects):
        if o!=root and not o.parent:a.parent_keep_world(o,root)
    bpy.context.scene.unit_settings.system='METRIC';bpy.context.view_layer.update()
    verts=[o.matrix_world@Vector(v) for o in meshes for v in o.bound_box]
    lo=[min(v[k] for v in verts) for k in range(3)];hi=[max(v[k] for v in verts) for k in range(3)]
    bpy.ops.object.select_all(action='SELECT');a.export_static_fbx(ART/'Models'/(name+'.fbx'),root)
    for im in bpy.data.images:
        if im.source=='FILE' and im.filepath:
            p=pathlib.Path(bpy.path.abspath(im.filepath))
            if p.exists() and p.parent==ART/'Textures':im.filepath=bpy.path.relpath(str(p),start=str(a.SOURCE))
    bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(a.SOURCE/(name+'.blend')))
    record=dict(name=name,source_axes='Z up / front -Y',bounds_min=lo,bounds_max=hi,dimensions=[hi[k]-lo[k] for k in range(3)],renderer_count=len(meshes),triangles=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes),materials=sorted({m.name for o in meshes for m in o.data.materials}),license='Original geometry and original CH texture maps, project-owned.')
    (ART/'Source'/(name+'.json')).write_text(json.dumps(record,indent=2),encoding='utf8');print('CHAPTER_ASSET_READY',name,record['dimensions'],flush=True)

if __name__=='__main__':
    only=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    for n,f in ENTRIES:
        if not only or n in only:finish(n,f)
