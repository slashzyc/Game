using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using SecondPerson.UnityRuntime;
public static class PolishSigningContact {
 static void Apply(GameObject root) {
  var s=root.GetComponentsInChildren<Interactable>(true).SingleOrDefault(i=>i.stableId=="signing_table"); if(!s)return;
  s.contactPoint.localPosition=new Vector3(.65f,.86f,.62f);
  s.contactPoint.localRotation=Quaternion.Euler(0,180,0);
  s.focus.position=s.contactPoint.position;
  foreach(var t in new[]{s.contactPoint,s.focus}){if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);EditorUtility.SetDirty(t);}
 }
 public static object Run() {
  if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!="Assets/SecondPerson/Scenes/ChapterOne.unity")throw new InvalidOperationException("Wrong scene.");
  foreach(var r in scene.GetRootGameObjects())Apply(r);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  const string path="Assets/SecondPerson/Prefabs/ChapterOne.prefab";var p=PrefabUtility.LoadPrefabContents(path);
  try{Apply(p);PrefabUtility.SaveAsPrefabAsset(p,path);}finally{PrefabUtility.UnloadPrefabContents(p);}
  AssetDatabase.SaveAssets();return new{targetWorld=new[]{6.52f,.86f,6.65f},forwardLean=25,scope="Wrist pose only for signing; torso leans into reachable paper with existing planted hips/feet."};
 }
}
