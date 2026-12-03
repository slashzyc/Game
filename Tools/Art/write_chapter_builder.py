from pathlib import Path
root=Path(__file__).resolve().parents[2]
s=(root/'Assets/SecondPerson/Editor/LaboratoryBuilder.cs').read_text(encoding='utf-8-sig')
helpers=s[s.index('        static InspectionViewer Inspection('):s.index('        [MenuItem("第二人称/构建 Windows 验证包")')]
helpers=helpers.replace('blend.AddChild(clips["Walk"], 2.1f)','blend.AddChild(clips["Walk"], 1.8f)').replace('children[2].timeScale = 1.5f','children[2].timeScale = 1.8f / 1.4f')
# Preserve the revised protagonist controller when rebuilding generated assets from source.
# Existing artist-edited controllers still use the existing validation/preservation branch.
original_default = '                machine.defaultState = state;'
revised_default = '''                if (source == "LinZhiyuan")
                {
                    if (Mathf.Abs(clips["Turn"].length - .6f) > .04f)
                        throw new InvalidOperationException("Import the revised .6 s protagonist Turn before generating its controller.");
                    LocomotionPolish.Configure(controller, clips["Idle"], clips["Walk"], clips["Turn"]);
                }
                if (source == "Assistant") AssistantLocomotionPolish.Configure(controller, clips["Idle"], clips["Walk"]);
                machine.defaultState = state;'''
if helpers.count(original_default) != 1:
 raise RuntimeError('SetupCharacter creation anchor changed; inspect the helper before generating.')
helpers=helpers.replace(original_default,revised_default)
body=(root/'Tools/Art/ChapterWorldBuilder.body.cs').read_text(encoding='utf-8-sig')
p=root/'Assets/SecondPerson/Editor/ChapterWorldBuilder.cs'
if p.exists():
 import shutil,time
 d=root/'Tools/Art/SceneBackups'/time.strftime('%Y%m%d-%H%M%S');d.mkdir(parents=True,exist_ok=True);shutil.copy2(p,d/p.name)
p.write_text(body+'\n'+helpers+'}\n}\n',encoding='utf8')
print('ChapterWorldBuilder prepared; Editor execution belongs to root.')
