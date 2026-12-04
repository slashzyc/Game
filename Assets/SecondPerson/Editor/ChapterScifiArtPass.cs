using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using SecondPerson.UnityRuntime;

namespace SecondPerson.EditorTools
{
    /// <summary>Authored, repeatable facility dressing. Only fixed decoration and scenery materials are changed.</summary>
    public static class ChapterScifiArtPass
    {
        public const string OwnedRoot = "科幻设施·固定装饰";
        public const string MaterialFolder = "Assets/SecondPerson/Generated/Materials/Scifi";
        const string MaterialBase = "Assets/SecondPerson/Generated/Materials/";
        static readonly Color Ceramic = new Color(.53f,.61f,.65f);
        static readonly Color Graphite = new Color(.065f,.11f,.135f);
        static readonly Color Steel = new Color(.25f,.35f,.40f);
        static readonly Color Cyan = new Color(.28f,.73f,.82f);
        static readonly Color Amber = new Color(.91f,.61f,.27f);
        static readonly Color White = new Color(.82f,.90f,.93f);

        [Serializable] public sealed class Report
        {
            public string style = "Quiet near-future research facility: ceramic service panels, graphite instrument enclosures, cold-white task lighting, cyan interfaces and amber physical work zones.";
            public int ownedObjects, ownedRenderers, materialsAssigned, lightsAdjusted, collidersBefore, collidersAfter, interactables;
            public bool interactionAnchorsUnchanged;
            public string[] affectedRooms = { "办公室 O02", "中央走廊", "实验室 L02", "控制室 C03", "档案室 A01", "会议室 M01" };
            public List<string> changes = new List<string>();
        }

        sealed class Palette
        {
            public Material wall, graphite, ceramic, steel, cyan, amber, white, glass, text;
            public Font font;
        }

        public static Report Apply(GameObject root)
        {
            if (!root) throw new ArgumentNullException(nameof(root));
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play before applying the facility art pass.");
            var report = new Report();
            report.collidersBefore = root.GetComponentsInChildren<Collider>(true).Length;
            var anchors = AnchorSnapshot(root);
            report.interactables = root.GetComponentsInChildren<Interactable>(true).Length;
            EnsureFolder(MaterialFolder);
            var palette = MakePalette(root);
            var layer = Node(root.transform, OwnedRoot, Vector3.zero, Quaternion.identity);
            ReassignArchitecture(root, layer, palette, report);
            BuildOffice(layer, palette);
            BuildLaboratory(layer, palette);
            BuildControlRoom(layer, palette);
            BuildArchive(layer, palette);
            BuildMeetingRoom(layer, palette);
            BuildCorridor(layer, palette);
            DressOperationSurfaces(root, layer, palette);
            RefineAuthoredLights(root, report);
            // RequestCharacters can rebuild the shared dynamic font atlas: refresh every world label,
            // including existing narrative text, after all new labels have been fitted.
            foreach (var label in root.GetComponentsInChildren<TextMesh>(true))
            {
                var renderer = label.GetComponent<MeshRenderer>();
                if (label.font && renderer && renderer.sharedMaterial && renderer.sharedMaterial.shader && renderer.sharedMaterial.shader.name == "SecondPerson/WorldTextDepth")
                {
                    renderer.sharedMaterial.mainTexture = label.font.material.mainTexture;
                    EditorUtility.SetDirty(renderer.sharedMaterial);
                }
            }
            report.ownedObjects = layer.GetComponentsInChildren<Transform>(true).Length;
            report.ownedRenderers = layer.GetComponentsInChildren<Renderer>(true).Length;
            report.collidersAfter = root.GetComponentsInChildren<Collider>(true).Length;
            report.interactionAnchorsUnchanged = anchors == AnchorSnapshot(root);
            if (report.collidersBefore != report.collidersAfter || !report.interactionAnchorsUnchanged)
                throw new InvalidOperationException("Art pass changed collision or an interaction anchor; do not save this migration.");
            report.changes.Add("Six zones share ceramic wall cassettes, finite cable runs and recessed instrument housings; human office wood and archival paper are retained.");
            report.changes.Add("Every added mesh is collider-free, shadow-free and eligible for static batching. Existing colliders, task transforms, state lamps and seven-line projection are preserved.");
            report.changes.Add("Task surfaces have shallow metal rests and small fixed labels. Labels identify equipment; existing runtime systems continue to own power, calibration and completion state.");
            Changed(layer.gameObject);
            return report;
        }

