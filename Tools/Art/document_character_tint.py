from pathlib import Path
import shutil,json,time
R=Path(__file__).resolve().parents[2];A=R/'Assets/SecondPerson/Art';p=A/'README.md';B=R/'Tools/Art/SceneBackups'/time.strftime('%Y%m%d-%H%M%S');B.mkdir(parents=True,exist_ok=True);shutil.copy2(p,B/p.name)
s=p.read_text(encoding='utf8');old='本目录包含 8 件实验室道具、林致远和研究助手两个人物的实际 FBX 网格、外置贴图、材质映射与离线检查图。它们属于第一阶段资源交付；尚不能据此判定 Unity 实机、美术完成度、整章或 Windows 构建通过。';new='下列实验室接口表说明整章复用的 8 件实验室道具及林致远、陈岚两个基础人物。新增六区资产与沈衡、许遥见上方完整清单。实际Unity导入、玩法与Windows构建记录由工程Evidence目录分别提供。';s=s.replace(old,new);p.write_text(s,encoding='utf8')
materials=json.loads((A/'Source/UnityMaterials.json').read_text())['materials'];bodies=[d for d in materials if '.body' in d['name'] and d.get('baseColorTexture')];assert len(bodies)==4 and all(d['baseColor']==[1,1,1,1] for d in bodies)
(A/'Source/CharacterTextureTintAudit.json').write_text(json.dumps({'reason':'Blender image directly drives Base Color. The unused Principled default must not be multiplied into the Unity texture.','textured_bodies':[{'name':d['name'],'texture':d['baseColorTexture'],'unity_tint':d['baseColor']} for d in bodies]},ensure_ascii=False,indent=2),encoding='utf8')
print('Four textured bodies verified white tint; README updated.')
