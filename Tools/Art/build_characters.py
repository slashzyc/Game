"""Generate clothed, rigged CC0-based humans and original baked animation.
Uses downloaded official MakeHuman MPFB source/assets; no account services.
Run in Blender 4.5 LTS. Offline previews are explicitly labelled.
"""
import bpy, sys, os, math, pathlib, shutil, json
from mathutils import Vector, Matrix, Quaternion, Euler
ROOT=pathlib.Path(__file__).resolve().parents[2]
WORK=ROOT.parent
ART=ROOT/'Assets/SecondPerson/Art'
for d in ['Models','Source','Textures','Previews','Licenses']:(ART/d).mkdir(parents=True,exist_ok=True)
sys.path.insert(0,str(WORK/'Tools/mpfb2-master/src'))
sys.path.insert(0,str(pathlib.Path(__file__).parent))
bpy.utils.extension_path_user=lambda *a,**k:str(WORK/'Tools/mpfb-user')
import mpfb
from mpfb._preferences import MpfbPreferences
bpy.utils.register_class(MpfbPreferences)
addon=bpy.context.preferences.addons.new();addon.module='mpfb';addon.preferences.mpfb_user_data=str(WORK/'Tools/mpfb-user')
mpfb.register()
from mpfb.services.locationservice import LocationService
LocationService._user_data=str(WORK/'Tools/makehuman-assets')
from mpfb.services.humanservice import HumanService
from mpfb.services.targetservice import TargetService
from mpfb.services.exportservice import ExportService
from mpfb.services.objectservice import ObjectService
import build_lab_assets as lab
ASSETS=WORK/'Tools/makehuman-assets'
def find(sub,name):
    x=list((ASSETS/sub).rglob(name))
    if not x:raise FileNotFoundError((sub,name))
    return str(x[0])
def bone(rig,n):return rig.pose.bones['mixamorig:'+n]
def placebone(pb,start,end):
    rest=pb.bone.matrix_local
    direc=Vector(end)-Vector(start)
    q=(rest.to_3x3()@Vector((0,1,0))).rotation_difference(direc)
    pb.matrix=Matrix.Translation(start)@q.to_matrix().to_4x4()@rest.to_3x3().to_4x4()
    bpy.context.view_layer.update()
def limb(rig,upper,lower,target,pole):
    u,l=bone(rig,upper),bone(rig,lower);start=u.head.copy();target=Vector(target);v=target-start;dist=v.length
    L1,L2=u.bone.length,l.bone.length;dist=min(max(dist,.02),L1+L2-.002);d=v.normalized()
    a=(L1*L1-L2*L2+dist*dist)/(2*dist);h=math.sqrt(max(.000001,L1*L1-a*a));p=Vector(pole)-start;p=(p-d*p.dot(d)).normalized()
    mid=start+d*a+p*h;end=start+d*dist
    placebone(u,start,mid);placebone(l,mid,end)
def rest_reset(rig):
    for b in rig.pose.bones:b.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()
