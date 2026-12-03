using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SecondPerson.EditorTools
{
    public sealed class ArtImportSettings : AssetPostprocessor
    {
        [Serializable] class MaterialList { public MaterialSpec[] items; }
        [Serializable] class UnityMaterialList { public MaterialSpec[] materials; }
        [Serializable] class MaterialSpec
        {
            public string name; public float[] baseColor; public float metallic; public float roughness; public float alpha = 1; public float emission;
            public string baseColorTexture; public string roughnessTexture; public string normalTexture; public bool alphaClip;
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/SecondPerson/Art/Models/")) return;
            // Material recipes are read as source text; declare them so Unity invalidates the model artifact when they change.
            context.DependsOnSourceAsset("Assets/SecondPerson/Art/Source/PropMaterials.json");
            context.DependsOnSourceAsset("Assets/SecondPerson/Art/Source/UnityMaterials.json");
            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1; importer.useFileScale = true;
            importer.importCameras = false; importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            bool human = assetPath.Contains("LinZhiyuan") || assetPath.Contains("Assistant") || assetPath.Contains("Director") || assetPath.Contains("Reviewer");
            importer.importAnimation = human;
            if (human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.optimizeGameObjects = false;
            }
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith("Assets/SecondPerson/Art/Models/")) return;
            if (!assetPath.Contains("LinZhiyuan") && !assetPath.Contains("Assistant") && !assetPath.Contains("Director") && !assetPath.Contains("Reviewer")) return;
            var importer = (ModelImporter)assetImporter;
            if (importer.clipAnimations.Length > 0) return; // Preserve artist-edited clip ranges.
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.loopTime = clip.name.Contains("Idle") || clip.name.Contains("Walk") || (assetPath.EndsWith("/LinZhiyuan.fbx", StringComparison.Ordinal) && clip.name.Contains("Turn") && Mathf.Abs((clip.lastFrame - clip.firstFrame) - 18f) <= 1f);
                clip.lockRootHeightY = true; clip.keepOriginalPositionY = true;
                clip.lockRootPositionXZ = true; clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
        }

        void OnPostprocessMaterial(Material material)
        {
            if (!assetPath.StartsWith("Assets/SecondPerson/Art/Models/")) return;
            Texture texture = material.mainTexture;
            Color color = material.HasProperty("_Color") ? material.color : Color.white;
            float metallic = material.HasProperty("_Metallic") ? material.GetFloat("_Metallic") : 0;
            float roughness = .65f;
            float emission = 0;
            bool cutout = false;
            Texture normal = null;
            string specPath = "Assets/SecondPerson/Art/Source/PropMaterials.json";
            if (File.Exists(specPath))
            {
                var specs = JsonUtility.FromJson<MaterialList>("{\"items\":" + File.ReadAllText(specPath) + "}");
                foreach (var spec in specs.items)
                    if (material.name == spec.name || material.name.StartsWith(spec.name + ".", StringComparison.Ordinal))
                    {
                        color = new Color(spec.baseColor[0], spec.baseColor[1], spec.baseColor[2], spec.alpha);
                        metallic = spec.metallic; roughness = spec.roughness; emission = spec.emission;
                        if (!string.IsNullOrEmpty(spec.baseColorTexture))
                        {
                            texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SecondPerson/Art/Textures/" + spec.baseColorTexture);
                            if (texture) color = Color.white;
                        }
                        break;
                    }
            }
            string unitySpecPath = "Assets/SecondPerson/Art/Source/UnityMaterials.json";
            if (File.Exists(unitySpecPath))
            {
                var specs = JsonUtility.FromJson<UnityMaterialList>(File.ReadAllText(unitySpecPath));
                foreach (var spec in specs.materials)
                    if (material.name == spec.name || material.name.StartsWith(spec.name + ".", StringComparison.Ordinal))
                    {
                        if (spec.baseColor != null && spec.baseColor.Length >= 3)
                            color = new Color(spec.baseColor[0],spec.baseColor[1],spec.baseColor[2],spec.baseColor.Length > 3 ? spec.baseColor[3] : 1);
                        metallic = spec.metallic; roughness = spec.roughness; cutout = spec.alphaClip; emission = spec.emission;
                        if (!string.IsNullOrEmpty(spec.baseColorTexture)) texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SecondPerson/Art/Textures/" + spec.baseColorTexture);
                        if (!string.IsNullOrEmpty(spec.normalTexture)) normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SecondPerson/Art/Textures/" + spec.normalTexture);
                        break;
                    }
            }
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP/Lit 尚未导入，不能替换为粉色或错误渲染管线材质。");
            material.shader = shader;
            material.SetColor("_BaseColor", color); material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Metallic", metallic); material.SetFloat("_Smoothness", 1 - roughness);
            if (normal) { material.SetTexture("_BumpMap",normal); material.SetFloat("_BumpScale",.6f); material.EnableKeyword("_NORMALMAP"); }
            material.SetFloat("_Cull", (int)CullMode.Back);
            if (emission > 0) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * emission); }
            if (color.a < .99f)
            {
                material.SetFloat("_Surface", 1); material.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha); material.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); material.SetFloat("_ZWrite", 0);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = (int)RenderQueue.Transparent;
            }
            if (cutout)
            {
                material.SetFloat("_AlphaClip", 1); material.SetFloat("_Cutoff", .3f); material.EnableKeyword("_ALPHATEST_ON"); material.SetFloat("_Cull", (int)CullMode.Off);
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/SecondPerson/Art/Textures/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 2048; importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (assetPath.IndexOf("normal", StringComparison.OrdinalIgnoreCase) >= 0) importer.textureType = TextureImporterType.NormalMap;
            if (assetPath.Contains("Roughness")) importer.sRGBTexture = false;
            importer.alphaIsTransparency = true;
        }
    }
}

