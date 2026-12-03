using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;
using SecondPerson.UnityRuntime;

namespace SecondPerson.EditorTools
{
    public static class LaboratoryBuilder
    {
        public const string Base = "Assets/SecondPerson/";
        public const string ScenePath = Base + "Scenes/Laboratory.unity";
        static Transform root;
        static Font font;
        static readonly List<Interactable> interactions = new List<Interactable>();
        static Material wall, floor, dark, metal, warm, cyan, glass;

        [MenuItem("第二人称/打开或创建实验室代表场景")]
        public static void Build()
        {
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                Debug.Log("已打开现有场景；未改写任何人工修改。需要重建请先另存场景。");
                return;
            }
            string[] required = { "LabApparatus", "CalibrationStation", "SensorS17", "Workbench", "TaskLamp", "PowerCabinet", "SampleCabinet", "ReturnContainer", "LinZhiyuan", "Assistant" };
            foreach (string model in required)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(Base + "Art/Models/" + model + ".fbx") == null)
                    throw new InvalidOperationException("等待真实模型导入：" + model + ".fbx。不会生成胶囊人物或方块设备替代。");
            Directory.CreateDirectory(Base + "Generated/Materials");
            Directory.CreateDirectory(Base + "Generated/Animation");
            Directory.CreateDirectory(Base + "Generated/Meshes");
            Directory.CreateDirectory(Base + "Prefabs");
            Directory.CreateDirectory(Base + "Scenes");
            AssetDatabase.Refresh();
            ConfigureProject();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            root = new GameObject("第一章 · 签字 / 材料研究室").transform;
            font = AssetDatabase.LoadAssetAtPath<Font>(Base + "Common/Fonts/SecondPersonSansSC-Regular.ttf");
            if (!font) throw new InvalidOperationException("缺少中文字体。");
            interactions.Clear();
            wall = Mat("Powdered plaster", new Color(.55f, .61f, .61f), 0, .23f);
            floor = Mat("Epoxy terrazzo", new Color(.23f, .28f, .29f), 0, .3f);
            dark = Mat("Graphite polymer", new Color(.045f, .064f, .073f), 0, .25f);
            metal = Mat("Anodized aluminium", new Color(.32f, .4f, .43f), .8f, .5f);
            warm = Mat("Oiled ash wood", new Color(.36f, .24f, .15f), 0, .24f);
            cyan = Mat("Status light", new Color(.16f, .52f, .53f), .1f, .35f, new Color(.13f, .65f, .66f));
            glass = Mat("Window glass", new Color(.34f, .53f, .55f, .15f), 0, .85f);
            Transparent(glass);
            var visual = root.gameObject.AddComponent<LabVisualState>();
            Architecture(visual);

            GameObject apparatus = Model("LabApparatus", new Vector3(0, 0, 1.9f), 180);
            Collider(apparatus, new Vector3(0, .78f, 0), new Vector3(2.4f, 1.56f, 1.28f));
            var socket = Hotspot(apparatus, "experiment_bench", "相干态测试装置", InteractionKind.Socket,
                "三周前，另一组样本已经给出与预测一致的结果。今天的追加测试，只回答本轮配置能够覆盖的问题。", new Vector3(.64f, 1.14f, .57f), new Vector3(.64f, 0, 1.25f));
            socket.contactPoint = NamedOrPoint(apparatus.transform, "SensorSocket", new Vector3(.64f, 1.14f, .57f));
            visual.sensorInSocket = Model("SensorS17", Vector3.zero, 0, socket.contactPoint);
            visual.sensorInSocket.transform.localPosition = Vector3.zero;
            visual.sensorInSocket.transform.localRotation = Quaternion.identity;
            visual.sensorInSocket.SetActive(false);