def put_pose(rig,height,phase=0,kind='Idle'):
    rest_reset(rig);ratio=height/1.75
    h=bone(rig,'Hips');h.location.z=.006*math.sin(phase*2*math.pi) if kind=='Idle' else 0
    bpy.context.view_layer.update()
    if kind=='Walk':
        pelvis=h.matrix.copy();pelvis.translation.z-=.075-.008*math.sin(phase*4*math.pi)
        h.matrix=pelvis;bpy.context.view_layer.update()
    if kind=='Turn':
        pelvis=h.matrix.copy()
        pelvis.translation.x-=.018*math.sin(phase*2*math.pi)
        pelvis.translation.z-=.018*math.sin(phase*math.pi)**2
        h.matrix=pelvis;bpy.context.view_layer.update()
    if kind=='Reach' and rig.name=='LinZhiyuan':
        # A real 15-degree spine bend; hips and planted feet stay unchanged.
        bend=min(1,phase/.30,(1-phase)/.20);bend=max(0,bend);bend=bend*bend*(3-2*bend)
        for name,degrees in [('Spine',7),('Spine1',5),('Spine2',3)]:
            torso=bone(rig,name);torso.rotation_mode='XYZ';torso.rotation_euler.x=math.radians(degrees)*bend
            bpy.context.view_layer.update()
    for side,sgn in [('Left',1),('Right',-1)]:
        hand=Vector((sgn*.245,-.055,.78))*ratio
        if kind=='Walk':hand=Vector((sgn*.255,-.07+sgn*.13*math.sin(2*math.pi*phase),.80))*ratio
        if kind in ['Reach','Terminal','Inspect','Gesture']:
            # Ease to a short held contact and return, ensuring neutral recovery.
            e=min(1,phase/.30,(1-phase)/.20);e=max(0,e);e=e*e*(3-2*e)
            if kind=='Inspect':dest=Vector((sgn*.14,-.30,1.12))*ratio
            elif kind=='Terminal':dest=Vector((sgn*.20,-.50,1.05+(.012*math.sin(phase*38) if side=='Right' else 0)))*ratio
            elif kind=='Gesture':dest=Vector((sgn*.30,-.36,1.20))*ratio if side=='Right' else hand
            else:dest=Vector((sgn*.26,-.53,1.08))*ratio if side=='Right' else hand
            hand=hand.lerp(dest,e)
            bone(rig,'Head').rotation_mode='XYZ';bone(rig,'Head').rotation_euler.x=.12*e if kind!='Gesture' else .035*math.sin(phase*9)*e
        if kind=='Turn':hand.y+=.035*math.sin(phase*math.pi)*sgn
        limb(rig,side+'Arm',side+'ForeArm',hand,(sgn*.4,.13,.95))
        # Natural slight curl, no clenched fists.
        for finger in ['Index','Middle','Ring','Pinky']:
            for joint in [1,2,3]:
                b=bone(rig,side+'Hand'+finger+str(joint));b.rotation_mode='XYZ';b.rotation_euler.x=.10 if joint==1 else .14
        f=bone(rig,side+'Foot');ankle=f.bone.head_local.copy()
        if kind=='Walk':
            p=(phase+(0 if side=='Left' else .5))%1
            # 0.933s cycle; 0.653m stance travel -> 1.4m/s contact velocity.
            stride=.3267
            if p<.5:y=-stride+4*stride*p;lift=0
            else:q=(p-.5)*2;y=stride-2*stride*(q*q*(3-2*q));lift=.10*math.sin(math.pi*q)
            ankle.y+=y;ankle.z+=lift+(.014 if height>1.7 else .008)
        if kind=='Turn':
            # Alternating small steps; world heading is controlled by PlayerMotor.
            step=(phase-(.08 if side=='Left' else .54))/.36
            if 0<step<1:
                lift=math.sin(math.pi*step)
                ankle.z+=.045*lift;ankle.y-=.035*lift;ankle.x+=sgn*.020*lift
        limb(rig,side+'UpLeg',side+'Leg',ankle,(sgn*.15,-1,.55))
        # Keep feet level against the floor. The leg IK supplies the ankle position.
        mat=f.bone.matrix_local.copy();mat.translation=bone(rig,side+'Leg').tail.copy();f.matrix=mat
        bpy.context.view_layer.update()
    if kind=='Turn':
        bone(rig,'Spine2').rotation_mode='XYZ';bone(rig,'Spine2').rotation_euler.y=.045*math.sin(phase*2*math.pi)
def make_actions(rig,height,only=None):
    durations={'Idle':90,'Walk':28,'Inspect':66,'Reach':48,'Terminal':72,'Turn':36,'Gesture':60}
    rig.animation_data_create()
    for name,frames in durations.items():
        if only and name not in only:continue
        a=bpy.data.actions.new(name);a.use_fake_user=True;rig.animation_data.action=a
        for f in range(1,frames+2):
            phase=(f-1)/frames;put_pose(rig,height,phase,name)
            for b in rig.pose.bones:
                b.rotation_mode='QUATERNION'
                b.keyframe_insert(data_path='location',frame=f);b.keyframe_insert(data_path='rotation_quaternion',frame=f);b.keyframe_insert(data_path='scale',frame=f)
        print('ACTION_READY',name,frames/30,flush=True)
    rig.animation_data.action=bpy.data.actions.get('Idle');bpy.context.scene.frame_set(1)
def material_export(name):
    manifest=[]
    for m in bpy.data.materials:
        if not m.use_nodes:continue
        bs=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
        if not bs:continue
        entry={'name':m.name,'baseColor':list(bs.inputs['Base Color'].default_value),'metallic':bs.inputs['Metallic'].default_value,'roughness':bs.inputs['Roughness'].default_value,'textures':{}}
        for imnode in [n for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image]:
            im=imnode.image;src=pathlib.Path(bpy.path.abspath(im.filepath));dest=ART/'Textures'/src.name
            if src.exists() and src.resolve()!=dest.resolve():shutil.copy2(src,dest)
            im.filepath=str(dest)
            kinds=[l.to_socket.name for l in imnode.outputs['Color'].links]
            entry['textures'][','.join(kinds) or imnode.name]=dest.name
            if imnode.outputs['Alpha'].links:entry['alphaClip']=True
        manifest.append(entry)
    (ART/'Source'/(name+'_Materials.json')).write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf8')
