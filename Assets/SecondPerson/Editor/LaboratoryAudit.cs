using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SecondPerson.UnityRuntime;

namespace SecondPerson.EditorTools
{
    public static class LaboratoryAudit
    {
        [Serializable] sealed class AuditResult
        {
            public string scope = "Unity Editor serialized-scene audit, not Play Mode or route validation";
            public string timeUtc;
            public string editor;
            public int renderers;
            public int interactables;
            public int humanAvatars;
            public List<string> errors = new List<string>();
        }

        [MenuItem("第二人称/检查已保存场景绑定")]
        public static void Run()
        {
            if (!File.Exists(LaboratoryBuilder.ScenePath)) throw new InvalidOperationException("没有已经保存的实验室场景。");
            EditorSceneManager.OpenScene(LaboratoryBuilder.ScenePath);
            var result = new AuditResult { editor = Application.unityVersion, timeUtc = DateTime.UtcNow.ToString("O") };
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                result.renderers++;
                foreach (var material in renderer.sharedMaterials)
                    if (!material || !material.shader || material.shader.name == "Hidden/InternalErrorShader") result.errors.Add("Missing material: " + renderer.name);
            }
            foreach (var animator in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman) result.errors.Add("Humanoid invalid: " + animator.name);
                else result.humanAvatars++;
                if (!animator.runtimeAnimatorController) result.errors.Add("Animator controller missing: " + animator.name);
            }
            foreach (var item in UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                result.interactables++;
                if (string.IsNullOrEmpty(item.stableId) || !item.focus || !item.standPoint || !item.contactPoint) result.errors.Add("Interaction binding incomplete: " + item.name);
            }
            var session = UnityEngine.Object.FindFirstObjectByType<LabSession>();
            if (!session || !session.player || !session.view || !session.visuals || !session.input || !session.inspection || !session.outputCamera) result.errors.Add("Session references incomplete");
            if (result.humanAvatars != 2) result.errors.Add("Representative scene requires two valid human avatars");
            Directory.CreateDirectory("Evidence");
            File.WriteAllText("Evidence/editor-binding-audit.json", JsonUtility.ToJson(result,true));
            if (result.errors.Count > 0) throw new InvalidOperationException(string.Join("\n",result.errors));
            Debug.Log("序列化绑定检查通过。这不是 Game View、接触动画或路线实机测试。");
        }
    }
}
