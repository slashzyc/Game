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
 public static class AssistantLocomotionPolish
 {
  const string ModelPath="Assets/SecondPerson/Art/Models/Assistant.fbx";
  const string ControllerPath="Assets/SecondPerson/Generated/Animation/Assistant.controller";
  static bool Named(string name,string value)=>name==value||name.EndsWith("|"+value)||name.EndsWith("/"+value);
  static string MotionId(Motion motion) {
   if(!motion)return "null";string guid;long id;AssetDatabase.TryGetGUIDAndLocalFileIdentifier(motion,out guid,out id);return guid+":"+id;
  }
  static Dictionary<string,string> Protected(AnimatorController c)=>c.layers[0].stateMachine.states
   .Where(s=>s.state.name!="Locomotion").ToDictionary(s=>s.state.name,s=>MotionId(s.state.motion)+"/"+s.state.speed+"/"+s.state.mirror+"/"+s.state.iKOnFeet);
  public static void Run()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first.");
   var importer=AssetImporter.GetAtPath(ModelPath) as ModelImporter;
   var c=AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
   if(!importer||!c||c.layers.Length==0)throw new InvalidOperationException("Existing Assistant model and controller required.");
   var take=importer.defaultClipAnimations.Single(x=>Named(x.name,"Walk"));
   if(Mathf.Abs(take.lastFrame-take.firstFrame-36)>.1f)throw new InvalidOperationException("Import revised Assistant 36-frame Walk first.");
   var before=Protected(c);bool ikBefore=c.layers[0].iKPass;
   string backup=Path.Combine(@"D:\UNITY\Backups","assistant-gait-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
   Directory.CreateDirectory(backup);File.Copy(ControllerPath,Path.Combine(backup,"Assistant.controller"));File.Copy(ModelPath+".meta",Path.Combine(backup,"Assistant.fbx.meta"));
   var settings=importer.clipAnimations;if(settings.Length==0)throw new InvalidOperationException("Expected explicit protected clip ranges.");
   var walkSetting=settings.Single(x=>Named(x.name,"Walk"));
   walkSetting.firstFrame=take.firstFrame;walkSetting.lastFrame=take.lastFrame;walkSetting.loopTime=true;walkSetting.loopPose=false;
   importer.clipAnimations=settings;importer.SaveAndReimport();
   var clips=AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().Where(x=>!x.name.StartsWith("__")).ToArray();
   var idle=clips.Single(x=>Named(x.name,"Idle"));var walk=clips.Single(x=>Named(x.name,"Walk"));
   if(Mathf.Abs(walk.length-1.2f)>.02f)throw new InvalidOperationException("Assistant Walk is not 1.2s.");
   Configure(c,idle,walk);
   var after=Protected(c);
   if(before.Count!=after.Count||before.Any(p=>!after.ContainsKey(p.Key)||after[p.Key]!=p.Value)||ikBefore!=c.layers[0].iKPass)
    throw new InvalidOperationException("Protected states changed; restore backup "+backup);
   AssetDatabase.SaveAssets();Directory.CreateDirectory("Evidence/AnimationRevision");
   File.WriteAllText("Evidence/AnimationRevision/assistant-controller-migration.json",JsonUtility.ToJson(new Audit {
    utc=DateTime.UtcNow.ToString("O"),backup=backup,walkSeconds=walk.length,fullWalkSpeed=.85f,
    protectedStates=before.Keys.OrderBy(x=>x).ToArray(),note="Only Assistant Walk import range/loop and Locomotion blend changed. Actual patrol speed, collisions, interactions and other states unchanged. Real Game View validation remains required."
   },true));
  }
  public static void Configure(AnimatorController c,AnimationClip idle,AnimationClip walk)
  {
   if(Mathf.Abs(walk.length-1.2f)>.02f)throw new InvalidOperationException("Revised 1.2s Assistant Walk required.");
   var tree=c.layers[0].stateMachine.states.Single(x=>x.state.name=="Locomotion").state.motion as BlendTree;
   if(!tree)throw new InvalidOperationException("Existing Assistant Locomotion BlendTree required.");
   tree.blendType=BlendTreeType.Simple1D;tree.blendParameter="Speed";tree.useAutomaticThresholds=false;
   tree.children=new[]{new ChildMotion{motion=idle,threshold=0,timeScale=1},new ChildMotion{motion=walk,threshold=.85f,timeScale=1}};
   EditorUtility.SetDirty(tree);EditorUtility.SetDirty(c);
  }
  [Serializable]sealed class Audit {public string utc,backup,note;public float walkSeconds,fullWalkSpeed;public string[] protectedStates;}
 }
}
#endif