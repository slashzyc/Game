from pathlib import Path
import shutil
R=Path(__file__).resolve().parents[2];p=R/'Tools/Art/build_characters.py';B=R/'Tools/Art/BeforeChapterFinal';B.mkdir(parents=True,exist_ok=True)
if not (B/p.name).exists():shutil.copy2(p,B/p.name)
s=p.read_text(encoding='utf-8-sig')
a="    for side,sgn in [('Left',1),('Right',-1)]:"
b="""    if kind=='Turn':
        pelvis=h.matrix.copy()
        pelvis.translation.x-=.018*math.sin(phase*2*math.pi)
        pelvis.translation.z-=.018*math.sin(phase*math.pi)**2
        h.matrix=pelvis;bpy.context.view_layer.update()
    for side,sgn in [('Left',1),('Right',-1)]:"""
assert a in s;s=s.replace(a,b,1)
a="        limb(rig,side+'UpLeg',side+'Leg',ankle,(sgn*.15,-1,.55))"
b="""        if kind=='Turn':
            # Alternating small steps; world heading is controlled by PlayerMotor.
            step=(phase-(.08 if side=='Left' else .54))/.36
            if 0<step<1:
                lift=math.sin(math.pi*step)
                ankle.z+=.045*lift;ankle.y-=.035*lift;ankle.x+=sgn*.020*lift
        limb(rig,side+'UpLeg',side+'Leg',ankle,(sgn*.15,-1,.55))"""
assert a in s;s=s.replace(a,b,1);p.write_text(s,encoding='utf8')
