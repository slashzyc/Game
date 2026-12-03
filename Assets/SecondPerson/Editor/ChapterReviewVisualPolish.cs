using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SecondPerson.UnityRuntime;

namespace SecondPerson.EditorTools
{
    /// <summary>Repeatable R03/R05/R06 migration. Keeps narrative, colliders, interaction anchors and camera untouched.</summary>
    public static class ChapterReviewVisualPolish
    {
        const string Base = "Assets/SecondPerson/";
        const string MaterialFolder = Base + "Generated/Materials/Review";
        const string FeatureName = "签字 · 接触环境遮蔽";
        static readonly Color Paper = new Color(.83f, .81f, .72f);
        static readonly Color Ink = new Color(.045f, .060f, .057f);
        [Serializable] public sealed class Report
        {
            public string scope;
            public List<string> changes = new List<string>();
            public int materialsAssigned, lightsAdjusted, signsAdjusted;
            public bool globalContactOcclusion;
        }

        public static Report Apply(GameObject root, bool allRooms, bool applyProjectSettings = true)
        {
            if (!root) throw new ArgumentNullException(nameof(root));
            if (Application.isPlaying) throw new InvalidOperationException("Visual migration requires edit mode.");
            EnsureFolder(MaterialFolder);
            var report = new Report { scope = allRooms ? "AllRooms" : "OfficeOnly" };
            PolishOfficeText(root, report);
            PolishRoomSigns(root, allRooms, report);
            if (allRooms) { PolishOtherBoards(root, report); PolishProjection(root, report); }
            PolishMaterials(root, allRooms, report);
            PolishLights(root, allRooms, report);
            if (allRooms && applyProjectSettings)
            {
                ConfigureContactOcclusion(report);
                report.changes.Add("Ambient trilight: sky " + RenderSettings.ambientSkyColor + " -> (0.40,0.46,0.50); equator " + RenderSettings.ambientEquatorColor + " -> (0.26,0.30,0.32); ground " + RenderSettings.ambientGroundColor + " -> (0.13,0.15,0.16)");
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.40f,.46f,.50f);
                RenderSettings.ambientEquatorColor = new Color(.26f,.30f,.32f);
                RenderSettings.ambientGroundColor = new Color(.13f,.15f,.16f);
            }
            // TextMesh shares a dynamic font atlas; RequestCharacters may resize it during fitting.
            foreach (var text in root.GetComponentsInChildren<TextMesh>(true))
            {
                var renderer = text.GetComponent<Renderer>();
                if (text.font && renderer && renderer.sharedMaterial && renderer.sharedMaterial.shader && renderer.sharedMaterial.shader.name.Contains("WorldText"))
                { renderer.sharedMaterial.mainTexture = text.font.material.mainTexture; EditorUtility.SetDirty(renderer.sharedMaterial); }
            }
            Changed(root);
            return report;
        }

        static void PolishOfficeText(GameObject root, Report report)
        {
            TextMesh text = FindText(root, "个人问题索引");
            if (!text) throw new InvalidOperationException("Office question TextMesh is missing.");
            // The four existing pinned memos occupy the board edges. This card uses its clear central strip.
            Card(root, "审查·办公室问题卡", new Vector3(7.10f,1.67f,3.382f), new Vector2(.80f,.70f), Vector3.back);
            FitText(text, "第三步\n待复核", new Vector3(7.10f,1.67f,3.372f), Vector3.back, .73f,.59f,.040f, Ink, report);
        }

        static void PolishOtherBoards(GameObject root, Report report)
        {
            var maintenance = FindText(root, "维护简报");
            if (maintenance)
            {
                Card(root,"审查·维护记录卡",new Vector3(-5.50f,1.49f,-3.382f),new Vector2(.80f,.68f),Vector3.forward);
                FitText(maintenance,"维护记录\nS-17",new Vector3(-5.50f,1.49f,-3.372f),Vector3.forward,.73f,.58f,.040f,Ink,report);
            }
            var archive = FindText(root,"边界图注");
            if (archive)
            {
                Card(root,"审查·档案范围卡",new Vector3(-5.80f,1.63f,-3.838f),new Vector2(.80f,.57f),Vector3.back);
                FitText(archive,"范围边界\n待核对",new Vector3(-5.80f,1.63f,-3.848f),Vector3.back,.73f,.48f,.035f,Ink,report);
            }
            var laboratory = FindText(root,"实验室内墙识别");
            if (laboratory) FitText(laboratory,"实验室 L/02\n材料研究与复核",new Vector3(-5.50f,2.39f,10.65f),Vector3.back,2.68f,.43f,.045f,new Color(.12f,.20f,.21f),report);
            // Dynamic instruments, the manuscript, notices and seven-line report projection retain their full state-aware content.
        }