def original_identity(rig,name,height):
    lab.materials();s=height/1.75
    # ID badge and clip are real meshes, skinned rigidly to the chest.
    objects=[]
    objects.append(lab.box('IdentityBadge',(s*-.105,-s*.19,height*.75),(.053,.006,.074),'SP_Paper',.004))
    objects.append(lab.box('BadgeStripe',(s*-.105,-s*.194,height*.765),(.043,.001,.008),'SP_Powdercoat',.001))
    objects.append(lab.text('BadgeName','LIN' if name=='LinZhiyuan' else 'CHEN',(s*-.127,-s*.195,height*.746),.009))
    objects.append(lab.box('BadgeClip',(s*-.105,-s*.185,height*.775),(.014,.012,.017),'SP_Aluminium',.002))
    for o in objects:
        if o.type=='FONT':bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.convert(target='MESH');o.select_set(False)
        if o.type=='MESH':
            vg=o.vertex_groups.new(name='mixamorig:Spine2');vg.add(list(range(len(o.data.vertices))),1,'REPLACE');mod=o.modifiers.new('Identity follows jacket','ARMATURE');mod.object=rig;o.parent=rig
    if name=='LinZhiyuan':
        # Fit the rigid ID group to this jacket's chest plane (metres).
        bpy.context.view_layer.update()
        badge=objects[0]
        center=sum((badge.matrix_world@v.co for v in badge.data.vertices),Vector())/len(badge.data.vertices)
        rotation=Euler((math.radians(-9),0,math.radians(-21)),'XYZ').to_matrix().to_4x4()
        fit=Matrix.Translation(center+Vector((0,.040*s,0)))@rotation@Matrix.Translation(-center)
        for o in objects:o.matrix_world=fit@o.matrix_world
        objs=[]
        le=bone(rig,'LeftEye').head.copy();re=bone(rig,'RightEye').head.copy()
        y=min(le.y,re.y)-.038;z=(le.z+re.z)/2
        for eye in [le,re]:
            o=lab.tor('GlassesFrame',(eye.x,y,z),.025,.0015,'SP_BrushedSteel');o.scale.z=.72;objs.append(o)
        objs.append(lab.tube('GlassesBridge',[(re.x+.023,y,z+.003),(0,y-.004,z+.008),(le.x-.023,y,z+.003)],.0015,'SP_BrushedSteel'))
        for eye,sgn in [(le,1),(re,-1)]:objs.append(lab.tube('GlassesTemple',[(eye.x+sgn*.024,y,z),(eye.x+sgn*.043,y+.04,z),(eye.x+sgn*.043,y+.10,z-.005)],.0015,'SP_BrushedSteel'))
        for o in objs:
            if o.type=='CURVE':bpy.ops.object.select_all(action='DESELECT');bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.convert(target='MESH');o=bpy.context.object;o.select_set(False)
            vg=o.vertex_groups.new(name='mixamorig:Head');vg.add(list(range(len(o.data.vertices))),1,'REPLACE');mod=o.modifiers.new('Glasses follow head','ARMATURE');mod.object=rig;o.parent=rig
def render_preview(name,rig,close=False,side=0):
    # Preview camera and lights are excluded from the FBX; asset is same exported mesh.
    sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=40
    sc.render.resolution_x=1200;sc.render.resolution_y=1400;sc.render.resolution_percentage=100;sc.world.color=(.17,.17,.17)
    sc.view_settings.view_transform='AgX'
    target=bone(rig,'Head').head.copy()+Vector((0,0,.06)) if close else Vector((0,0,.9))
    dist=1.1 if close else 3.5
    bpy.ops.object.camera_add(location=target+Vector((side if side else dist*.22,-dist,dist*.035)));cam=bpy.context.object;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=.48 if close else 2.05;sc.camera=cam
    lights=[]
    for loc,power,size in [((2,-3,4),600,3),((-3,-1,2),250,3),((0,3,3),800,2)]:
        bpy.ops.object.light_add(type='AREA',location=loc);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=size;l.rotation_euler=(target-l.location).to_track_quat('-Z','Y').to_euler();lights.append(l)
    floor=lab.box('PreviewFloor',(0,0,-.03),(200,200,.05),'SP_Powdercoat',0)
    sc.render.use_stamp=True;sc.render.use_stamp_note=True;sc.render.stamp_note_text='BLENDER ASSET PREVIEW - NOT UNITY GAMEPLAY';sc.render.stamp_font_size=16
    for p in ['date','time','frame','render_time','filename','camera','scene']:setattr(sc.render,'use_stamp_'+p,False)
    sc.render.filepath=str(ART/'Previews'/('Offline_'+name+('_Face' if close else '_Full')+('.png' if not side else '_Side.png')));bpy.ops.render.render(write_still=True)
    for o in [cam,*lights,floor]:bpy.data.objects.remove(o,do_unlink=True)
