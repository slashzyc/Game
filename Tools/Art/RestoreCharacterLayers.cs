using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using SecondPerson.UnityRuntime;
using Newtonsoft.Json;
public static class RestoreCharacterLayers {
 static List<string> Apply(GameObject root) {
  var changed=new List<string>();
  foreach(var animator in root.GetComponentsInChildren<Animator>(true)) {
   if(!animator.avatar||!animator.avatar.isHuman)continue;
   foreach(var t in animator.GetComponentsInChildren<Transform>(true)) {
    if(t.gameObject.layer==8)continue;
    changed.Add(animator.name+"/"+t.name+":"+t.gameObject.layer+"->8");
    t.gameObject.layer=8;
    if(PrefabUtility.IsPartOfPrefabInstance(t.gameObject)) PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
    EditorUtility.SetDirty(t.gameObject);
   }
  }
  return changed;
 }
 public static object Run() {
  if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(scene.path!="Assets/SecondPerson/Scenes/ChapterOne.unity")throw new InvalidOperationException("Wrong scene.");
  var sceneChanges=new List<string>();foreach(var r in scene.GetRootGameObjects())sceneChanges.AddRange(Apply(r));
  if(sceneChanges.Count>0){EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
  const string path="Assets/SecondPerson/Prefabs/ChapterOne.prefab";
  var contents=PrefabUtility.LoadPrefabContents(path);List<string> prefabChanges;
  try {prefabChanges=Apply(contents);if(prefabChanges.Count>0)PrefabUtility.SaveAsPrefabAsset(contents,path);}
  finally{PrefabUtility.UnloadPrefabContents(contents);}
  AssetDatabase.SaveAssets();
  var evidence=new{sceneChanges,prefabChanges,reason="Preserve existing actor layer after imported mesh identity changes; generated scene already uses recursive layer 8."};
  Directory.CreateDirectory("Evidence/CharacterFace");File.WriteAllText("Evidence/CharacterFace/character-layer-repair.json",JsonConvert.SerializeObject(evidence,Formatting.Indented));
  return evidence;
 }
}
