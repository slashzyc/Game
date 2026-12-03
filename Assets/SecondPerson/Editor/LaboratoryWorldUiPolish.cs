using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using SecondPerson.UnityRuntime;

namespace SecondPerson.EditorTools
{
    /// <summary>Fits existing world text to real instrument surfaces. Safe to repeat on a saved prefab or scene root.</summary>
    public static class LaboratoryWorldUiPolish
    {
        static readonly Color Readout = new Color(.76f, .88f, .86f, 1);
        static readonly Color Secondary = new Color(.69f, .77f, .77f, 1);
        static readonly Color ScreenInk = new Color(.012f, .026f, .030f, 1);
        const string Base = "Assets/SecondPerson/";

        public static void Apply(GameObject root)
        {
            if (!root) throw new ArgumentNullException(nameof(root));
            var visual = root.GetComponentInChildren<LabVisualState>(true);
            if (!visual || !visual.deviceDisplay || !visual.calibrationDisplay || !visual.recordDisplay)
                throw new InvalidOperationException("世界文字需要现有 LabVisualState 的三个 TextMesh 引用。");
            var apparatus = FindInteraction(root, "experiment_bench");
            var calibration = FindInteraction(root, "calibration_station");
            var board = FindInteraction(root, "notice_board");
            var controllerScreen = FindRenderer(apparatus, "Controller_Display");
            var referenceScreen = FindRenderer(calibration, "ReferenceMeter_Display");
            var boardSurface = board.GetComponent<Renderer>();
            if (!boardSurface) throw new InvalidOperationException("项目公告板缺少真实面板网格。");

            PlaceScreen(visual.deviceDisplay, apparatus, controllerScreen, "Controller", .48f, .31f,
                new[] { "STANDBY\n等待供电", "S-17\n等待传感器", "READY\n准备测量" });
            PlaceScreen(visual.calibrationDisplay, calibration, referenceScreen, "ReferenceMeter", .26f, .17f,
                new[] { "REFERENCE 0.00\nREADING +0.02", "REFERENCE 0.00\nRESIDUAL 0.00" });

            Bounds boardBounds = InOwner(boardSurface, board);
            Place(visual.recordDisplay, board, new Vector3(boardBounds.center.x, boardBounds.center.y, boardBounds.max.z + .006f), Quaternion.Euler(0,180,0));
            Style(visual.recordDisplay, Readout, TextAlignment.Left);
            Fit(visual.recordDisplay, boardBounds.size.x * .80f, boardBounds.size.y * .69f, .025f,
                new[] { "签字前的记录\n999 份证据已归档\n999 次追加测试" });

            PolishManuscript(visual.originalPage);
            PolishManuscript(visual.correctedPage);

            // These are architectural labels, not player-facing HUD overlays.
            var roomSign = FindText(root, "实验室编号");
            if (roomSign)
            {
                Place(roomSign, root.transform, new Vector3(0,2.43f,3.47f), Quaternion.identity);
                Style(roomSign, Secondary, TextAlignment.Center);
                Fit(roomSign, 2.35f, .43f, .022f, new[] { roomSign.text });
            }
            var doorSign = FindText(root, "研究室门牌");
            if (doorSign)
            {
                Place(doorSign, root.transform, new Vector3(-2.45f,1.75f,-3.75f), Quaternion.identity);
                Style(doorSign, Readout, TextAlignment.Center);
                Fit(doorSign, 2.25f, .40f, .020f, new[] { doorSign.text });
            }
            Changed(visual);
        }

        static void PlaceScreen(TextMesh text, Transform owner, Renderer surface, string prefix, float expectedWidth, float expectedHeight, string[] states)
        {
            Bounds bounds = InOwner(surface, owner);
            if (Mathf.Abs(bounds.size.x - expectedWidth) > .02f || Mathf.Abs(bounds.size.y - expectedHeight) > .02f)
                throw new InvalidOperationException(prefix + " 屏幕导入尺寸不符合米制模型，先检查 FBX 尺度。");
            foreach (Transform node in owner.GetComponentsInChildren<Transform>(true))
                if (node.name == prefix + "_Label" || node.name == prefix + "_State" || node.name.StartsWith(prefix + "_Rule", StringComparison.Ordinal))
                {
                    if (node.gameObject.activeSelf) { node.gameObject.SetActive(false); Changed(node.gameObject); }
                }
            // The imported screen faces local +Z. TextMesh's readable face is -Z.
            Place(text, owner, new Vector3(bounds.center.x, bounds.center.y, bounds.max.z + .004f), Quaternion.Euler(0,180,0));
            Style(text, Readout, TextAlignment.Center);
            Fit(text, bounds.size.x * .86f, bounds.size.y * .68f, .012f, states);
            surface.sharedMaterial = ScreenMaterial(); Changed(surface);
        }

