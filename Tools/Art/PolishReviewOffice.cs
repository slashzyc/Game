// Run against the existing ChapterOne scene. No scene rebuild or story-state mutation.
using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SecondPerson.EditorTools;
using SecondPerson.UnityRuntime;

public static class PolishReviewOffice
{
    const string ScenePath="Assets/SecondPerson/Scenes/ChapterOne.unity";
    const string PrefabPath="Assets/SecondPerson/Prefabs/ChapterOne.prefab";
    public static object Ready()=>new { methods=new[]{"Run(\"OfficeOnly\")","Run(\"AllRooms\")","Inspect()"}, changes="Scene/prefab world signs, materials and authored light settings. AllRooms also enables subtle SSAO on the existing renderer. Camera, story, interaction anchors, player controls and checkpoints remain owned by their existing systems." };
    public static object Run(string mode="OfficeOnly")
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before visual migration.");
        bool allRooms=mode=="AllRooms";
        if(!allRooms&&mode!="OfficeOnly")throw new ArgumentException("Use OfficeOnly or AllRooms.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!=ScenePath)throw new InvalidOperationException("Open existing ChapterOne before migration.");
        var roots=scene.GetRootGameObjects().Where(r=>r.GetComponent<LabSession>()).ToArray();
        if(roots.Length!=1)throw new InvalidOperationException("Expected one ChapterOne session root.");
        string project=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        string folder=Path.Combine(project,"Evidence","ReviewVisual",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+mode);
        Directory.CreateDirectory(folder);
        string[] backups={ScenePath,PrefabPath,"Assets/SecondPerson/Generated/LaboratoryRenderer.asset","Assets/SecondPerson/Generated/LaboratoryVolume.asset"};
        foreach(string relative in backups)
        {
            string source=Path.Combine(project,relative);
            if(File.Exists(source)){string target=Path.Combine(folder,"Before",relative);Directory.CreateDirectory(Path.GetDirectoryName(target));File.Copy(source,target,true);}
        }
        string reviewMaterials=Path.Combine(project,"Assets/SecondPerson/Generated/Materials/Review");
        if(Directory.Exists(reviewMaterials))foreach(string source in Directory.GetFiles(reviewMaterials))
        {
            string target=Path.Combine(folder,"Before","ReviewMaterials",Path.GetFileName(source));Directory.CreateDirectory(Path.GetDirectoryName(target));File.Copy(source,target,true);
        }
        ChapterReviewVisualPolish.Report prefabReport;
        var prefab=PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            prefabReport=ChapterReviewVisualPolish.Apply(prefab,allRooms,false);
            if(!PrefabUtility.SaveAsPrefabAsset(prefab,PrefabPath))throw new IOException("Visual polish prefab save failed.");
        }
        finally {PrefabUtility.UnloadPrefabContents(prefab);}
        // Saving first lets new prefab paper cards/fill lights propagate before applying scene overrides.
        roots=scene.GetRootGameObjects().Where(r=>r.GetComponent<LabSession>()).ToArray();
        if(roots.Length!=1)throw new InvalidOperationException("Scene root changed during prefab save.");
        var sceneReport=ChapterReviewVisualPolish.Apply(roots[0],allRooms,true);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Visual polish scene save failed.");
        AssetDatabase.SaveAssets();
        var result=new {mode,prefab=prefabReport,scene=sceneReport,backups=folder,
            constraints="No story or save changes. Full manuscript inspection and the state-aware seven-line projection are preserved. OfficeOnly does not change global ambient/renderer settings. Shared importer textures remain unchanged.",
            validation="Implementation only; normal-view screenshots, 720p/1080p and low/native readability, actual frame times and runtime shadow inspection still required."};
        string evidence=Path.Combine(folder,"visual-migration.json");
        File.WriteAllText(evidence,JsonConvert.SerializeObject(result,Formatting.Indented));
        return new {result,evidence};
    }
    public static object Inspect()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var root=scene.GetRootGameObjects().Single(r=>r.GetComponent<LabSession>());
        var nodes=root.GetComponentsInChildren<Transform>(true);
        return new {scene=scene.path,
            cards=nodes.Where(t=>t.name.StartsWith("审查·")).Select(t=>new{name=t.name,position=t.position.ToString("F4"),scale=t.localScale.ToString("F4")}).ToArray(),
            repeatedNames=nodes.Where(t=>t.name.StartsWith("审查·")||t.name.EndsWith("回光")).GroupBy(t=>t.name).Where(g=>g.Count()!=1).Select(g=>new{name=g.Key,count=g.Count()}).ToArray(),
            texts=root.GetComponentsInChildren<TextMesh>(true).Where(t=>t.name=="导引文字"||t.name=="个人问题索引"||t.name=="维护简报"||t.name=="边界图注"||t.name=="真实报告投影").Select(t=>new{name=t.name,t.text,t.characterSize,t.fontSize,position=t.transform.position.ToString("F4"),bounds=t.GetComponent<Renderer>().bounds.size.ToString("F4")}).ToArray(),
            lights=root.GetComponentsInChildren<Light>(true).Select(l=>new{name=l.name,type=l.type.ToString(),l.intensity,shadows=l.shadows.ToString(),l.shadowBias,l.shadowNormalBias}).ToArray()};
    }
}