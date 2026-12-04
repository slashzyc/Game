#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SecondPerson.EditorTools
{
    // Invoke only after the new LinZhiyuan FBX has been imported. No scene rebuild.
    public static class LocomotionPolish
    {
        const string ModelPath="Assets/SecondPerson/Art/Models/LinZhiyuan.fbx";
        const string ControllerPath="Assets/SecondPerson/Generated/Animation/LinZhiyuan.controller";
        static AnimationClip Clip(AnimationClip[] clips,string name)
        {
            return clips.Single(c=>!c.name.StartsWith("__")&&(c.name==name||c.name.EndsWith("|"+name)||c.name.EndsWith("/"+name)));
        }
        static string MotionId(Motion motion)
        {
            if(!motion)return "null";
            string guid;long id;AssetDatabase.TryGetGUIDAndLocalFileIdentifier(motion,out guid,out id);
            return guid+":"+id;
        }
        static Dictionary<string,string> ProtectedStates(AnimatorController controller)
        {
            return controller.layers[0].stateMachine.states.Where(s=>s.state.name!="Locomotion"&&s.state.name!="Turn")
                .ToDictionary(s=>s.state.name,s=>MotionId(s.state.motion)+"/"+s.state.speed+"/"+s.state.mirror+"/"+s.state.iKOnFeet);
        }
        [MenuItem("第二人称/第一章/应用转身与步态衔接修订")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before applying locomotion assets.");
            var importer=AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if(!importer||!controller||controller.layers.Length==0)throw new InvalidOperationException("Existing protagonist model/controller required.");
            var take=importer.defaultClipAnimations.Single(c=>c.name.EndsWith("|Turn")||c.name=="Turn");
            if(Mathf.Abs((take.lastFrame-take.firstFrame)-18)>1)throw new InvalidOperationException("Import the revised 18-frame Turn take first. Existing animation ranges have not been changed.");
            var before=ProtectedStates(controller);bool ikBefore=controller.layers[0].iKPass;
            string backup=Path.Combine(@"D:\UNITY\Backups","locomotion-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(backup);
            File.Copy(ControllerPath,Path.Combine(backup,"LinZhiyuan.controller"));
            File.Copy(ModelPath+".meta",Path.Combine(backup,"LinZhiyuan.fbx.meta"));
            var settings=importer.clipAnimations;
            if(settings.Length==0)throw new InvalidOperationException("Explicit protected clip ranges expected.");
            var turnSettings=settings.Single(c=>c.name.EndsWith("|Turn")||c.name=="Turn");
            turnSettings.firstFrame=take.firstFrame;turnSettings.lastFrame=take.lastFrame;turnSettings.loopTime=true;turnSettings.loopPose=false;
            importer.clipAnimations=settings;importer.SaveAndReimport();
            var clips=AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().ToArray();
            var walk=Clip(clips,"Walk");var idle=Clip(clips,"Idle");var turn=Clip(clips,"Turn");
            if(Mathf.Abs(turn.length-.6f)>.04f)throw new InvalidOperationException("Reimported Turn is not the expected .6 s clip; see backup before proceeding.");
            if(Mathf.Abs(walk.length-28f/30f)>.04f)throw new InvalidOperationException("Walk calibration changed unexpectedly.");
            Configure(controller,idle,walk,turn);
            var after=ProtectedStates(controller);
            if(before.Count!=after.Count||before.Any(p=>!after.ContainsKey(p.Key)||after[p.Key]!=p.Value)||ikBefore!=controller.layers[0].iKPass)
                throw new InvalidOperationException("Protected contact/gesture states changed unexpectedly. Restore backup: "+backup);
            EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Evidence/AnimationRevision");
            File.WriteAllText("Evidence/AnimationRevision/controller-migration.json",JsonUtility.ToJson(new Audit{
                utc=DateTime.UtcNow.ToString("O"),backup=backup,controller=ControllerPath,walkSeconds=walk.length,turnSeconds=turn.length,
                protectedStates=before.Keys.OrderBy(s=>s).ToArray(),ikPassPreserved=true,turnLoops=true,
                note="Only Lin Turn import range/loop and Locomotion/Turn controller motions changed. Scene and contact gameplay untouched. Play visual comparison remains required."
            },true));
            Debug.Log("Protagonist locomotion migration complete; compare actual Play Mode before accepting visual quality.");
        }
        // Also callable by a future Builder recipe after creating its controller.
        public static void Configure(AnimatorController controller,AnimationClip idle,AnimationClip walk,AnimationClip turn)
        {
            if(!controller.parameters.Any(p=>p.name=="Speed"&&p.type==AnimatorControllerParameterType.Float))throw new InvalidOperationException("Speed float parameter required.");
            if(!controller.parameters.Any(p=>p.name=="Turn"))controller.AddParameter("Turn",AnimatorControllerParameterType.Float);
            var states=controller.layers[0].stateMachine.states;
            var locomotion=states.Single(s=>s.state.name=="Locomotion").state;
            var tree=locomotion.motion as BlendTree;
            if(!tree)throw new InvalidOperationException("Existing Locomotion BlendTree required.");
            tree.blendType=BlendTreeType.Simple1D;tree.blendParameter="Speed";tree.useAutomaticThresholds=false;
            var run=AssetDatabase.LoadAllAssetsAtPath("Assets/SecondPerson/Art/Animations/Run/LinZhiyuan.fbx").OfType<AnimationClip>().FirstOrDefault(c=>c.name=="Run");
            tree.children=new[]{
                new ChildMotion{motion=idle,threshold=0,timeScale=1},
                new ChildMotion{motion=walk,threshold=1.4f,timeScale=1},
                new ChildMotion{motion=run?run:walk,threshold=run?3.2f:1.8f,timeScale=run?1:1.8f/1.4f}
            };
            var turnState=states.Single(s=>s.state.name=="Turn").state;
            var turnTree=turnState.motion as BlendTree;
            if(!turnTree)
            {
                turnTree=new BlendTree{name="Turn direction",hideFlags=HideFlags.HideInHierarchy};
                AssetDatabase.AddObjectToAsset(turnTree,controller);turnState.motion=turnTree;
            }
            turnTree.blendType=BlendTreeType.Simple1D;turnTree.blendParameter="Turn";turnTree.useAutomaticThresholds=false;
            turnTree.children=new[]{
                new ChildMotion{motion=turn,threshold=-1,timeScale=1,mirror=false},
                new ChildMotion{motion=turn,threshold=1,timeScale=1,mirror=true}
            };
            turnState.speed=1;turnState.speedParameterActive=false;turnState.mirror=false;turnState.mirrorParameterActive=false;
            EditorUtility.SetDirty(tree);EditorUtility.SetDirty(turnTree);EditorUtility.SetDirty(turnState);EditorUtility.SetDirty(controller);
        }
        [Serializable]sealed class Audit
        {
            public string utc,backup,controller,note;
            public float walkSeconds,turnSeconds;
            public string[] protectedStates;
            public bool ikPassPreserved,turnLoops;
        }
    }
}
#endif