def make_character(name,male,age,clothes,hair,skin):
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    for old_material in list(bpy.data.materials):
        if old_material.users==0:bpy.data.materials.remove(old_material)
    for a in list(bpy.data.actions):bpy.data.actions.remove(a)
    macros=TargetService.get_default_macro_info_dict();macros.update(gender=male,age=age,weight=.47,muscle=.44,height=.56 if male else .48,proportions=.5);macros['race']={'asian':.88,'caucasian':.12,'african':0}
    human=HumanService.create_human(macro_detail_dict=macros);human.name=name+'_Body'
    bpy.context.view_layer.update()
    evaluated=human.evaluated_get(bpy.context.evaluated_depsgraph_get())
    true_height=max((evaluated.matrix_world@v.co).z for v in evaluated.data.vertices)-min((evaluated.matrix_world@v.co).z for v in evaluated.data.vertices)
    wanted_height=1.75 if male else 1.66
    factor=wanted_height/true_height
    human.scale=(factor,factor,factor)
    bpy.context.view_layer.objects.active=human;human.select_set(True)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    HumanService.set_character_skin(find('skins',skin+'.mhmat'),human,skin_type='GAMEENGINE')
    rig=HumanService.add_builtin_rig(human,'mixamo_unity');rig.name=name
    items=[('eyes','high-poly','Eyes'),('eyebrows','eyebrow001','Eyebrows'),('eyelashes','eyelashes01','Eyelashes'),('teeth','teeth_base','Teeth'),('tongue','tongue01','Tongue'),('hair',hair,'Hair'),('clothes',clothes,'Clothes'),('clothes','shoes04','Clothes')]
    for sub,n,t in items:
        o=HumanService.add_mhclo_asset(find(sub,n+'.mhclo'),human,asset_type=t,material_type='GAMEENGINE',subdiv_levels=0)
        o.name=name+'_'+n
    # Bake masks to remove all hidden body parts, helper cages and shape key machinery.
    ExportService.bake_modifiers_remove_helpers(human,bake_masks=True,bake_subdiv=True,remove_helpers=True,also_proxy=True)
    height=wanted_height
    for m in bpy.data.materials:
        if m.use_nodes:
            bs=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
            if bs and any(k in m.name for k in ['short01','ponytail01']):
                bs.inputs['Roughness'].default_value=.72;bs.inputs['Specular IOR Level'].default_value=.2
            if bs and m.name.endswith('.body'):bs.inputs['Roughness'].default_value=.62
    original_identity(rig,name,height)
    for o in bpy.context.scene.objects:
        if o.type=='MESH':
            for p in o.data.polygons:p.use_smooth=True
    material_export(name)
    make_actions(rig,height)
    bpy.context.scene.render.fps=30;bpy.context.scene.unit_settings.system='METRIC';bpy.context.scene.frame_start=1;bpy.context.scene.frame_end=91
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=str(ART/'Models'/(name+'.fbx')),use_selection=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_step=1,bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y',path_mode='RELATIVE',use_mesh_modifiers=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Tools/Art/BlenderSource'/(name+'.blend')))
    stats={'name':name,'height_m':height,'rig':'MakeHuman mixamo_unity','right_hand_bone':'mixamorig:RightHand','clips':['Idle','Walk','Inspect','Reach','Terminal','Turn','Gesture'],'walk_nominal_speed_mps':1.4,'walk_cycle_seconds':28/30,'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in bpy.context.scene.objects if o.type=='MESH'),'license':'CC0 base mesh, garments, hair, skin, eyes. Original identity accessories and animations generated for project.','animation_quality':'Procedurally authored two-bone IK clips. Unity contact/retargeting and real locomotion still need verification.'}
    (ART/'Source'/(name+'.json')).write_text(json.dumps(stats,ensure_ascii=False,indent=2),encoding='utf8');print('CHARACTER_READY',stats,flush=True)
    render_preview(name,rig);render_preview(name,rig,True)
if __name__=='__main__':
    entries=[('LinZhiyuan',1,.61,'male_casualsuit05','short01','middleage_asian_male'),('Assistant',0,.45,'male_casualsuit01','ponytail01','young_asian_female')]
    only=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    for args in entries:
        if not only or args[0] in only:make_character(*args)

