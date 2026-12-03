using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SecondPerson.UnityRuntime;

namespace SecondPerson.EditorTools
{
    // A narrow, repeatable repair of saved assets; never rebuilds the scene.
    public static class LaboratoryGeometryRepair
    {
        const string PrefabPath = LaboratoryBuilder.Base + "Prefabs/LaboratorySlice.prefab";

        [MenuItem("第二人称/修复现有实验室桌面与回收盒几何")]
        public static void Run()
        {
            if (!File.Exists(PrefabPath) || !File.Exists(LaboratoryBuilder.ScenePath))
                throw new InvalidOperationException("需要已有实验室 Prefab 和 Scene；修复入口不创建替代场景。");
            int prefabChanges;
            var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                prefabChanges = Apply(contents);
                if (Apply(contents) != 0) throw new InvalidOperationException("几何修复未满足幂等性。");
                if (prefabChanges > 0 && !PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath))
                    throw new IOException("实验室 Prefab 保存失败。");
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }

            var scene = EditorSceneManager.OpenScene(LaboratoryBuilder.ScenePath);
            GameObject sceneRoot = null;
            foreach (var candidate in scene.GetRootGameObjects())
                if (candidate.GetComponent<LabSession>())
                {
                    if (sceneRoot) throw new InvalidOperationException("场景中存在多个 LabSession 根对象。");
                    sceneRoot = candidate;
                }
            if (!sceneRoot) throw new InvalidOperationException("现有场景缺少 LabSession 根对象。");
            int sceneChanges = Apply(sceneRoot);
            if (Apply(sceneRoot) != 0) throw new InvalidOperationException("场景几何修复未满足幂等性。");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, LaboratoryBuilder.ScenePath)) throw new IOException("实验室 Scene 保存失败。");
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Evidence");
            File.WriteAllText("Evidence/geometry-repair.json", JsonUtility.ToJson(new RepairResult {
                timeUtc = DateTime.UtcNow.ToString("O"), prefabChanges = prefabChanges, sceneChanges = sceneChanges,
                idempotencePassed = true, scope = "Saved Prefab/Scene geometry only; not Play Mode acceptance"
            }, true));
            Debug.Log("已局部修复两张桌子的碰撞盒、写字桌纸张重叠和回收盒尺寸，保留现有场景其他内容。");
        }

        public static void RunAndAudit() { Run(); LaboratoryAudit.Run(); }

        static int Apply(GameObject root)
        {
            var rack = Find(root, "sensor_rack");
            var desk = Find(root, "handwritten_derivation");
            var recycle = Find(root, "recycling_bin");
            if (!recycle.focus || recycle.focus.parent != recycle.transform)
                throw new InvalidOperationException("回收盒 focus 层级与现有构建约定不一致。");
            int changes = Resize(rack, new Vector3(0, .40f, 0), new Vector3(1.8f, .80f, .78f));
            changes += Resize(desk, new Vector3(0, .40f, 0), new Vector3(1.8f, .80f, .78f));
            changes += HideBakedNotes(desk.transform);
            changes += Resize(recycle, new Vector3(0, .215f, 0), new Vector3(.4f, .43f, .34f));
            var focus = recycle.focus.localPosition;
            if (!Mathf.Approximately(focus.y, .33f))
            {
                focus.y = .33f; recycle.focus.localPosition = focus;
                Changed(recycle.focus); changes++;
            }
            return changes;
        }

        static Interactable Find(GameObject root, string stableId)
        {
            Interactable found = null;
            foreach (var item in root.GetComponentsInChildren<Interactable>(true))
                if (item.stableId == stableId)
                {
                    if (found) throw new InvalidOperationException("重复交互标识：" + stableId);
                    found = item;
                }
            if (!found) throw new InvalidOperationException("缺少指定交互对象：" + stableId);
            return found;
        }

        static int Resize(Interactable item, Vector3 center, Vector3 size)
        {
            var collider = item.GetComponent<BoxCollider>();
            if (!collider) throw new InvalidOperationException("指定对象缺少 BoxCollider：" + item.stableId);
            if (collider.center == center && collider.size == size) return 0;
            collider.center = center; collider.size = size; Changed(collider); return 1;
        }

        public static int HideBakedNotes(Transform desk)
        {
            int changes = 0;
            foreach (var child in desk.GetComponentsInChildren<Transform>(true))
                if ((child.name.StartsWith("Notes", StringComparison.Ordinal) || child.name == "HandwrittenEquation") && child.gameObject.activeSelf)
                {
                    child.gameObject.SetActive(false); Changed(child.gameObject); changes++;
                }
            return changes;
        }

        static void Changed(UnityEngine.Object target)
        {
            EditorUtility.SetDirty(target);
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        [Serializable] sealed class RepairResult
        {
            public string timeUtc;
            public int prefabChanges;
            public int sceneChanges;
            public bool idempotencePassed;
            public string scope;
        }
    }
}
