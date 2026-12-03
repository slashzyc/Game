from pathlib import Path
import shutil,time
R=Path(__file__).resolve().parents[2];p=R/'Tools/Art/build_chapter_characters.py';B=R/'Tools/Art/BeforeChapterFinal';B.mkdir(parents=True,exist_ok=True)
for q in [p,R/'Assets/SecondPerson/Art/Models/Reviewer.fbx',R/'Tools/Art/BlenderSource/Reviewer.blend']:
 if not (B/q.name).exists():shutil.copy2(q,B/q.name)
s=p.read_text(encoding='utf-8-sig').replace("'bob01'","'bob02'")
s=s.replace("    CURRENT=args[0];c.make_character(*args)","    only=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []\n    if only and args[0] not in only:continue\n    CURRENT=args[0];c.make_character(*args)")
needle="        if m.name.endswith('.body'):bs.inputs['Roughness'].default_value=.67"
replacement="""        if name=='Reviewer' and 'female_elegantsuit01' in m.name:
            tex=next((n for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image and any(l.to_socket.name=='Base Color' for l in n.outputs['Color'].links)),None)
            if tex:
                im=tex.image.copy();pixels=list(im.pixels[:])
                for i in range(0,len(pixels),4):
                    lum=.21*pixels[i]+.72*pixels[i+1]+.07*pixels[i+2]
                    pixels[i]=.14+.18*lum;pixels[i+1]=.09+.14*lum;pixels[i+2]=.07+.13*lum
                im.pixels[:]=pixels;im.filepath_raw=str(ART/'Textures'/'Reviewer_BrownFormal_BaseColor.png');im.file_format='PNG';im.save();tex.image=im
            bs.inputs['Roughness'].default_value=.79
        if m.name.endswith('.body'):bs.inputs['Roughness'].default_value=.67"""
assert needle in s;s=s.replace(needle,replacement);p.write_text(s,encoding='utf8')
# Independent material merge remains reusable after NPC changes.
old=(R/'Tools/Art/finalize_chapter_assets.py').read_text(encoding='utf-8-sig');start=old.index('records=json.loads')
(R/'Tools/Art/merge_chapter_materials.py').write_text("from pathlib import Path\nimport json,shutil\nR=Path(__file__).resolve().parents[2];A=R/'Assets/SecondPerson/Art'\n"+old[start:],encoding='utf8')
