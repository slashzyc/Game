using System.IO;
using UnityEditor;

namespace SecondPerson.EditorTools
{
    [InitializeOnLoad]
    internal static class FirstImport
    {
        static FirstImport()
        {
            if (!File.Exists(LaboratoryBuilder.ScenePath) && !SessionState.GetBool("SecondPerson.ImportAttempted", false))
                EditorApplication.delayCall += Prepare;
        }

        static void Prepare()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { EditorApplication.delayCall += Prepare; return; }
            if (File.Exists(LaboratoryBuilder.ScenePath)) return;
            // Asset generation is opt-in for this project's first import, never overwrites an existing scene.
            // The shipped ready marker is written only after all real FBX models have been exported.
            if (!File.Exists("Assets/SecondPerson/Art/Source/ART_READY.txt")) return;
            SessionState.SetBool("SecondPerson.ImportAttempted", true);
            LaboratoryBuilder.Build();
        }
    }
}
