from pathlib import Path
import shutil
R=Path(__file__).resolve().parents[2];B=R/'Tools/Art/BeforeChapterFinal'
p=R/'Tools/Art/build_lab_assets.py'
if not (B/p.name).exists():shutil.copy2(p,B/p.name)
s=p.read_text(encoding='utf-8-sig');old='    materials();fn()';new="""    materials();fn()
    if name in ['SampleCabinet','ReturnContainer']:
        x,y,h,r=(.49,.18,.04,.03) if name=='SampleCabinet' else (.145,.12,.015,.02)
        for i,(xx,yy) in enumerate([(-x,-y),(-x,y),(x,-y),(x,y)]):
            cyl('FloorSupport_'+str(i),(xx,yy,h/2),r,h,'SP_Rubber')"""
assert old in s;s=s.replace(old,new,1);p.write_text(s,encoding='utf8')
p=R/'Tools/Art/build_chapter_assets.py';shutil.copy2(p,B/p.name);s=p.read_text(encoding='utf-8-sig');old='    # Retain named screens, moving lid and semantic anchors.';new="""    if name in ['BookStack','ConferenceTable','UtilityCart','SampleTray']:
        bpy.context.view_layer.update()
        minz=min((o.matrix_world@Vector(v)).z for o in bpy.context.scene.objects if o.type=='MESH' for v in o.bound_box)
        for o in bpy.context.scene.objects:o.location.z-=minz
    # Retain named screens, moving lid and semantic anchors.""";assert old in s;s=s.replace(old,new,1);p.write_text(s,encoding='utf8')