            GameObject calibration = Model("CalibrationStation", new Vector3(-2.6f, 0, -.15f), 90);
            Collider(calibration, new Vector3(0, .55f, 0), new Vector3(1.3f, 1.1f, .7f));
            var calibrate = Hotspot(calibration, "calibration_station", "校准台与维护记录", InteractionKind.Calibration,
                "参考输入为 0.00；上一次维护留下的读数是 +0.02。标签保留了测量者、日期和仪器编号。", new Vector3(0, 1f, .18f), new Vector3(0, 0, .9f));
            calibrate.inspectModel = calibration.transform;
            visual.calibrationDisplay = Sign("校准读数", "REFERENCE 0.00\nREADING +0.02", new Vector3(-2.21f, 1.25f, -.15f), new Vector3(0, -90, 0), .032f, Color.cyan);

            GameObject rack = Model("Workbench", new Vector3(-2.6f, 0, 2.25f), 90);
            Collider(rack, new Vector3(0, .40f, 0), new Vector3(1.8f, .80f, .78f));
            var sensorAnchor = Point(rack.transform, "SensorCradle", new Vector3(.45f, .8f, .1f));
            visual.sensorOnRack = Model("SensorS17", Vector3.zero, 0, sensorAnchor);
            visual.sensorOnRack.transform.localPosition = Vector3.zero;
            var sensor = Hotspot(rack, "sensor_rack", "S-17 传感器架", InteractionKind.Sensor,
                "编号 S-17。归位轮廓旁留着一条手写便笺：‘校准后再锁入接口。未校准则写明误差。’", new Vector3(.45f, .9f, .1f), new Vector3(.45f, 0, .75f));
            sensor.inspectModel = visual.sensorOnRack.transform;
            sensor.contactPoint = Point(sensorAnchor, "Grip", new Vector3(0, .1f, 0));

            GameObject desk = Model("Workbench", new Vector3(2.5f, 0, -.8f), -90);
            Collider(desk, new Vector3(0, .40f, 0), new Vector3(1.8f, .80f, .78f));
            LaboratoryGeometryRepair.HideBakedNotes(desk.transform);
            var paper = Hotspot(desk, "handwritten_derivation", "手写推导", InteractionKind.Observe,
                "四百页、六十页、十二页解释被逐次保存。最上面的纸属于林致远自己：第三行漏了一个负号，第四行因此无法成立。\n\n把这一行改对，仍不能说明整个推导为什么必须如此组合。", new Vector3(0, .9f, .15f), new Vector3(0, 0, 1f));
            GameObject original = Paper(desk.transform, false);
            GameObject corrected = Paper(desk.transform, true);
            visual.originalPage = original; visual.correctedPage = corrected;
            corrected.SetActive(false);
            paper.inspectModel = original.transform;
            GameObject lamp = Model("TaskLamp", Vector3.zero, 0, desk.transform);
            lamp.transform.localPosition = new Vector3(.5f, .8f, -.22f);
            LightAt("桌灯光源", new Vector3(2.5f, 1.6f, -1.2f), new Color(1, .77f, .48f), 1.8f, 2.1f, LightType.Point, false);

            GameObject power = Model("PowerCabinet", new Vector3(2.8f, 0, 2.65f), 180);
            Collider(power, new Vector3(0,.38f,0), new Vector3(.8f,.76f,.6f));
            Hotspot(power, "backup_power", "备用电源", InteractionKind.Power, "独立电源保留本轮测试的供电记录。接通后，仪表与状态灯应同时响应。", new Vector3(.22f, .65f, .34f), new Vector3(0, 0, 1f));
            visual.statusLens = Box("供电指示灯", new Vector3(2.6f, .63f, 2.31f), new Vector3(.07f, .04f, .02f), dark, false).GetComponent<Renderer>();
            visual.statusLight = LightAt("仪器状态光", new Vector3(0, 1.3f, 1f), new Color(.32f, .73f, .79f), .4f, 1.8f, LightType.Point, false);
            visual.statusLight.enabled = false;
            visual.idleMaterial = dark; visual.poweredMaterial = cyan;
            visual.deviceDisplay = Sign("装置状态", "STANDBY\n等待供电", new Vector3(-.75f, 1.5f, 1.23f), Vector3.zero, .035f, new Color(.6f, .86f, .87f));

