using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using SecondPerson.UnityRuntime;
namespace SecondPerson.EditorTools
{
    [InitializeOnLoad]
    public static class ModelVisibilityAudit
    {
        const string Flag = "Evidence/request-model-visibility-audit.flag";
        [Serializable] sealed class Item
        {
            public string name, source;
            public Vector3 sceneScale, sourceScale, worldSize, sourceSize, sourceEuler;
            public int renderers, enabled, active, shadowsOnly;
            public float firstAlpha;
            public string shader;
        }
        [Serializable] sealed class Report { public string timeUtc; public List<Item> items = new List<Item>(); public List<Item> importedAssets = new List<Item>(); }
        static ModelVisibilityAudit() { EditorApplication.delayCall += Requested; }
        static void Requested()
        {
            if (!File.Exists(Flag) || EditorApplication.isPlaying) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Requested; return; }
            Run(); File.Delete(Flag);
        }
        [MenuItem("第二人称/验证/导出模型可见性诊断")]
        public static void Run()
        {
            var report = new Report { timeUtc = DateTime.UtcNow.ToString("O") };
            foreach (var hotspot in UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(hotspot.gameObject);
                if (!source) continue;
                var entry = new Item { name = hotspot.stableId, source = AssetDatabase.GetAssetPath(source), sceneScale = hotspot.transform.localScale, sourceScale = source.transform.localScale };
                bool initialized = false; Bounds bounds = default(Bounds);
                foreach (var r in hotspot.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.GetComponent<TextMesh>()) continue;
                    entry.renderers++;
                    if (r.enabled) entry.enabled++;
                    if (r.gameObject.activeInHierarchy) entry.active++;
                    if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) entry.shadowsOnly++;
                    if (!initialized) { bounds = r.bounds; initialized = true; var m = r.sharedMaterial; entry.firstAlpha = m && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").a : -1; entry.shader = m && m.shader ? m.shader.name : "missing"; }
                    else bounds.Encapsulate(r.bounds);
                }
                entry.worldSize = bounds.size;
                var copy = UnityEngine.Object.Instantiate(source);
                copy.hideFlags = HideFlags.HideAndDontSave;
                initialized = false;
                foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
                {
                    if (!initialized) { bounds = r.bounds; initialized = true; } else bounds.Encapsulate(r.bounds);
                }
                entry.sourceSize = bounds.size;
                UnityEngine.Object.DestroyImmediate(copy);
                report.items.Add(entry);
            }
            foreach (string file in Directory.GetFiles("Assets/SecondPerson/Art/Models", "*.fbx"))
            {
                string assetPath = file.Replace('\\','/');
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (!model) continue;
                var copy = UnityEngine.Object.Instantiate(model);
                copy.hideFlags = HideFlags.HideAndDontSave;
                var entry = new Item { name = model.name, source = assetPath, sourceScale = model.transform.localScale, sourceEuler = model.transform.localEulerAngles };
                bool initialized = false; Bounds bounds = default(Bounds);
                foreach (var renderer in copy.GetComponentsInChildren<Renderer>(true))
                {
                    entry.renderers++; if (renderer.enabled) entry.enabled++;
                    if (!initialized) { bounds = renderer.bounds; initialized = true; } else bounds.Encapsulate(renderer.bounds);
                }
                entry.sourceSize = bounds.size;
                report.importedAssets.Add(entry);
                UnityEngine.Object.DestroyImmediate(copy);
            }
            Directory.CreateDirectory("Evidence");
            File.WriteAllText("Evidence/model-visibility-audit.json", JsonUtility.ToJson(report,true));
            Debug.Log("Saved model visibility and metric bounds audit.");
        }
    }
}