        static Palette MakePalette(GameObject root)
        {
            var sourceText = root.GetComponentsInChildren<TextMesh>(true).FirstOrDefault(t => t.font);
            if (!sourceText) throw new InvalidOperationException("Existing Chinese world font not found.");
            var p = new Palette(); p.font = sourceText.font;
            p.wall = Material("Scifi_WallCeramic", Ceramic, .02f, .20f, null, MaterialBase + "Review/Review_Plaster.mat");
            p.ceramic = Material("Scifi_CeramicCassette", new Color(.43f,.51f,.55f), .08f, .28f);
            p.graphite = Material("Scifi_GraphiteEnclosure", Graphite, .28f, .32f);
            p.steel = Material("Scifi_BrushedSteel", Steel, .55f, .40f);
            p.cyan = Material("Scifi_CyanInterface", Cyan, .10f, .36f, Cyan * .65f);
            p.amber = Material("Scifi_AmberWorkmark", Amber, .05f, .24f, Amber * .28f);
            p.white = Material("Scifi_WhiteDiffuser", White, 0, .20f, White * 1.15f);
            p.glass = Material("Scifi_InstrumentGlass", new Color(.035f,.095f,.12f), .15f, .72f);
            string path = MaterialFolder + "/Scifi_WorldLabel.mat";
            p.text = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!p.text)
            {
                var shader = Shader.Find("SecondPerson/WorldTextDepth");
                if (!shader) throw new InvalidOperationException("Existing depth-tested world text shader missing.");
                p.text = new Material(shader) { name = "Scifi_WorldLabel" };
                AssetDatabase.CreateAsset(p.text, path);
            }
            p.text.SetColor("_Color", Color.white); p.text.mainTexture = p.font.material.mainTexture;
            EditorUtility.SetDirty(p.text);
            return p;
        }