        static void PolishManuscript(GameObject page)
        {
            if (!page) throw new InvalidOperationException("动态手稿页面引用缺失。");
            var surface = page.GetComponent<Renderer>();
            var note = FindText(page, "笔记");
            if (!surface || !note) throw new InvalidOperationException(page.name + " 缺少纸面或笔记 TextMesh。");
            Bounds bounds = InOwner(surface, page.transform);
            float pageWidth = bounds.size.x * page.transform.TransformVector(Vector3.right).magnitude;
            float pageDepth = bounds.size.z * page.transform.TransformVector(Vector3.forward).magnitude;
            if (pageWidth < .20f || pageWidth > .40f || pageDepth < .32f || pageDepth > .52f)
                throw new InvalidOperationException(page.name + " 的纸面应为约 0.3 × 0.42m，先检查页面缩放。");
            bool wasActive = page.activeSelf;
            try
            {
                // Temporarily evaluate the inactive corrected page, then restore its switch.
                if (!wasActive) page.SetActive(true);
                Vector3 face = page.transform.TransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
                note.transform.SetPositionAndRotation(face + page.transform.up * .001f,
                    page.transform.rotation * Quaternion.Euler(90,0,0));
                // The legacy paper may be a scaled cube. Compensate AFTER rotating the
                // text plane: text Y maps onto paper Z, and text Z maps onto paper Y.
                // This retains the existing child relationship, so both state switches
                // and InspectionViewer's page clone continue to include the same text.
                Transform parent = note.transform.parent;
                Quaternion rotation = note.transform.localRotation;
                Vector3 axes = parent ? new Vector3(
                    parent.TransformVector(rotation * Vector3.right).magnitude,
                    parent.TransformVector(rotation * Vector3.up).magnitude,
                    parent.TransformVector(rotation * Vector3.forward).magnitude) : Vector3.one;
                if (Mathf.Min(axes.x,Mathf.Min(axes.y,axes.z)) < .00001f)
                    throw new InvalidOperationException(page.name + " 存在零缩放，无法保持手稿文字米制尺寸。");
                note.transform.localScale = new Vector3(1/axes.x,1/axes.y,1/axes.z);
                Style(note,new Color(.008f,.012f,.014f,1),TextAlignment.Left);
                Fit(note,pageWidth-.048f,pageDepth-.060f,.012f,new[] { note.text });
                Changed(note.transform);
            }
            finally { if (page.activeSelf != wasActive) page.SetActive(wasActive); }
        }

        static void Place(TextMesh text, Transform parent, Vector3 point, Quaternion rotation)
        {
            // Keep the existing prefab hierarchy and serialized references intact.
            text.transform.SetPositionAndRotation(parent.TransformPoint(point), parent.rotation * rotation);
            text.transform.localScale = Vector3.one;
            Changed(text.transform);
        }

        static void Style(TextMesh text, Color color, TextAlignment alignment)
        {
            if (!text.font) throw new InvalidOperationException("世界文字缺少中文字体：" + text.name);
            text.anchor = TextAnchor.MiddleCenter; text.alignment = alignment;
            text.fontSize = 96; text.fontStyle = FontStyle.Normal; text.lineSpacing = 1.16f;
            text.richText = false; text.color = color;
            var renderer = text.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = FontMaterial(text.font);
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off; renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Changed(text); Changed(renderer);
        }

        static void Fit(TextMesh text, float width, float height, float maximumSize, string[] states)
        {
            string original = text.text;
            var renderer = text.GetComponent<Renderer>();
            float fitted = maximumSize;
            foreach (string state in states)
            {
                text.characterSize = maximumSize; text.text = state;
                text.font.RequestCharactersInTexture(state, text.fontSize, text.fontStyle);
                Vector3 size = renderer.localBounds.size;
                if (size.x <= 0 || size.y <= 0) throw new InvalidOperationException("无法测量世界文字：" + text.name);
                fitted = Mathf.Min(fitted, maximumSize * Mathf.Min(width / size.x, height / size.y) * .96f);
            }
            text.text = original; text.characterSize = fitted;
            // Atlas requests can resize the dynamic texture; keep this dedicated material current.
            renderer.sharedMaterial.mainTexture = text.font.material.mainTexture;
            Changed(text); Changed(renderer.sharedMaterial);
        }

        static Material FontMaterial(Font font)
        {
            string path = Base + "Generated/Materials/WorldTextDepth-" + font.name + ".mat";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Base + "Common/Shaders/WorldTextDepth.shader");
            if (!shader) throw new InvalidOperationException("先导入 WorldTextDepth.shader，再应用世界文字布局。");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material,path); }
            material.shader = shader; material.mainTexture = font.material.mainTexture; material.color = Color.white;
            Changed(material); return material;
        }

        static Material ScreenMaterial()
        {
            string path = Base + "Generated/Materials/WorldReadoutScreen.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/Unlit.shader");
            if (!shader) throw new InvalidOperationException("URP Unlit 尚未导入。");
            if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material,path); }
            material.shader = shader; material.SetColor("_BaseColor", ScreenInk); material.SetFloat("_Cull", (float)CullMode.Back);
            Changed(material); return material;
        }

        static Bounds InOwner(Renderer renderer, Transform owner)
        {
            Bounds local = renderer.localBounds; Bounds result = default(Bounds); bool first = true;
            for (int i=0;i<8;i++)
            {
                Vector3 corner = local.center + Vector3.Scale(local.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                Vector3 point = owner.InverseTransformPoint(renderer.transform.TransformPoint(corner));
                if (first) { result = new Bounds(point,Vector3.zero); first=false; } else result.Encapsulate(point);
            }
            return result;
        }
        static Transform FindInteraction(GameObject root, string id)
        {
            foreach (var item in root.GetComponentsInChildren<Interactable>(true)) if (item.stableId == id) return item.transform;
            throw new InvalidOperationException("缺少交互对象：" + id);
        }
        static Renderer FindRenderer(Transform parent,string name)
        {
            foreach (var renderer in parent.GetComponentsInChildren<Renderer>(true)) if (renderer.name == name) return renderer;
            throw new InvalidOperationException("缺少屏幕网格：" + name);
        }
        static TextMesh FindText(GameObject root,string name)
        { foreach (var text in root.GetComponentsInChildren<TextMesh>(true)) if (text.name == name) return text; return null; }
        static void Changed(UnityEngine.Object target)
        {
            EditorUtility.SetDirty(target);
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }
}