            var sample = Model("SampleCabinet", new Vector3(-3.66f, 0, .8f), 90);
            Collider(sample,new Vector3(0,1.08f,0),new Vector3(1.2f,2.16f,.48f));
            Hotspot(sample, "sample_cabinet", "样本柜与批次边界", InteractionKind.Observe, "标签按批次和适用温区编排。空白格保留给尚未测量的条件，不能因为表格整齐就把它们视作已知。", new Vector3(0, 1.08f, .3f), new Vector3(0, 0, 1));
            var recycle = Model("ReturnContainer", new Vector3(-2.6f, 0, -2.25f), 0);
            Collider(recycle,new Vector3(0,.215f,0),new Vector3(.4f,.43f,.34f));
            Hotspot(recycle, "recycling_bin", "维护标签回收盒", InteractionKind.Recycle, "弃置的是空封装，维护标签仍能读到：S-17，零点 +0.02。它是校准记录的另一份来源。查看不会销毁任何东西。", new Vector3(0, .33f, 0), new Vector3(.8f, 0, 0));

            GameObject playerObject = new GameObject("林致远"); playerObject.transform.SetParent(root); playerObject.transform.position = new Vector3(1.15f, .05f, -1.4f);
            var cc = playerObject.AddComponent<CharacterController>();
            cc.height = 1.70f; cc.radius = .25f; cc.center = new Vector3(0, .86f, 0); cc.stepOffset = .18f; cc.skinWidth = .035f; cc.slopeLimit = 42;
            var playerModel = Model("LinZhiyuan", Vector3.zero, 0, playerObject.transform);
            playerModel.transform.localPosition = Vector3.zero;
            var motor = playerObject.AddComponent<PlayerMotor>(); motor.visual = playerModel.transform;
            motor.walkSpeed = 1.4f;
            motor.animator = SetupCharacter(playerModel, "LinZhiyuan");
            var contact = playerModel.AddComponent<ContactAnimation>();
            Layer(playerObject, 8);
            GameObject assistant = Model("Assistant", new Vector3(.8f, 0, -.1f), 200);
            var npcAnimator = SetupCharacter(assistant, "Assistant"); Layer(assistant, 8);
            var npc = Hotspot(assistant, "participants", "和陈岚交流", InteractionKind.Assistant, "研究助手陈岚在等待本轮测试。", new Vector3(0, 1.45f, 0), new Vector3(0, 0, .9f));
            var npcCollider = assistant.AddComponent<CharacterController>(); npcCollider.center = Vector3.up * .86f; npcCollider.height = 1.7f; npcCollider.radius = .25f; npcCollider.stepOffset = .15f; npcCollider.skinWidth = .035f;

