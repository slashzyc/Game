// External one-time projection migration. Run only after compiling revised ChapterFlow.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using SecondPerson.UnityRuntime;

public static class PolishProjectionText
{
    const string ScenePath = "Assets/SecondPerson/Scenes/ChapterOne.unity";
    const string PrefabPath = "Assets/SecondPerson/Prefabs/ChapterOne.prefab";
    public static object Ready() => new { scope = "Edit-mode projection TextMesh sizing only; saves existing ChapterOne scene and prefab. No scene rebuild." };
    static object Apply(TextMesh text)
    {
        if (!text || !text.font) throw new InvalidOperationException("Projection TextMesh/font missing.");
        var renderer = text.GetComponent<MeshRenderer>();
        if (!renderer) throw new InvalidOperationException("Projection renderer missing.");
        float previousCharacterSize = text.characterSize;
        string previousText = text.text;
        text.characterSize = .05f; text.fontStyle = FontStyle.Bold; text.lineSpacing = .75f;
        text.text = ChapterFlow.ProjectionFitSample;
        text.font.RequestCharactersInTexture(text.text, text.fontSize, FontStyle.Bold);
        Vector3 sampleBounds = renderer.localBounds.size;
        if (sampleBounds.x <= 0 || sampleBounds.y <= 0) throw new InvalidOperationException("Projection sample has no measurable glyph bounds.");
        float fit = Mathf.Min(2.56f / sampleBounds.x, 1.42f / sampleBounds.y);
        text.characterSize *= Mathf.Min(fit, 1);
        text.text = ChapterFlow.ProjectionPendingText;
        text.font.RequestCharactersInTexture(text.text, text.fontSize, FontStyle.Bold);
        if (renderer.sharedMaterial && renderer.sharedMaterial.shader && renderer.sharedMaterial.shader.name.Contains("WorldText"))
        { renderer.sharedMaterial.mainTexture = text.font.material.mainTexture; EditorUtility.SetDirty(renderer.sharedMaterial); }
        if (PrefabUtility.IsPartOfPrefabInstance(text)) PrefabUtility.RecordPrefabInstancePropertyModifications(text);
        EditorUtility.SetDirty(text);
        return new { name = text.name, previousCharacterSize, characterSize = text.characterSize, previousText, text = text.text,
            fitSample = ChapterFlow.ProjectionFitSample, sampleBounds = sampleBounds.ToString("F5"), fontSize = text.fontSize, fontStyle = text.fontStyle.ToString(), lineSpacing = text.lineSpacing,
            worldPosition = text.transform.position.ToString("F4"), localScale = text.transform.localScale.ToString("F4") };
    }
    public static object Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play before projection migration.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("Open the existing ChapterOne scene first.");
        var flows = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ChapterFlow>(true)).ToArray();
        if (flows.Length != 1 || !flows[0].projectionText) throw new InvalidOperationException("Expected exactly one scene projection.");
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string folder = Path.Combine(project, "Evidence", "ProjectionRevision", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(project, ScenePath), Path.Combine(folder, "ChapterOne.before.unity"));
        File.Copy(Path.Combine(project, PrefabPath), Path.Combine(folder, "ChapterOne.before.prefab"));
        var prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        object sceneResult, prefabResult;
        try
        {
            var pf = prefab.GetComponentsInChildren<ChapterFlow>(true);
            if (pf.Length != 1 || !pf[0].projectionText) throw new InvalidOperationException("Expected exactly one prefab projection.");
            prefabResult = Apply(pf[0].projectionText);
            sceneResult = Apply(flows[0].projectionText);
            if (!PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath)) throw new IOException("Projection prefab save failed.");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Projection scene save failed.");
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        AssetDatabase.SaveAssets();
        var result = new { scene = sceneResult, prefab = prefabResult, backups = folder,
            scope = "Only existing projection TextMesh text, characterSize, bold style and lineSpacing changed. Transform, font asset, signing, actors and report data preserved." };
        string evidence = Path.Combine(folder, "projection-migration.json");
        File.WriteAllText(evidence, JsonConvert.SerializeObject(result, Formatting.Indented));
        return new { result, evidence };
    }
}
