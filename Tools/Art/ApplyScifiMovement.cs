using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using SecondPerson.UnityRuntime;
public static class ApplyScifiMovement {
 const string Model="Assets/SecondPerson/Art/Models/LinZhiyuan.fbx";
 const string RunModel="Assets/SecondPerson/Art/Animations/Run/LinZhiyuan.fbx";
 const string Controller="Assets/SecondPerson/Generated/Animation/LinZhiyuan.controller";
 const string Scene="Assets/SecondPerson/Scenes/ChapterOne.unity";
 const string Prefab="Assets/SecondPerson/Prefabs/ChapterOne.prefab";
 public static object Run(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first");
  AssetDatabase.ImportAsset(RunModel,ImportAssetOptions.ForceSynchronousImport);
  var importer=(ModelImporter)AssetImporter.GetAtPath(RunModel);
  var avatar=AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().First(a=>a.isHuman);
  importer.animationType=ModelImporterAnimationType.Human;importer.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;importer.sourceAvatar=avatar;
  importer.importAnimation=true;importer.animationCompression=ModelImporterAnimationCompression.Off;
  var takes=importer.clipAnimations.Length>0?importer.clipAnimations:importer.defaultClipAnimations; if(takes.Length!=1)throw new Exception("Expected one Run take");
  var take=takes[0];take.name="Run";take.loopTime=true;take.loopPose=false;
  take.lockRootRotation=true;take.lockRootHeightY=true;take.lockRootPositionXZ=true;take.keepOriginalOrientation=true;take.keepOriginalPositionXZ=true;take.keepOriginalPositionY=true;
  importer.clipAnimations=new[]{take};importer.SaveAndReimport();
  var clip=AssetDatabase.LoadAllAssetsAtPath(RunModel).OfType<AnimationClip>().Single(c=>c.name=="Run");
  if(Mathf.Abs(clip.length-.6f)>.04f)throw new Exception("Expected .6 second gait");
  var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
  var state=controller.layers[0].stateMachine.states.Single(s=>s.state.name=="Locomotion").state;
  var tree=(BlendTree)state.motion;var old=tree.children;
  tree.children=new[]{old[0],old[1],new ChildMotion{motion=clip,threshold=3.2f,timeScale=1}};
  EditorUtility.SetDirty(tree);EditorUtility.SetDirty(controller);
  var scene=EditorSceneManager.OpenScene(Scene,OpenSceneMode.Single);
  var motors=UnityEngine.Object.FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None);
  foreach(var motor in motors)Apply(motor);
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  var root=PrefabUtility.LoadPrefabContents(Prefab);
  try{foreach(var motor in root.GetComponentsInChildren<PlayerMotor>(true))Apply(motor);PrefabUtility.SaveAsPrefabAsset(root,Prefab);}
  finally{PrefabUtility.UnloadPrefabContents(root);}
  AssetDatabase.SaveAssets();
  return new{runClip=clip.name,seconds=clip.length,walkSpeed=1.4f,runSpeed=3.2f,sceneMotors=motors.Length,rootMotion=false};
 }
 static void Apply(PlayerMotor motor){motor.fastSpeed=3.2f;motor.runStepLength=.96f;motor.runAcceleration=4.8f;motor.runDeceleration=7.2f;EditorUtility.SetDirty(motor);}
}
