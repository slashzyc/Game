using System.IO;
using UnityEditor;
using UnityEngine;

namespace SecondPerson.EditorTools
{
    public static class RepairFirstImport
    {
        [MenuItem("第二人称/补全首次材质导入并创建场景")]
        public static void Run()
        {
            AssetDatabase.ImportAsset("Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader", ImportAssetOptions.ForceSynchronousImport);
            foreach (string path in Directory.GetFiles("Assets/SecondPerson/Art/Textures", "*.png"))
                AssetDatabase.ImportAsset(path.Replace('\\','/'), ImportAssetOptions.ForceSynchronousImport);
            foreach (string path in Directory.GetFiles("Assets/SecondPerson/Art/Models", "*.fbx"))
                AssetDatabase.ImportAsset(path.Replace('\\','/'), ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssets();
            LaboratoryBuilder.Build();
            LaboratoryAudit.Run();
            Debug.Log("首次导入材质与保存场景已检查；仍需 Game View 操作验收。");
        }
    }
}
