// Apply with unity command script execute --file Tools/Art/ApplyScifiArtPass.cs --method Run.
// The existing ChapterOne scene must be open in Edit mode. Scene/prefab files are backed up first.
using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SecondPerson.EditorTools;
using SecondPerson.UnityRuntime;

public static class ApplyScifiArtPass
{
    const string ScenePath = "Assets/SecondPerson/Scenes/ChapterOne.unity";
    const string PrefabPath = "Assets/SecondPerson/Prefabs/ChapterOne.prefab";
    public static object Ready() => new {
        methods = new[]{ "Run()", "Inspect()" },
        scope = "Six-zone facility dressing, explicit architectural material assignments, and ceiling-light colour only. No narrative, UI, camera, motor, checkpoint, collider or interaction-anchor changes."
    };

    public static object Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before applying the art pass.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!=ScenePath)throw new InvalidOperationException("Open existing ChapterOne first.");
        var root=scene.GetRootGameObjects().Single(r=>r.GetComponent<LabSession>());
        string project=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        if(!project.StartsWith("D:\\UNITY\\",StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("This migration is scoped to the requested D:/UNITY workspace.");
        string folder=Path.Combine(project,"Evidence","ScifiArt",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        BackupFile(project,folder,ScenePath);
        BackupFile(project,folder,ScenePath+".meta");
        BackupFile(project,folder,PrefabPath);
        BackupFile(project,folder,PrefabPath+".meta");
        // The font atlas is shared by all world labels, so back up their existing material assets too.
        string materialRoot=Path.Combine(project,"Assets","SecondPerson","Generated","Materials");
        if(Directory.Exists(materialRoot))
            foreach(string source in Directory.GetFiles(materialRoot,"*",SearchOption.AllDirectories))
                BackupFile(project,folder,source.Substring(project.Length+1));
        var before = Inspect();
        ChapterScifiArtPass.Report prefabReport;
        var prefab=PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            prefabReport=ChapterScifiArtPass.Apply(prefab);
            if(!PrefabUtility.SaveAsPrefabAsset(prefab,PrefabPath))throw new IOException("Could not save facility art in the chapter prefab.");
        }
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        // Saving prefab first propagates the owned decoration hierarchy; the scene pass reuses each named node.
        root=scene.GetRootGameObjects().Single(r=>r.GetComponent<LabSession>());
        var sceneReport=ChapterScifiArtPass.Apply(root);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save facility art in ChapterOne.");
        AssetDatabase.SaveAssets();
        var after=Inspect();
        var result=new {
            appliedUtc=DateTime.UtcNow.ToString("O"), scene=ScenePath, prefab=PrefabPath,
            backups=Path.Combine(folder,"Before"), prefabReport, sceneReport, before, after,
            preserved="Narrative objects, collision, interaction anchors, dynamic device lights, original paper, report projection, task costs and saves.",
            validation="Editor migration integrity checks only. Visual review in normal third-person and task first-person cameras and actual standalone frame times remain required."
        };
        string report=Path.Combine(folder,"scifi-art-migration.json");
        File.WriteAllText(report,JsonConvert.SerializeObject(result,Formatting.Indented));
        return new{report,result};
    }

    public static object Inspect()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var root=scene.GetRootGameObjects().Single(r=>r.GetComponent<LabSession>());
        var owned=root.transform.Find(ChapterScifiArtPass.OwnedRoot);
        return new {
            scene=scene.path,
            ownedObjects=owned?owned.GetComponentsInChildren<Transform>(true).Length:0,
            ownedRenderers=owned?owned.GetComponentsInChildren<Renderer>(true).Length:0,
            ownedColliders=owned?owned.GetComponentsInChildren<Collider>(true).Length:0,
            colliders=root.GetComponentsInChildren<Collider>(true).Length,
            interactables=root.GetComponentsInChildren<Interactable>(true).Length,
            repeatedOwnedSiblings=owned?owned.GetComponentsInChildren<Transform>(true).GroupBy(t=>(t.parent?t.parent.GetInstanceID():0)+"/"+t.name).Where(g=>g.Count()>1).Select(g=>g.Key).ToArray():new string[0],
            projection=root.GetComponentsInChildren<TextMesh>(true).Where(t=>t.name=="真实报告投影").Select(t=>new{t.text,t.fontSize,t.characterSize,position=t.transform.position.ToString("F4")}).ToArray()
        };
    }

    static void BackupFile(string project,string folder,string relative)
    {
        string source=Path.Combine(project,relative);
        if(!File.Exists(source))return;
        string target=Path.Combine(folder,"Before",relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target));File.Copy(source,target,true);
    }
}