        static void ReassignArchitecture(GameObject root, Transform owned, Palette p, Report report)
        {
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.transform.IsChildOf(owned) || renderer.GetComponent<TextMesh>()) continue;
                var materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i=0; i<materials.Length; i++)
                {
                    var material = materials[i]; if (!material) continue;
                    string name = material.name;
                    // Explicit scenery materials only: imported character, paper, glass and instrument state materials stay owned by their original systems.
                    if (name == "Review_Plaster" || name == "Chapter CH_Wall" || name == "Scifi_WallCeramic")
                    { materials[i] = p.wall; changed = true; }
                    else if (name == "Chapter aluminium" || name == "Scifi_BrushedSteel")
                    { materials[i] = p.steel; changed = true; }
                    else if (name == "Chapter graphite" || name == "Scifi_GraphiteEnclosure")
                    { materials[i] = p.graphite; changed = true; }
                }
                if (changed) { renderer.sharedMaterials = materials; Changed(renderer); report.materialsAssigned++; }
            }
        }

        static void BuildOffice(Transform root, Palette p)
        {
            var zone = Node(root,"O02·办公室",Vector3.zero,Quaternion.identity);
            WallBay(zone,"索引墙",new Vector3(6.85f,1.63f,3.48f),Vector3.back,4.65f,2.60f,p);
            PanelLabel(zone,"办公室内标",new Vector3(4.98f,2.58f,3.38f),Vector3.back,"O02",.72f,.28f,p);
            CableRun(zone,"北墙服务轨",new Vector3(5.70f,2.91f,3.34f),6.3f,p);
            // A warm, personal work surface remains the visual focus inside a colder institution.
            CeilingFixture(zone,"阅读侧顶灯",new Vector3(6.60f,3.10f,-.20f),1.70f,p);
            PanelLabel(zone,"通讯端口标",new Vector3(9.53f,1.93f,-.80f),Vector3.left,"COM / 02",.66f,.21f,p);
            WallBay(zone,"南墙服务盒",new Vector3(6.95f,1.78f,-3.48f),Vector3.forward,2.50f,2.05f,p);
        }

        static void BuildLaboratory(Transform root, Palette p)
        {
            var zone=Node(root,"L02·实验室",Vector3.zero,Quaternion.identity);
            WallBay(zone,"装置背景墙",new Vector3(-5.60f,1.63f,10.68f),Vector3.back,6.00f,2.64f,p);
            CableRun(zone,"装置服务轨",new Vector3(-5.60f,2.95f,10.48f),7.05f,p);
            // Existing L02 / 材料研究与复核 title remains at the centre of this bay.
            PanelLabel(zone,"样本编号",new Vector3(-8.80f,2.28f,10.55f),Vector3.back,"S-17",.60f,.24f,p);
            CeilingFixture(zone,"装置工作顶灯",new Vector3(-5.60f,3.10f,8.05f),2.10f,p);
            CeilingFixture(zone,"备料顶灯",new Vector3(-5.60f,3.10f,5.25f),1.50f,p);
            var rail=Node(zone,"北墙维护脊",new Vector3(-8.92f,1.57f,10.49f),Quaternion.identity);
            Box(rail,"轨槽",Vector3.zero,new Vector3(.16f,2.44f,.12f),p.graphite);
            Box(rail,"线束",new Vector3(0,0,-.075f),new Vector3(.045f,2.27f,.025f),p.steel);
            Box(rail,"检修封签",new Vector3(0,.74f,-.10f),new Vector3(.10f,.12f,.014f),p.amber);
        }

        static void BuildControlRoom(Transform root, Palette p)
        {
            var zone=Node(root,"C03·控制室",Vector3.zero,Quaternion.identity);
            WallBay(zone,"校准背景墙",new Vector3(-9.58f,1.63f,.05f),Vector3.right,3.45f,2.64f,p);
            WallBay(zone,"控制台背景墙",new Vector3(-3.20f,1.65f,3.47f),Vector3.back,2.65f,2.60f,p);
            PanelLabel(zone,"控制室内标",new Vector3(-3.20f,2.57f,3.37f),Vector3.back,"C03 / CONTROL",1.90f,.26f,p);
            CeilingFixture(zone,"控制台顶灯",new Vector3(-4.0f,3.10f,1.30f),1.70f,p);
            CeilingFixture(zone,"校准顶灯",new Vector3(-7.60f,3.10f,-.60f),1.50f,p);
            CableRun(zone,"南墙服务轨",new Vector3(-5.70f,2.95f,-3.36f),6.60f,p);
        }

        static void BuildArchive(Transform root, Palette p)
        {
            var zone=Node(root,"A01·档案室",Vector3.zero,Quaternion.identity);
            WallBay(zone,"日志背景墙",new Vector3(-3.20f,1.62f,-10.68f),Vector3.forward,2.65f,2.60f,p);
            PanelLabel(zone,"档案内标",new Vector3(-3.20f,2.56f,-10.57f),Vector3.forward,"A01 / RECORDS",1.90f,.26f,p);
            CableRun(zone,"档案服务轨",new Vector3(-5.65f,2.94f,-10.43f),6.85f,p);
            CeilingFixture(zone,"档案核对顶灯",new Vector3(-5.60f,3.10f,-6.35f),1.70f,p);
            // Archival storage uses restrained amber location bands, with paper and book spines intact.
            foreach(float x in new[]{-7.50f,-5.80f})
            {
                string id=x.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);
                Box(zone,"架位灯槽"+id,new Vector3(x,2.24f,-10.04f),new Vector3(1.20f,.055f,.09f),p.graphite);
                Box(zone,"架位标记"+id,new Vector3(x-.40f,2.238f,-9.989f),new Vector3(.28f,.018f,.012f),p.amber);
            }
        }

        static void BuildMeetingRoom(Transform root, Palette p)
        {
            var zone=Node(root,"M01·会议室",Vector3.zero,Quaternion.identity);
            WallBay(zone,"投影背景墙",new Vector3(5.70f,1.62f,10.68f),Vector3.back,6.50f,2.60f,p);
            // Background remains behind the existing projection; no replacement overlay or static report text.
            PanelLabel(zone,"会议内标",new Vector3(3.25f,2.57f,10.54f),Vector3.back,"M01",.80f,.26f,p);
            CeilingFixture(zone,"会议桌顶灯",new Vector3(5.75f,3.10f,7.20f),2.30f,p);
            CableRun(zone,"会议北墙轨",new Vector3(5.65f,2.95f,10.44f),7.15f,p);
            PanelLabel(zone,"评审端口标",new Vector3(9.54f,1.95f,9.33f),Vector3.left,"REVIEW / 01",.74f,.23f,p);
        }

        static void BuildCorridor(Transform root, Palette p)
        {
            var zone=Node(root,"中央走廊·服务骨架",Vector3.zero,Quaternion.identity);
            foreach(float z in new[]{-8.80f,-4.20f,3.00f,9.30f})
            {
                string id=z.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);
                CeilingFixture(zone,"交通顶灯"+id,new Vector3(0,3.09f,z),1.28f,p);
            }
            // High service spines terminate at the corridor ends; the full walking width stays clear.
            Box(zone,"东侧高位线槽",new Vector3(1.31f,2.83f,0),new Vector3(.18f,.14f,20.85f),p.graphite);
            Box(zone,"西侧高位线槽",new Vector3(-1.31f,2.83f,0),new Vector3(.18f,.14f,20.85f),p.graphite);
            foreach(float z in new[]{-4.70f,2.70f,9.40f})
            {
                string id=z.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);
                WallBay(zone,"东检修盒"+id,new Vector3(1.385f,1.53f,z),Vector3.left,.67f,1.82f,p);
                Box(zone,"地面路线节点"+id,new Vector3(.99f,.008f,z),new Vector3(.13f,.005f,.36f),p.amber);
            }
            Portal(zone,"L02",new Vector3(-1.36f,2.40f,7.20f),Vector3.right,p);
            Portal(zone,"C03",new Vector3(-1.36f,2.40f,0),Vector3.right,p);
            Portal(zone,"A01",new Vector3(-1.36f,2.40f,-7.20f),Vector3.right,p);
            Portal(zone,"O02",new Vector3(1.36f,2.40f,0),Vector3.left,p);
            Portal(zone,"M01",new Vector3(1.36f,2.40f,7.20f),Vector3.left,p);
            PanelLabel(zone,"北端区划",new Vector3(0,2.10f,10.65f),Vector3.back,"研究与评审",2.0f,.34f,p);
        }

        static void DressOperationSurfaces(GameObject root, Transform owned, Palette p)
        {
            var zone=Node(owned,"操作设备·辨识构件",Vector3.zero,Quaternion.identity);
            var all=root.GetComponentsInChildren<Interactable>(true);
            // Attach decorative housings in their instrument's coordinates, while keeping them outside the actual hand / sensor / paper contact patch.
            InstrumentTray(zone,all,"sensor_rack","S-17",new Vector3(.45f,.804f,.32f),new Vector2(.39f,.37f),p);
            InstrumentTray(zone,all,"calibration_station","ZERO",new Vector3(0,.93f,.18f),new Vector2(.63f,.43f),p);
            InstrumentTray(zone,all,"main_terminal","CONTROL",new Vector3(.20f,.856f,.20f),new Vector2(.74f,.38f),p);
            InstrumentTray(zone,all,"communication_terminal","COMMS",new Vector3(-.20f,.806f,.10f),new Vector2(.85f,.42f),p);
            InstrumentTray(zone,all,"review_terminal","REVIEW",new Vector3(-.20f,.806f,.10f),new Vector2(.85f,.42f),p);
            InstrumentTray(zone,all,"raw_logs","RAW / LOG",new Vector3(-.20f,.806f,0),new Vector2(.88f,.47f),p);
            var power=all.FirstOrDefault(i=>i.stableId=="backup_power");
            if(power)
            {
                var anchor=Node(zone,"备用电源·面框",power.transform.position,power.transform.rotation);
                Box(anchor,"仪表侧梁左",new Vector3(-.36f,.42f,.318f),new Vector3(.045f,.64f,.035f),p.steel);
                Box(anchor,"仪表侧梁右",new Vector3(.36f,.42f,.318f),new Vector3(.045f,.64f,.035f),p.steel);
                Box(anchor,"操作区标记",new Vector3(.22f,.31f,.329f),new Vector3(.22f,.025f,.016f),p.amber);
                Label(anchor,"设备编号","PWR / 02",new Vector3(-.06f,.13f,.342f),.48f,.075f,p,White);
            }
            var socket=all.FirstOrDefault(i=>i.stableId=="experiment_bench");
            if(socket)
            {
                var anchor=Node(zone,"装置接口·辨识",socket.transform.position,socket.transform.rotation);
                Box(anchor,"接口左标",new Vector3(.48f,1.13f,.61f),new Vector3(.025f,.25f,.025f),p.amber);
                Box(anchor,"接口右标",new Vector3(.81f,1.13f,.61f),new Vector3(.025f,.25f,.025f),p.amber);
                Label(anchor,"接口编号","S-17",new Vector3(.645f,.94f,.635f),.27f,.075f,p,White);
            }
        }

        static void InstrumentTray(Transform parent, Interactable[] all, string id, string title, Vector3 local, Vector2 size, Palette p)
        {
            var target=all.FirstOrDefault(i=>i.stableId==id); if(!target)return;
            var frame=Node(parent,id+"·操作区",target.transform.TransformPoint(local),target.transform.rotation);
            // Open centre: the original tray, buttons, paper and contact destination remain visible.
            Box(frame,"左压边",new Vector3(-size.x*.5f,0,0),new Vector3(.022f,.012f,size.y),p.steel);
            Box(frame,"右压边",new Vector3(size.x*.5f,0,0),new Vector3(.022f,.012f,size.y),p.steel);
            Box(frame,"后压边",new Vector3(0,0,-size.y*.5f),new Vector3(size.x,.012f,.023f),p.graphite);
            Box(frame,"工作位标",new Vector3(-size.x*.32f,.008f,size.y*.5f),new Vector3(size.x*.22f,.012f,.023f),p.amber);
            // Etched location label, flat on the worktop beyond the central handling patch.
            var tag=Node(frame,"铭牌",new Vector3(size.x*.16f,.008f,size.y*.5f+.055f),Quaternion.Euler(-90,0,0));
            Box(tag,"底片",Vector3.zero,new Vector3(size.x*.53f,.074f,.006f),p.graphite);
            Label(tag,"编号",title,new Vector3(0,0,.005f),size.x*.48f,.052f,p,White);
        }

        static void RefineAuthoredLights(GameObject root, Report report)
        {
            foreach(var light in root.GetComponentsInChildren<Light>(true))
            {
                if(!light.name.Contains("顶光"))continue;
                // Preserve light type, transform, range, shadow choice and all runtime-controlled lamps.
                light.color = light.name.Contains("办公室") ? new Color(.88f,.93f,1f) : new Color(.80f,.91f,1f);
                Changed(light); report.lightsAdjusted++;
            }
        }

        static void WallBay(Transform parent,string name,Vector3 position,Vector3 outward,float width,float height,Palette p)
        {
            var bay=Node(parent,name,position,Quaternion.LookRotation(outward,Vector3.up));
            Box(bay,"墙板",Vector3.zero,new Vector3(width,height,.048f),p.ceramic);
            Box(bay,"上压梁",new Vector3(0,height*.5f,.034f),new Vector3(width,.045f,.052f),p.steel);
            Box(bay,"下检修边",new Vector3(0,-height*.5f,.034f),new Vector3(width,.11f,.052f),p.graphite);
            Box(bay,"左分缝",new Vector3(-width*.5f,0,.030f),new Vector3(.024f,height,.016f),p.graphite);
            Box(bay,"右分缝",new Vector3(width*.5f,0,.030f),new Vector3(.024f,height,.016f),p.graphite);
            if(width>2f)
                Box(bay,"工艺分缝",new Vector3(width*.24f,0,.026f),new Vector3(.014f,height-.13f,.008f),p.steel);
        }

        static void PanelLabel(Transform parent,string name,Vector3 position,Vector3 outward,string title,float width,float height,Palette p)
        {
            var plate=Node(parent,name,position,Quaternion.LookRotation(outward,Vector3.up));
            Box(plate,"信息玻璃",Vector3.zero,new Vector3(width+.12f,height+.10f,.018f),p.glass);
            Box(plate,"识别端",new Vector3(-width*.5f-.03f,0,.014f),new Vector3(.022f,height+.02f,.012f),p.cyan);
            Label(plate,"编号",title,new Vector3(.015f,0,.013f),width,height,p,White);
        }

        static void CableRun(Transform parent,string name,Vector3 position,float width,Palette p)
        {
            var run=Node(parent,name,position,Quaternion.identity);
            Box(run,"服务外壳",Vector3.zero,new Vector3(width,.13f,.14f),p.graphite);
            Box(run,"拉丝盖板",new Vector3(0,-.01f,-.077f),new Vector3(width-.10f,.063f,.016f),p.steel);
            foreach(int side in new[]{-1,1})
                Box(run,"端部固定"+side,new Vector3(side*(width*.5f-.09f),0,0),new Vector3(.13f,.18f,.19f),p.ceramic);
        }

        static void CeilingFixture(Transform parent,string name,Vector3 position,float length,Palette p)
        {
            var fixture=Node(parent,name,position,Quaternion.identity);
            Box(fixture,"嵌入灯壳",Vector3.zero,new Vector3(length,.12f,.21f),p.graphite);
            Box(fixture,"乳白透光片",new Vector3(0,-.066f,0),new Vector3(length-.18f,.016f,.145f),p.white);
        }

        static void Portal(Transform parent,string id,Vector3 position,Vector3 outward,Palette p)
        {
            var port=Node(parent,id+"·门楣",position,Quaternion.LookRotation(outward,Vector3.up));
            Box(port,"门楣壳",Vector3.zero,new Vector3(1.48f,.115f,.085f),p.graphite);
            Box(port,"门位标",new Vector3(-.48f,0,.048f),new Vector3(.26f,.026f,.013f),p.amber);
            Label(port,"分区号",id,new Vector3(.39f,0,.050f),.36f,.074f,p,White);
        }

        static Transform Node(Transform parent,string name,Vector3 position,Quaternion rotation)
        {
            var found=parent.Find(name);
            if(!found){var go=new GameObject(name);found=go.transform;found.SetParent(parent,false);}
            found.localPosition=position; found.localRotation=rotation; found.localScale=Vector3.one;
            Changed(found); return found;
        }
        static void Box(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
        {
            var node=parent.Find(name);
            if(!node)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;node=go.transform;node.SetParent(parent,false);
                var collider=go.GetComponent<Collider>();if(collider)UnityEngine.Object.DestroyImmediate(collider);
            }
            node.localPosition=position;node.localRotation=Quaternion.identity;node.localScale=scale;
            var renderer=node.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;
            GameObjectUtility.SetStaticEditorFlags(node.gameObject,StaticEditorFlags.BatchingStatic);
            Changed(node);Changed(renderer);Changed(node.gameObject);
        }
        static void Label(Transform parent,string name,string content,Vector3 position,float width,float height,Palette p,Color color)
        {
            var node=Node(parent,name,position,Quaternion.Euler(0,180,0));
            var label=node.GetComponent<TextMesh>();if(!label)label=node.gameObject.AddComponent<TextMesh>();
            label.text=content;label.font=p.font;label.fontSize=96;label.fontStyle=FontStyle.Normal;
            label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.richText=false;
            label.color=color;label.characterSize=.05f;label.lineSpacing=1;
            p.font.RequestCharactersInTexture(content,96,FontStyle.Normal);
            var renderer=label.GetComponent<MeshRenderer>();renderer.sharedMaterial=p.text;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            var bounds=renderer.localBounds.size;
            if(bounds.x>.0001f&&bounds.y>.0001f)label.characterSize*=Mathf.Min(1,Mathf.Min(width/bounds.x,height/bounds.y));
            Changed(label);Changed(renderer);
        }
        static Material Material(string name,Color color,float metallic,float smoothness,Color? emission=null,string template=null)
        {
            string path=MaterialFolder+"/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material)
            {
                var source=string.IsNullOrEmpty(template)?null:AssetDatabase.LoadAssetAtPath<Material>(template);
                material=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.name=name;AssetDatabase.CreateAsset(material,path);
            }
            material.SetColor("_BaseColor",color);material.SetFloat("_Metallic",metallic);material.SetFloat("_Smoothness",smoothness);
            if(emission.HasValue){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",emission.Value);}
            else{material.DisableKeyword("_EMISSION");material.SetColor("_EmissionColor",Color.black);}
            EditorUtility.SetDirty(material);return material;
        }
        static string AnchorSnapshot(GameObject root)
        {
            return string.Join("|",root.GetComponentsInChildren<Interactable>(true).OrderBy(i=>i.stableId).Select(i=>i.stableId+":"+Pose(i.transform)+":"+Pose(i.focus)+":"+Pose(i.standPoint)+":"+Pose(i.contactPoint)+":"+i.reach.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
        }
        static string Pose(Transform t)
        {
            return t?t.position.ToString("F6")+t.rotation.ToString("F6"):"none";
        }
        static void Changed(UnityEngine.Object value)
        {
            EditorUtility.SetDirty(value);
            if(PrefabUtility.IsPartOfPrefabInstance(value))PrefabUtility.RecordPrefabInstancePropertyModifications(value);
        }
        static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path))return;
            string parent=Path.GetDirectoryName(path).Replace('\\','/');
            EnsureFolder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
        }
    }
}