        static void PolishProjection(GameObject root, Report report)
        {
            var text=FindText(root,"真实报告投影");
            if(!text) throw new InvalidOperationException("State-aware meeting projection is missing.");
            float before=text.characterSize;
            text.transform.SetPositionAndRotation(new Vector3(4.42f,2.22f,10.51f),Quaternion.identity);
            text.transform.localScale=Vector3.one;
            text.anchor=TextAnchor.UpperLeft; text.alignment=TextAlignment.Left; text.fontSize=96;
            text.lineSpacing=.75f; text.fontStyle=FontStyle.Bold; text.richText=false; text.characterSize=.05f;
            text.text=ChapterFlow.ProjectionFitSample;
            if(!text.font) throw new InvalidOperationException("Meeting projection font is missing.");
            text.font.RequestCharactersInTexture(text.text,text.fontSize,FontStyle.Bold);
            var renderer=text.GetComponent<MeshRenderer>();Vector3 size=renderer.localBounds.size;
            if(size.x<=0||size.y<=0) throw new InvalidOperationException("Meeting projection cannot be measured.");
            text.characterSize*=Mathf.Min(1,Mathf.Min(2.56f/size.x,1.42f/size.y));
            text.text=ChapterFlow.ProjectionPendingText;
            text.font.RequestCharactersInTexture(text.text,text.fontSize,FontStyle.Bold);
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            report.changes.Add("真实报告投影: seven-line compact summary; characterSize="+before.ToString("F5")+" -> "+text.characterSize.ToString("F5")+"; bold; lineSpacing=.75; fitted 2.56x1.42m; full report and limits remain in inspection UI");
            report.signsAdjusted++;Changed(text);Changed(text.transform);Changed(renderer);
        }
        static void PolishRoomSigns(GameObject root, bool allRooms, Report report)
        {
            var plates = root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="房间导引牌").ToArray();
            foreach (var text in root.GetComponentsInChildren<TextMesh>(true).Where(t=>t.name=="导引文字"))
            {
                bool office = text.text.Contains("办公室") || text.text.Contains("O02");
                if (!allRooms && !office) continue;
                var plate = plates.OrderBy(t=>Vector3.Distance(t.position,text.transform.position)).FirstOrDefault();
                if (!plate || Vector3.Distance(plate.position,text.transform.position) > 1f) throw new InvalidOperationException("Room sign has no nearby backing plate.");
                string label = office ? "办公室 O02" : text.text.Contains("L02") ? "实验室 L02" : text.text.Contains("C03") ? "控制室 C03" : text.text.Contains("A01") ? "档案室 A01" : text.text.Contains("M01") ? "会议室 M01" : text.text;
                Vector3 outward = plate.forward;
                FitText(text,label,plate.position+outward*.016f,outward,.96f,.21f,.037f,new Color(.84f,.91f,.87f),report);
            }
        }

        static void FitText(TextMesh text, string content, Vector3 position, Vector3 outward, float width, float height, float maxSize, Color color, Report report)
        {
            string before = text.text.Replace("\n"," / ")+"; characterSize="+text.characterSize.ToString("F5");
            text.transform.SetPositionAndRotation(position,Quaternion.LookRotation(-outward,Vector3.up));
            text.transform.localScale = Vector3.one;
            text.text = content; text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center;
            text.fontSize = 96; text.lineSpacing = 1.14f; text.fontStyle = FontStyle.Normal; text.richText = false; text.color = color; text.characterSize = maxSize;
            if (!text.font) throw new InvalidOperationException(text.name+" has no font.");
            text.font.RequestCharactersInTexture(content,96,FontStyle.Normal);
            var renderer = text.GetComponent<MeshRenderer>();
            var bounds = renderer.localBounds.size;
            if (bounds.x <= 0 || bounds.y <= 0) throw new InvalidOperationException(text.name+" cannot be measured.");
            text.characterSize *= Mathf.Min(1,Mathf.Min(width/bounds.x,height/bounds.y));
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            report.changes.Add(text.name+": "+before+" -> "+content.Replace("\n"," / ")+"; characterSize="+text.characterSize.ToString("F5")+"; box="+width+"x"+height+"m; position="+position);
            report.signsAdjusted++; Changed(text); Changed(text.transform); Changed(renderer);
        }

        static void Card(GameObject root, string name, Vector3 position, Vector2 size, Vector3 normal)
        {
            var existing = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
            GameObject card;
            if (existing) card = existing.gameObject;
            else { card = GameObject.CreatePrimitive(PrimitiveType.Cube); card.name=name; card.transform.SetParent(root.transform); var collider=card.GetComponent<Collider>(); if(collider) UnityEngine.Object.DestroyImmediate(collider); }
            card.transform.SetPositionAndRotation(position,Quaternion.LookRotation(normal));
            card.transform.localScale = new Vector3(size.x,size.y,.003f);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder+"/Review_PinboardPaper.mat");
            if (!material) { material=new Material(Shader.Find("Universal Render Pipeline/Lit")); material.name="Review_PinboardPaper"; AssetDatabase.CreateAsset(material,MaterialFolder+"/Review_PinboardPaper.mat"); }
            material.SetColor("_BaseColor",Paper); material.SetFloat("_Smoothness",.06f); material.SetFloat("_Metallic",0);
            var r=card.GetComponent<Renderer>(); r.sharedMaterial=material; r.shadowCastingMode=ShadowCastingMode.Off;
            EditorUtility.SetDirty(material); Changed(card.transform); Changed(r);
        }

        static bool InOffice(Vector3 p) => p.x >= 1.20f && p.x <= 9.85f && p.z >= -3.71f && p.z <= 3.71f;
        static void PolishMaterials(GameObject root, bool allRooms, Report report)
        {
            var cache = new Dictionary<string,Material>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is SkinnedMeshRenderer || renderer.GetComponent<TextMesh>() || (!allRooms && !InOffice(renderer.bounds.center))) continue;
                var slots=renderer.sharedMaterials; bool changed=false;
                for(int i=0;i<slots.Length;i++)
                {
                    var source=slots[i]; if(!source || !source.HasProperty("_BaseMap")) continue;
                    string texture=source.GetTexture("_BaseMap") ? source.GetTexture("_BaseMap").name : "";
                    string kind=null;
                    bool floor=renderer.name.EndsWith("地板",StringComparison.Ordinal);
                    if(texture=="CH_Oak_BaseColor" || texture=="SP_Wood_BaseColor" || source.name.StartsWith("Review_Oak_")) kind=floor?"Oak_Floor":"Oak_Furniture";
                    else if(texture=="CH_Terrazzo_BaseColor" || source.name=="Review_Terrazzo") kind="Terrazzo";
                    else if(texture=="CH_Carpet_BaseColor" || source.name=="Review_Carpet") kind="Carpet";
                    else if(texture=="CH_Fabric_BaseColor" || source.name=="Review_Fabric") kind="Fabric";
                    else if(texture=="CH_Wall_BaseColor" || source.name=="Review_Plaster") kind="Plaster";
                    if(kind==null)continue;
                    if(!cache.TryGetValue(kind,out var polished))
                    {
                        string path=MaterialFolder+"/Review_"+kind+".mat";
                        polished=AssetDatabase.LoadAssetAtPath<Material>(path);
                        if(!polished) { polished=new Material(source); polished.name="Review_"+kind; AssetDatabase.CreateAsset(polished,path); }
                        string before=source.name+"; smoothness="+source.GetFloat("_Smoothness").ToString("F2")+"; normal="+source.GetFloat("_BumpScale").ToString("F2")+"; UV="+source.GetTextureScale("_BaseMap");
                        if(kind.StartsWith("Oak_"))
                        {
                            var wood=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Art/Textures/SP_Wood_BaseColor.png");
                            if(!wood)throw new InvalidOperationException("Existing quieter wood texture is missing.");
                            // Keep grain as a restrained URP detail layer: main albedo fixes material colour,
                            // detail scale controls contrast without flattening lighting or editing texture pixels.
                            polished.SetTexture("_BaseMap",null);
                            polished.SetColor("_BaseColor",floor?new Color(.32f,.25f,.19f):new Color(.38f,.28f,.19f));
                            polished.SetTexture("_DetailAlbedoMap",wood);
                            polished.SetFloat("_DetailAlbedoMapScale",floor?.18f:.26f);
                            polished.SetTextureScale("_DetailAlbedoMap",floor?new Vector2(.55f,.55f):new Vector2(1,.55f));
                            polished.DisableKeyword("_DETAIL_MULX2");polished.EnableKeyword("_DETAIL_SCALED");
                            polished.SetFloat("_Smoothness",floor?.25f:.30f);
                            // The old normals follow a different grain pattern. Disable them instead of creating mismatched highlights.
                            polished.SetTexture("_BumpMap",null); polished.SetFloat("_BumpScale",0); polished.DisableKeyword("_NORMALMAP");
                            polished.SetTextureScale("_BaseMap",floor?new Vector2(.55f,.55f):new Vector2(1,.55f));
                        }
                        else
                        {
                            float smooth=kind=="Terrazzo"?.25f:kind=="Plaster"?.12f:.05f;
                            polished.SetFloat("_Smoothness",smooth);
                            polished.SetFloat("_BumpScale",kind=="Terrazzo"?.12f:kind=="Plaster"?.12f:.10f);
                            polished.SetTextureScale("_BaseMap",kind=="Terrazzo"?new Vector2(.72f,.72f):Vector2.one);
                            polished.SetTextureScale("_BumpMap",polished.GetTextureScale("_BaseMap"));
                        }
                        report.changes.Add("Material "+kind+": "+before+" -> "+polished.name+"; smoothness="+polished.GetFloat("_Smoothness").ToString("F2")+"; normal="+polished.GetFloat("_BumpScale").ToString("F2")+"; UV="+polished.GetTextureScale("_BaseMap"));
                        EditorUtility.SetDirty(polished); cache.Add(kind,polished);
                    }
                    if(slots[i]!=polished){slots[i]=polished;changed=true;report.materialsAssigned++;}
                }
                if(changed){renderer.sharedMaterials=slots;Changed(renderer);}
            }
        }

        static void PolishLights(GameObject root, bool allRooms, Report report)
        {
            foreach(var light in root.GetComponentsInChildren<Light>(true))
            {
                bool office=light.name.Contains("办公室")||light.name=="林致远暖桌灯";
                if(!allRooms&&!office)continue;
                string before=LightDescription(light);
                if(light.name=="林致远办公室顶光") { light.color=new Color(1,.92f,.82f); light.intensity=2.6f; light.spotAngle=120; light.innerSpotAngle=88; }
                else if(light.name=="办公室窗侧漫射光") { light.color=new Color(.78f,.87f,1);light.intensity=6.4f;light.shadowStrength=.70f; }
                else if(light.name=="林致远暖桌灯")
                {
                    light.type=LightType.Spot;light.color=new Color(1,.83f,.64f);light.intensity=2.1f;light.range=2.6f;light.spotAngle=92;light.innerSpotAngle=56;light.shadows=LightShadows.Soft;light.shadowStrength=.65f;
                    light.transform.rotation=Quaternion.LookRotation(new Vector3(7.02f,.79f,1.72f)-light.transform.position);
                }
                else if(allRooms && light.name.EndsWith("顶光",StringComparison.Ordinal)) {light.intensity=3.15f;light.color=new Color(.84f,.92f,1);light.spotAngle=122;light.innerSpotAngle=90;}
                else if(allRooms && light.name=="会议室窗侧漫射光") {light.intensity=6.0f;light.shadowStrength=.70f;}
                if(light.shadows!=LightShadows.None)ConfigureShadow(light,light.name=="林致远暖桌灯"?.06f:.10f);
                report.changes.Add("Light "+light.name+" at "+light.transform.position+": "+before+" -> "+LightDescription(light));
                report.lightsAdjusted++;Changed(light);Changed(light.transform);
            }
            Fill(root,"办公室门侧回光",new Vector3(4.18f,2.23f,.10f),new Vector3(6.8f,1.18f,1.30f),new Color(.78f,.87f,.96f),.95f,5.2f,report);
            if(allRooms)
            {
                Fill(root,"实验室工作区回光",new Vector3(-3.3f,2.35f,7.0f),new Vector3(-6.2f,1.15f,7.7f),new Color(.83f,.90f,1),.65f,6,report);
                Fill(root,"控制室面板回光",new Vector3(-3.4f,2.35f,.9f),new Vector3(-6.5f,1.15f,-.2f),new Color(.82f,.90f,1),.65f,6,report);
                Fill(root,"档案室阅读回光",new Vector3(-3.4f,2.3f,-6.3f),new Vector3(-6.2f,1.12f,-7.0f),new Color(1,.91f,.79f),.60f,6,report);
                Fill(root,"会议室人物回光",new Vector3(3.4f,2.35f,7.1f),new Vector3(6.0f,1.2f,8.0f),new Color(.85f,.91f,1),.70f,6,report);
            }
        }
        static void Fill(GameObject root,string name,Vector3 position,Vector3 target,Color color,float intensity,float range,Report report)
        {
            var node=root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
            if(!node){node=new GameObject(name).transform;node.SetParent(root.transform);}
            var light=node.GetComponent<Light>(); if(!light) light=node.gameObject.AddComponent<Light>();
            string before=LightDescription(light);node.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));
            light.type=LightType.Spot;light.color=color;light.intensity=intensity;light.range=range;light.spotAngle=108;light.innerSpotAngle=65;light.shadows=LightShadows.None;light.cullingMask=~(1<<10);
            report.changes.Add("Fill "+name+": "+before+" -> "+LightDescription(light));report.lightsAdjusted++;Changed(node);Changed(light);
        }
        static void ConfigureShadow(Light light,float normalBias)
        {
            light.shadowBias=.025f;light.shadowNormalBias=normalBias;
            var data=light.GetComponent<UniversalAdditionalLightData>(); if(!data) data=light.gameObject.AddComponent<UniversalAdditionalLightData>();
            data.usePipelineSettings=false;
            var serialized=new SerializedObject(data);var tier=serialized.FindProperty("m_AdditionalLightsShadowResolutionTier");
            if(tier==null)throw new InvalidOperationException("URP additional-light shadow tier field changed.");
            tier.intValue=1;serialized.ApplyModifiedPropertiesWithoutUndo();Changed(data);
        }
        static string LightDescription(Light l)=>l.type+"; intensity="+l.intensity.ToString("F2")+"; range="+l.range.ToString("F2")+"; shadows="+l.shadows+"; strength="+l.shadowStrength.ToString("F2")+"; bias="+l.shadowBias.ToString("F3")+"/"+l.shadowNormalBias.ToString("F3")+"; color="+l.color;

        static void ConfigureContactOcclusion(Report report)
        {
            var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Base+"Generated/LaboratoryRenderer.asset");
            if(!renderer)throw new InvalidOperationException("Existing URP renderer is missing.");
            var feature=renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
            bool created=!feature;
            if(!feature){feature=ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();feature.name=FeatureName;AssetDatabase.AddObjectToAsset(feature,renderer);renderer.rendererFeatures.Add(feature);}
            var so=new SerializedObject(feature);var settings=so.FindProperty("m_Settings");
            if(settings==null)throw new InvalidOperationException("URP SSAO settings schema changed.");
            Set(settings,"AOMethod",1);Set(settings,"Downsample",false);Set(settings,"AfterOpaque",false);Set(settings,"Source",1);Set(settings,"NormalSamples",1);
            Set(settings,"Intensity",.70f);Set(settings,"DirectLightingStrength",.12f);Set(settings,"Radius",.20f);Set(settings,"Samples",1);Set(settings,"BlurQuality",0);Set(settings,"Falloff",25f);
            so.ApplyModifiedPropertiesWithoutUndo();feature.SetActive(true);feature.Create();
            var rendererObject=new SerializedObject(renderer);var map=rendererObject.FindProperty("m_RendererFeatureMap");
            if(map!=null){map.arraySize=renderer.rendererFeatures.Count;for(int i=0;i<map.arraySize;i++){AssetDatabase.TryGetGUIDAndLocalFileIdentifier(renderer.rendererFeatures[i],out string guid,out long id);map.GetArrayElementAtIndex(i).longValue=id;}rendererObject.ApplyModifiedPropertiesWithoutUndo();}
            renderer.SetDirty();EditorUtility.SetDirty(feature);EditorUtility.SetDirty(renderer);
            report.globalContactOcclusion=true;report.changes.Add("URP SSAO "+(created?"added":"updated")+": full resolution, DepthNormals, interleaved noise, 8 samples, bilateral blur; intensity .70; radius .20m; direct .12; falloff 25m. No pipeline shadow preference changed.");
        }
        static void Set(SerializedProperty parent,string name,int value){var p=parent.FindPropertyRelative(name);if(p==null)throw new InvalidOperationException(name);p.intValue=value;}
        static void Set(SerializedProperty parent,string name,float value){var p=parent.FindPropertyRelative(name);if(p==null)throw new InvalidOperationException(name);p.floatValue=value;}
        static void Set(SerializedProperty parent,string name,bool value){var p=parent.FindPropertyRelative(name);if(p==null)throw new InvalidOperationException(name);p.boolValue=value;}
        static TextMesh FindText(GameObject root,string name)=>root.GetComponentsInChildren<TextMesh>(true).FirstOrDefault(t=>t.name==name);
        static void Changed(UnityEngine.Object value){EditorUtility.SetDirty(value);if(PrefabUtility.IsPartOfPrefabInstance(value))PrefabUtility.RecordPrefabInstancePropertyModifications(value);}
        static void EnsureFolder(string path){if(AssetDatabase.IsValidFolder(path))return;string parent=Path.GetDirectoryName(path).Replace('\\','/');EnsureFolder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));}
    }
}