            var vcamObject = new GameObject("探索与对话机位"); vcamObject.transform.SetParent(root);
            var orbit = vcamObject.AddComponent<OrbitCamera>(); orbit.player = playerObject.transform;
            var vcam = vcamObject.AddComponent<CinemachineCamera>(); vcam.Lens.FieldOfView = 48f; vcam.Lens.NearClipPlane = .06f; vcam.Lens.FarClipPlane = 70;
            var cameraObject = new GameObject("Main Camera"); cameraObject.transform.SetParent(root); cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>(); camera.nearClipPlane = .06f; camera.farClipPlane = 70; camera.cullingMask = ~(1 << 10);
            cameraObject.AddComponent<AudioListener>();
            var brain = cameraObject.AddComponent<CinemachineBrain>(); brain.DefaultBlend.Time = .35f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var view = LaboratoryUI.Build(root, font);
            var audio = root.gameObject.AddComponent<RoomAudio>();
            audio.effects = root.gameObject.AddComponent<AudioSource>(); audio.effects.playOnAwake = false;
            audio.ambience = root.gameObject.AddComponent<AudioSource>(); audio.ambience.clip = Clip("RoomTone"); audio.ambience.loop = true; audio.ambience.playOnAwake = true; audio.ambience.volume = .6f;
            audio.footstep = Clip("Footstep"); audio.paper = Clip("Paper"); audio.confirm = Clip("Confirm"); audio.equipment = Clip("Equipment"); audio.door = Clip("Door");
            var inspect = Inspection(root, view);
            var session = root.gameObject.AddComponent<LabSession>();
            session.player = motor; session.orbit = orbit; session.outputCamera = camera; session.view = view; session.inspection = inspect;
            session.visuals = visual; session.sound = audio; session.assistant = assistant.transform; session.contact = contact; session.spawnPoint = playerObject.transform.position;
            session.objects = interactions.ToArray(); session.input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Base + "Input/ChapterControls.inputactions");
            var npcWalk = assistant.AddComponent<AssistantWalk>(); npcWalk.session = session; npcWalk.player = playerObject.transform; npcWalk.animator = npcAnimator;
            npcWalk.waypoints = new[] { new Vector3(1.65f,0,.85f), new Vector3(.8f,0,-.1f) };
            if (!session.input) throw new InvalidOperationException("输入配置未导入。");
            visual.Apply(new GameState());
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.39f, .45f, .48f);
            RenderSettings.ambientEquatorColor = new Color(.24f, .28f, .29f);
            RenderSettings.ambientGroundColor = new Color(.13f, .14f, .15f);
            RenderSettings.fog = false;
            var volumeObject = new GameObject("克制色调"); volumeObject.transform.SetParent(root);
            var volume = volumeObject.AddComponent<Volume>(); volume.isGlobal = true;
            string profilePath = Base + "Generated/LaboratoryVolume.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
                var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES); AssetDatabase.AddObjectToAsset(tone, profile);
                var color = profile.Add<ColorAdjustments>(true); color.postExposure.Override(.2f); color.saturation.Override(-8); AssetDatabase.AddObjectToAsset(color, profile);
            }
            volume.sharedProfile = profile;
            LaboratoryWorldUiPolish.Apply(root.gameObject);
            PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, Base + "Prefabs/LaboratorySlice.prefab", InteractionMode.AutomatedAction);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("场景保存失败。");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            File.WriteAllText("Evidence/editor-scene-built.txt", DateTime.UtcNow.ToString("O") + "\n" + ScenePath + "\n" + interactions.Count + " bound interactions\n");
            Debug.Log("实验室 Scene / Prefab 已保存。尚需实际 Play Mode 操作与美术验收；本消息不代表通过。");
        }

        static void ConfigureProject()
        {
            PlayerSettings.companyName = "Second Person";
            PlayerSettings.productName = "第二人称 · 签字";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            var serializedSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var activeInput = serializedSettings.FindProperty("activeInputHandler");
            if (activeInput != null) { activeInput.intValue = 1; serializedSettings.ApplyModifiedPropertiesWithoutUndo(); }
            string assetPath = Base + "Generated/LaboratoryURP.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (!pipeline)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, Base + "Generated/LaboratoryRenderer.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.msaaSampleCount = 4; pipeline.renderScale = 1; pipeline.shadowDistance = 25;
                pipeline.supportsCameraDepthTexture = true; pipeline.supportsCameraOpaqueTexture = true;
                AssetDatabase.CreateAsset(pipeline, assetPath);
            }
            var shadowSettings = new SerializedObject(pipeline);
            shadowSettings.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            shadowSettings.FindProperty("m_SoftShadowsSupported").boolValue = true;
            shadowSettings.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline; QualitySettings.renderPipeline = pipeline;
        }

        static void Architecture(LabVisualState visual)
        {
            Box("实验室地面", new Vector3(0, -.12f, 0), new Vector3(8.2f, .24f, 7.2f), floor, true);
            Box("走廊地面", new Vector3(0, -.12f, -5.05f), new Vector3(8.2f, .24f, 3.1f), floor, true);
            Box("后墙", new Vector3(0, 1.6f, 3.6f), new Vector3(8.2f, 3.2f, .2f), wall, true);
            Box("西墙", new Vector3(-4.1f, 1.6f, -1.5f), new Vector3(.2f, 3.2f, 10.2f), wall, true);
            Box("东墙", new Vector3(4.1f, 1.6f, -1.5f), new Vector3(.2f, 3.2f, 10.2f), wall, true);
            Box("走廊外墙", new Vector3(0, 1.6f, -6.6f), new Vector3(8.2f, 3.2f, .2f), wall, true);
            Box("室内顶板", new Vector3(0, 3.25f, -1.5f), new Vector3(8.2f, .2f, 10.2f), wall, true);
            Box("门左侧墙体", new Vector3(-2.45f, 1.6f, -3.6f), new Vector3(3.1f, 3.2f, .2f), wall, true);
            Box("观察窗底墙", new Vector3(2.45f, .45f, -3.6f), new Vector3(3.1f, .9f, .2f), wall, true);
            Box("观察窗顶墙", new Vector3(2.45f, 2.8f, -3.6f), new Vector3(3.1f, .8f, .2f), wall, true);
            Box("门楣", new Vector3(0, 2.8f, -3.6f), new Vector3(1.8f, .8f, .22f), wall, true);
            for (int s = -1; s <= 1; s += 2) Box("门框", new Vector3(s * .9f, 1.2f, -3.58f), new Vector3(.08f, 2.4f, .3f), metal, true);
            Box("门框横梁", new Vector3(0, 2.4f, -3.58f), new Vector3(1.88f, .08f, .3f), metal, false);
            var door = Box("滑动门扇", new Vector3(0, 1.18f, -3.59f), new Vector3(1.72f, 2.34f, .12f), dark, true);
            visual.doorLeaf = door.transform; visual.closedPosition = door.transform.localPosition; visual.openPosition = visual.closedPosition + Vector3.right * 1.78f;
            visual.doorOpen = true; door.transform.localPosition = visual.openPosition;
            var access = new GameObject("门禁读卡器"); access.transform.SetParent(root); access.transform.position = new Vector3(-1.05f, 1.25f, -3.4f);
            Box("门禁面板", access.transform.position, new Vector3(.18f, .28f, .05f), dark, false);
            Hotspot(access, "access_gate", "实验室门禁", InteractionKind.Door, "研究人员通行。没有异常警报，日常门禁记录仍在归档。", Vector3.zero, new Vector3(0, -1.25f, .6f));
            var outsideAccess = new GameObject("走廊侧门禁读卡器"); outsideAccess.transform.SetParent(root); outsideAccess.transform.position = new Vector3(-1.05f,1.25f,-3.78f);
            Box("走廊门禁面板",outsideAccess.transform.position,new Vector3(.18f,.28f,.05f),dark,false);
            Hotspot(outsideAccess,"access_gate","实验室门禁",InteractionKind.Door,"研究人员通行。内外读卡器控制同一扇门。",Vector3.zero,new Vector3(0,-1.25f,-.6f));
            Box("夹胶观察窗", new Vector3(2.45f, 1.65f, -3.6f), new Vector3(3.02f, 1.48f, .05f), glass, true);
            for (int i = 0; i <= 3; i++) Box("观察窗竖框", new Vector3(.94f + i * 1.005f, 1.65f, -3.6f), new Vector3(.045f, 1.52f, .12f), metal, false);
            Box("观察窗上框", new Vector3(2.45f, 2.4f, -3.6f), new Vector3(3.1f, .045f, .12f), metal, false);
            Box("观察窗下框", new Vector3(2.45f, .9f, -3.6f), new Vector3(3.1f, .045f, .12f), metal, false);
            var window = new GameObject("窗侧实验摘要"); window.transform.SetParent(root); window.transform.position = new Vector3(2.6f, 1.3f, -3.76f);
            Hotspot(window, "observation_window", "观察窗旁的实验摘要", InteractionKind.Observe, "三周的实验曲线与预测相合。摘要的最后一行留着注释：‘结果一致，并不自动回答推导如何成立。’", Vector3.zero, new Vector3(0, -1.3f, -.8f));
            Sign("研究室门牌", "02   材料研究室\nMATERIALS LABORATORY", new Vector3(-2.5f, 1.7f, -3.75f), new Vector3(0, 180, 0), .045f, Color.white);
            var board = Box("项目公告板", new Vector3(0, 1.55f, -6.44f), new Vector3(2.6f, 1.25f, .08f), dark, false);
            Hotspot(board, "notice_board", "项目进展公告", InteractionKind.Observe, "会议安排仍在。团队已经完成原始测量，现在需要明确报告范围、委托关系和每个人承担的工作。", new Vector3(0, 0, .1f), new Vector3(0, -1.55f, .8f));
            visual.recordDisplay = Sign("项目进展", "签字前的记录\n准备会议材料", new Vector3(-1.05f, 1.85f, -6.38f), new Vector3(0, 180, 0), .05f, new Color(.73f, .86f, .83f));
            Sign("实验室编号", "L / 02\n相干材料 · 研究与复核", new Vector3(-1.4f, 2.4f, 3.47f), Vector3.zero, .055f, new Color(.2f, .3f, .32f));
            // Narrow seams, skirting and suspended luminaires establish a consistent architectural scale.
            for (int x = -3; x <= 3; x++) Box("地面分缝", new Vector3(x, .004f, -1.5f), new Vector3(.008f, .004f, 10f), dark, false);
            for (int z = -6; z <= 3; z++) Box("横向分缝", new Vector3(0, .004f, z), new Vector3(8, .004f, .008f), dark, false);
            for (int s = -1; s <= 1; s += 2) Box("金属踢脚", new Vector3(s * 3.98f, .07f, -1.5f), new Vector3(.04f, .14f, 10f), metal, false);
            for (int z = -4; z <= 2; z += 3)
            {
                Box("悬吊灯体", new Vector3(0, 2.95f, z), new Vector3(2.4f, .12f, .32f), metal, false);
                Box("漫射灯罩", new Vector3(0, 2.88f, z), new Vector3(2.3f, .025f, .26f), Mat("Diffuser", new Color(.8f, .86f, .85f), 0, .25f, new Color(1.25f, 1.35f, 1.35f)), false);
                Light l = LightAt("顶部工作照明", new Vector3(0, 2.78f, z), new Color(.79f, .89f, 1), 3.3f, 7, LightType.Spot, true);
                l.transform.rotation = Quaternion.Euler(90, 0, 0); l.spotAngle = 112;
            }
        }

        static GameObject Paper(Transform desk, bool corrected)
        {
            var paper = Box(corrected ? "已修正手稿" : "原始手稿", Vector3.zero, new Vector3(.3f, .003f, .42f), Mat("Archival paper", new Color(.78f, .72f, .57f), 0, .04f), false);
            paper.transform.SetParent(desk); paper.transform.localPosition = new Vector3(-.65f, .802f, .1f); paper.transform.localRotation = Quaternion.Euler(0, -9, 0);
            var text = Sign("笔记", corrected ? "第三行： −δ\n第四行：局部成立\n\n整体关系仍待理解" : "第三行：  δ\n第四行：?\n\n第 87 页，再算一次", Vector3.zero, Vector3.zero, .012f, new Color(.18f, .15f, .13f));
            text.transform.SetParent(paper.transform); text.transform.localPosition = new Vector3(-.13f, .004f, .17f); text.transform.localRotation = Quaternion.Euler(90, 0, 0);
            return paper;
        }

        static InspectionViewer Inspection(Transform parent, ChapterView view)
        {
            var obj = new GameObject("物件检查摄影台"); obj.transform.SetParent(parent);
            var viewer = obj.AddComponent<InspectionViewer>(); viewer.image = view.inspectionImage;
            viewer.pivot = Point(obj.transform, "物件原点", new Vector3(100, 100, 100));
            var camera = new GameObject("检查相机"); camera.transform.SetParent(obj.transform);
            viewer.inspectionCamera = camera.AddComponent<Camera>(); viewer.inspectionCamera.cullingMask = 1 << 10;
            viewer.inspectionCamera.clearFlags = CameraClearFlags.SolidColor; viewer.inspectionCamera.backgroundColor = new Color(.035f, .055f, .062f, 1);
            viewer.inspectionCamera.fieldOfView = 32; viewer.inspectionCamera.nearClipPlane = .02f;
            var light = LightAt("物件检查柔光", new Vector3(99, 102, 98), new Color(.9f, .94f, 1), 2.5f, 5, LightType.Point, false); light.cullingMask = 1 << 10;
            viewer.inspectionCamera.enabled = false;
            return viewer;
        }

        static Animator SetupCharacter(GameObject obj, string source)
        {
            var animator = obj.GetComponent<Animator>() ?? obj.AddComponent<Animator>();
            string path = Base + "Generated/Animation/" + source + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            var clips = new Dictionary<string,AnimationClip>();
            var all = AssetDatabase.LoadAllAssetsAtPath(Base + "Art/Models/" + source + ".fbx");
            string[] needed = { "Idle", "Walk", "Inspect", "Reach", "Terminal", "Turn", "Gesture" };
            foreach (var asset in all)
            {
                var clip = asset as AnimationClip;
                if (!clip || clip.name.StartsWith("__")) continue;
                foreach (string name in needed)
                    if (clip.name.IndexOf(name,StringComparison.OrdinalIgnoreCase) >= 0) clips[name] = clip;
            }
            foreach (string name in needed)
                if (!clips.ContainsKey(name)) throw new InvalidOperationException(source + " 缺少 " + name + " 动画。未创建空控制器。");
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);
                controller.AddParameter("Speed", AnimatorControllerParameterType.Float); controller.AddParameter("Turn", AnimatorControllerParameterType.Float);
                var machine = controller.layers[0].stateMachine;
                BlendTree blend;
                var state = controller.CreateBlendTreeInController("Locomotion", out blend);
                blend.blendParameter = "Speed"; blend.useAutomaticThresholds = false;
                foreach (string action in new[] { "Inspect", "Reach", "Terminal", "Turn", "Gesture" }) machine.AddState(action).motion = clips[action];
                blend.AddChild(clips["Idle"], 0); blend.AddChild(clips["Walk"], 1.4f); blend.AddChild(clips["Walk"], 2.1f);
                var children = blend.children; children[2].timeScale = 1.5f; blend.children = children;
                machine.defaultState = state;
                var layers = controller.layers; layers[0].iKPass = true; controller.layers = layers;
            }
            else
            {
                bool validLocomotion = false;
                if (controller.layers.Length > 0)
                    foreach (var child in controller.layers[0].stateMachine.states)
                        if (child.state.name == "Locomotion" && child.state.motion != null)
                        {
                            var tree = child.state.motion as BlendTree;
                            validLocomotion = tree == null || tree.children.Length >= 2;
                            if (tree != null) foreach (var motion in tree.children) validLocomotion &= motion.motion != null;
                        }
                if (!validLocomotion) throw new InvalidOperationException("现有角色控制器缺少有效 Locomotion。已保留原文件，请修复后再构建：" + path);
            }
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            return animator;
        }

        static GameObject Model(string name, Vector3 position, float yaw, Transform parent = null)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "Art/Models/" + name + ".fbx");
            if (!source) throw new InvalidOperationException("缺失模型 " + name);
            if (Vector3.Distance(source.transform.localScale, Vector3.one) > .001f || Quaternion.Angle(source.transform.localRotation, Quaternion.identity) > .01f)
                throw new InvalidOperationException("FBX 根变换必须先规范为单位缩放和零旋转，不能抹去单位或轴向转换：" + name);
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(source);
            obj.transform.SetParent(parent ? parent : root); obj.transform.localPosition = position; obj.transform.localRotation = Quaternion.Euler(0, yaw, 0); obj.transform.localScale = Vector3.one;
            return obj;
        }
        static Interactable Hotspot(GameObject obj, string id, string title, InteractionKind kind, string description, Vector3 focus, Vector3 stand)
        {
            var item = obj.AddComponent<Interactable>(); item.stableId = id; item.title = title; item.kind = kind; item.description = description;
            item.focus = Point(obj.transform, "观察位置", focus); item.contactPoint = item.focus; item.standPoint = Point(obj.transform, "操作站位", stand);
            interactions.Add(item); return item;
        }
        static Transform Point(Transform parent, string name, Vector3 local)
        { var p = new GameObject(name).transform; p.SetParent(parent); p.localPosition = local; p.localRotation = Quaternion.identity; return p; }
        static Transform NamedOrPoint(Transform parent, string name, Vector3 fallback)
        { foreach (Transform t in parent.GetComponentsInChildren<Transform>()) if (t.name == name) return t; return Point(parent, name, fallback); }
        static void Collider(GameObject obj, Vector3 center, Vector3 size)
        { var c = obj.AddComponent<BoxCollider>(); c.center = center; c.size = size; }
        static void Layer(GameObject obj, int layer)
        { foreach (Transform t in obj.GetComponentsInChildren<Transform>()) t.gameObject.layer = layer; }
        static GameObject Box(string name, Vector3 position, Vector3 size, Material material, bool collider)
        {
            GameObject obj = new GameObject(name); obj.transform.SetParent(root); obj.transform.position = position;
            var filter = obj.AddComponent<MeshFilter>(); filter.sharedMesh = ArchitecturalMesh.Get(size);
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider) obj.AddComponent<BoxCollider>().size = size;
            return obj;
        }
        static Material Mat(string name, Color color, float metallic, float smooth, Color emission = default(Color))
        {
            string path = Base + "Generated/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit shader 尚未完成导入。");
            m = new Material(shader); m.name = name;
            m.SetColor("_BaseColor", color); m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0) { m.SetColor("_EmissionColor", emission); m.EnableKeyword("_EMISSION"); }
            AssetDatabase.CreateAsset(m, path); return m;
        }
        static void Transparent(Material m)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
        }
        static Light LightAt(string name, Vector3 p, Color color, float intensity, float range, LightType type, bool shadows)
        {
            var obj = new GameObject(name); obj.transform.SetParent(root); obj.transform.position = p;
            var l = obj.AddComponent<Light>(); l.type = type; l.color = color; l.intensity = intensity; l.range = range; l.shadows = shadows ? LightShadows.Soft : LightShadows.None; l.cullingMask = ~(1 << 10); return l;
        }
        static TextMesh Sign(string name, string value, Vector3 p, Vector3 rotation, float scale, Color color)
        {
            var obj = new GameObject(name); obj.transform.SetParent(root); obj.transform.position = p; obj.transform.eulerAngles = rotation;
            var text = obj.AddComponent<TextMesh>(); text.text = value; text.font = font; text.fontSize = 64; text.characterSize = scale; text.color = color; text.anchor = TextAnchor.UpperLeft;
            obj.GetComponent<MeshRenderer>().sharedMaterial = font.material; return text;
        }
        static AudioClip Clip(string name) { return AssetDatabase.LoadAssetAtPath<AudioClip>(Base + "Common/Audio/" + name + ".wav"); }

        [MenuItem("第二人称/构建 Windows 验证包")]
        public static void BuildWindows()
        {
            ChapterDelivery.BuildWindows();
        }
    }
}


