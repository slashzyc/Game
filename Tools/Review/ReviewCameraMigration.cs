using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using SecondPerson.UnityRuntime;
public static class ReviewCameraMigration {
 static void Apply(GameObject root){foreach(var c in root.GetComponentsInChildren<OrbitCamera>(true)){c.pitch=c.defaultPitch=20;c.distance=3.05f;c.pivotHeight=1.42f;c.shoulderOffset=1.0f;EditorUtility.SetDirty(c);PrefabUtility.RecordPrefabInstancePropertyModifications(c);}}
 public static object Run(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit mode required");
  const string prefabPath="Assets/SecondPerson/Prefabs/ChapterOne.prefab";
  var p=PrefabUtility.LoadPrefabContents(prefabPath);try{Apply(p);PrefabUtility.SaveAsPrefabAsset(p,prefabPath);}finally{PrefabUtility.UnloadPrefabContents(p);}
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!="Assets/SecondPerson/Scenes/ChapterOne.unity")throw new Exception("Expected ChapterOne");
  foreach(var root in scene.GetRootGameObjects())if(root.GetComponent<LabSession>())Apply(root);
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  return new{pitch=20,distance=3.05f,pivotHeight=1.42f,shoulderOffset=1.0f};
 }
}