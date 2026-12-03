using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using SecondPerson.UnityRuntime;
namespace SecondPerson.EditorTools
{
    public static class LaboratoryUiRefresh
    {
        [MenuItem("第二人称/更新界面与仪表文字")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出运行模式。");
            const string path="Assets/SecondPerson/Prefabs/LaboratorySlice.prefab";
            var source=AssetDatabase.LoadAssetAtPath<Font>("Assets/SecondPerson/Common/Fonts/SecondPersonSansSC-Regular.ttf");
            if(!source) throw new InvalidOperationException("缺少中文字体。");
            UiAssetFactory.FontAsset(source); UiAssetFactory.Round(); UiAssetFactory.TitleGradient();
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var session=root.GetComponent<LabSession>();
                if(!session || !session.inspection) throw new InvalidOperationException("现有预制体绑定不完整。");
                foreach(var old in root.GetComponentsInChildren<ChapterView>(true)) UnityEngine.Object.DestroyImmediate(old.gameObject);
                foreach(var events in root.GetComponentsInChildren<EventSystem>(true)) UnityEngine.Object.DestroyImmediate(events.gameObject);
                var view=LaboratoryUI.Build(root.transform,source);
                session.view=view; session.inspection.image=view.inspectionImage;
                LaboratoryWorldUiPolish.Apply(root);
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var scene=EditorSceneManager.OpenScene(LaboratoryBuilder.ScenePath);
            var live=UnityEngine.Object.FindFirstObjectByType<LabSession>();
            if(!live || !live.view || !live.view.heading || !live.view.panelRect) throw new InvalidOperationException("场景没有继承新的界面绑定。");
            LaboratoryWorldUiPolish.Apply(live.gameObject);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Evidence/UI");
            File.WriteAllText("Evidence/UI/migration.txt",DateTime.UtcNow.ToString("O")+"\nReplaced Canvas and UI EventSystem in existing prefab; rebound session and inspection. Preserved gameplay hierarchy and checkpoint.\n");
            Debug.Log("界面预制体与场景已更新，等待实际运行验收。");
        }
    }
}
