using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SecondPerson.UnityRuntime
{
    public enum InputPhase { Opening, Explore, Inspect, Dialogue, Experiment, Journal, Pause, Action, Title, Settings, Report, Ending }

    public sealed partial class LabSession : MonoBehaviour
    {
        public PlayerMotor player;
        public OrbitCamera orbit;
        public Camera outputCamera;
        public ChapterView view;
        public InspectionViewer inspection;
        public LabVisualState visuals;
        public RoomAudio sound;
        public InputActionAsset input;
        public Transform assistant;
        public ContactAnimation contact;
        public Interactable[] objects;
        public Vector3 spawnPoint = new Vector3(2, 0.05f, -1);
        public Vector3 safeMin = new Vector3(-3.7f, -0.15f, -6.1f);
        public Vector3 safeMax = new Vector3(3.7f, 0.3f, 3.2f);
        public InputPhase Phase { get; private set; }
        public ChapterModel Model { get; private set; }
        InputAction move, look, interact, journal, pause, fast;
        Interactable nearest;
        bool openingComplete;
        bool automaticContact;
        bool largeText;
        Coroutine action;
        TestRange range;
        SamplingPlan sampling = SamplingPlan.Repeated;
        int openingPage;
        InputPhase settingsReturnPhase;
        bool waitForNeutralInput;
        int ignoreLookUntilFrame;

        void Awake()
        {
            Model = new ChapterModel();
            move = input.FindAction("Explore/Move", true);
            look = input.FindAction("Explore/Look", true);
            interact = input.FindAction("Explore/Interact", true);
            journal = input.FindAction("Explore/Journal", true);
            pause = input.FindAction("Common/Pause", true);
            fast = input.FindAction("Explore/Fast", true);
            input.Enable();
            automaticContact = PlayerPrefs.GetInt("accessibility.contact", 0) == 1;
            largeText = PlayerPrefs.GetInt("accessibility.largeText", 0) == 1;
            view.SetLargeText(largeText);
            view.ResetInspection = inspection.ResetView;
            view.Clicked = delegate { sound.Play(sound.confirm); };
            SelectSpeaker("assistant");
            InitializeChapter();
            player.Footstep += sound.Step;
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 60;
            ApplyWorld();
            StartMenu();
        }

        void OnDestroy()
        {
            ReleaseChapter();
            CancelContact();
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (input) input.Disable();
            if (view) { view.ResetInspection = null; view.Clicked = null; }
            if (player && sound) player.Footstep -= sound.Step;
        }

        void Update()
        {
            if (Model == null) return;
            if (chapter && chapter.workbench && chapter.workbench.IsOpen)
            { player.Tick(Vector2.zero, orbit.yaw, false, false); return; }
            if (Phase == InputPhase.Ending)
            {
                if (Time.frameCount > ignoreUiShortcutsUntilFrame && pause.WasPressedThisFrame()) ShowEndingSummary();
                player.Tick(Vector2.zero, orbit.yaw, false, false); UpdateConversation(); return;
            }
            bool allowShortcuts = Time.frameCount > ignoreUiShortcutsUntilFrame;
            if (allowShortcuts && pause.WasPressedThisFrame())
            {
                if (Phase == InputPhase.Explore || Phase == InputPhase.Action) Pause();
                else if (Phase == InputPhase.Settings) BackFromSettings();
                else if (Phase != InputPhase.Action && Phase != InputPhase.Opening && Phase != InputPhase.Title) Resume();
            }
            else if (allowShortcuts && journal.WasPressedThisFrame())
            {
                if (Phase == InputPhase.Explore) OpenJournal();
                else if (Phase == InputPhase.Journal) Resume();
            }
            Vector2 moveValue = move.ReadValue<Vector2>();
            if (waitForNeutralInput && moveValue.sqrMagnitude < 0.001f && !interact.IsPressed() && !journal.IsPressed() && !pause.IsPressed()) waitForNeutralInput = false;
            bool exploring = Phase == InputPhase.Explore && !waitForNeutralInput;
            if (exploring && Time.frameCount > ignoreLookUntilFrame) orbit.Look(look.ReadValue<Vector2>());
            if (Phase != InputPhase.Action) player.Tick(moveValue, orbit.yaw, fast.IsPressed(), exploring);
            if (exploring)
            {
                nearest = FindNearest();
                view.SetPrompt(nearest ? nearest.title : "");
                if (nearest && interact.WasPressedThisFrame()) OpenObject(nearest);
            }
            view.SetResearchState(Model.State.TimeSlots, Model.State.Samples, Model.State.Evidence.Count, CurrentObjective());
            if(chapter) view.SetLocation(chapter.RoomAt(player.transform.position)?.displayName ?? "研究中心");
            UpdateConversation();
        }

        string CurrentObjective()
        {
            if (chapter) return ChapterObjective();
            GameState state = Model.State;
            if (state.Experiments.Count > 0) return "查看测量记录，继续核查材料";
            if (!state.Examined.Contains("calibration_station")) return "查看校准记录";
            if (state.SensorLocation == SensorPosition.Rack) return "取出 S-17 传感器";
            if (!state.Calibrated && !state.ErrorDisclosed) return "校准传感器，或记录误差";
            if (state.SensorLocation == SensorPosition.Carried) return "将 S-17 安装到接口";
            if (!state.PowerOn) return "接入备用电源";
            if (state.TimeSlots < 1 || state.Samples < 1) return "查看既有记录，与陈岚交流";
            return "选择测试范围与采样安排";
        }

        Interactable FindNearest()
        {
            Interactable found = null;
            float best = float.MaxValue;
            foreach (Interactable item in objects)
            {
                if (!item || !item.isActiveAndEnabled || !item.AvailableFrom(player.transform, outputCamera.transform)) continue;
                float score = (item.Focus - player.transform.position).sqrMagnitude;
                if (score < best) { best = score; found = item; }
            }
            return found;
        }

        void SetPhase(InputPhase phase)
        {
            InputPhase before = Phase;
            Phase = phase;
            view.SetPresentation(phase == InputPhase.Ending ? InputPhase.Dialogue : phase == InputPhase.Report ? InputPhase.Journal : phase);
            bool exploring = phase == InputPhase.Explore;
            Cursor.lockState = exploring ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !exploring;
            Time.timeScale = phase == InputPhase.Pause || (phase == InputPhase.Settings && settingsReturnPhase == InputPhase.Pause) ? 0 : 1;
            view.SetPrompt("");
            if (phase != InputPhase.Action)
                player.SetPose(phase == InputPhase.Inspect || phase == InputPhase.Journal ? "Inspect" : phase == InputPhase.Experiment ? "Terminal" : "Locomotion");
            SetConversationPose(before, phase);
        }

        void StartMenu()
        {
            CloseReportSilently();
            CancelContact();
            inspection.Close();
            SetPhase(InputPhase.Title);
            orbit.cinematic = true;
            orbit.cinematicPosition = new Vector3(3.3f, 1.9f, -3.3f);
            orbit.cinematicLookAt = new Vector3(0, 1.05f, 1.5f);
            StartTitleShot();
            view.Present("第一章 · 签字", "第二人称", "答案已经得到验证。\n签字的人，仍有需要说清楚的事。");
            bool hasCheckpoint = CheckpointStore.Exists;
            if (hasCheckpoint) view.Option("继续上次的记录", Load, style: ChoiceStyle.Primary);
            view.Option("开始新的记录", NewGame, style: hasCheckpoint ? ChoiceStyle.Secondary : ChoiceStyle.Primary);
            view.Option("操作与设置", Settings, style: ChoiceStyle.Secondary);
            view.Option("退出", delegate { Application.Quit(); }, style: ChoiceStyle.Quiet);
        }

        void NewGame()
        {
            CloseReportSilently();
            CancelContact();
            Model = new ChapterModel();
            ResetChapterWorkspace();
            openingComplete = false;
            openingPage = 0;
            player.Teleport(spawnPoint);
            if (player.visual) player.visual.rotation = Quaternion.identity;
            orbit.yaw = 15; orbit.pitch = 12;
            if (chapter && chapter.officeSpawn)
            {
                orbit.yaw = chapter.officeSpawn.eulerAngles.y;
                if (player.visual) player.visual.rotation = chapter.officeSpawn.rotation;
            }
            visuals.doorOpen = true;
            if (visuals.doorLeaf) visuals.doorLeaf.localPosition = visuals.openPosition;
            range = TestRange.Core; sampling = SamplingPlan.Repeated;
            ApplyWorld();
            Opening();
        }

        void Opening()
        {
            SetPhase(InputPhase.Opening);
            orbit.cinematic = true;
            orbit.cinematicPosition = new Vector3(3.1f, 1.65f, -0.3f);
            orbit.cinematicLookAt = new Vector3(1.2f, 1.2f, -1.2f);
            StartOpeningShot();
            string[] text = {
                "陈岚：结果已经核对过了。你还需要证明什么？\n\n林致远：第三个推导步骤。我还没弄明白。\n\n桌上的文件退回过一次，签名栏依然空着。",
                "陈岚：那我今天做的验证，算什么？\n\n林致远：算验证。它很重要。我只是不想把它写成我已经理解的东西。\n\n会议之前，还有六个研究时段。阅读和思考不消耗时段。",
                "系统：我可以继续解释，也可以只保留操作记录。\n\n林致远：先把校准记录调出来。\n\n检查校准记录，取得 S-17，然后决定如何准备追加测试。"
            };
            if (chapter)
            {
                text[0] = "办公室的通讯终端亮着。陈岚从实验室发来询问。\n\n" + text[0];
                text[2] = "系统：我可以继续解释，也可以只保留操作记录。\n\n林致远：先保留这份手稿。\n\n手稿就在办公室。走出门是中央走廊，实验室与控制室位于西侧；档案室保留原始来源，会议室等待你明确责任。";
            }
            view.Present("2041  /  合作第七十三天", "签字之前", text[openingPage]);
            view.Option(openingPage < 2 ? "继续" : "开始调查", delegate
            {
                if (++openingPage < text.Length) Opening(); else CompleteOpening();
            });
            view.Option("结束开场，开始调查", CompleteOpening, style: ChoiceStyle.Back);
        }

        void CompleteOpening()
        {
            if (!openingComplete)
            {
                openingComplete = true;
                Model.RecordOpening();
            }
            Resume();
            Save(false);
        }

        public void Resume()
        {
            CancelContact();
            inspection.Close();
            view.Hide();
            orbit.ResetView();
            SetPhase(InputPhase.Explore);
            waitForNeutralInput = true;
            ignoreLookUntilFrame = Time.frameCount + 3;
            ignoreUiShortcutsUntilFrame = Time.frameCount + 1;
        }

        void OpenObject(Interactable item)
        {
            nearest = item;
            inspection.Close();
            if (item.kind == InteractionKind.Assistant)
            { DialogueCharacter(item.stableId == "director" || item.stableId == "reviewer" ? item.stableId : "assistant"); return; }
            SetPhase(InputPhase.Inspect);
            sound.Play(item.kind == InteractionKind.Observe ? sound.paper : sound.confirm);
            ActionResult read = Array.IndexOf(ChapterCatalog.HotspotIds, item.stableId) >= 0
                && (chapter || item.kind != InteractionKind.Door)
                ? Model.Inspect(item.stableId)
                : new ActionResult(true, false, "门禁控制眼前的实验室滑门。当前开合状态会随检查点保存。");
            ApplyWorld();
            if (read.Success && read.Changed) Save(false);
            view.Present(item.kind == InteractionKind.Assistant ? "陈岚  /  研究助手" : "调查记录", item.title, item.description + (read.Success ? "\n\n" + read.Message : ""));
            if (item.stableId == "handwritten_derivation")
            {
                GameObject page = Model.State.MinusSignCorrected ? visuals.correctedPage : visuals.originalPage;
                if (page) inspection.Show(page.transform);
            }
            else if (item.kind != InteractionKind.Sensor || Model.State.SensorLocation == SensorPosition.Rack)
            {
                if (item.inspectModel) inspection.Show(item.inspectModel);
            }
            switch (item.kind)
            {
                case InteractionKind.Sensor:
                    if (Model.State.SensorLocation == SensorPosition.Rack)
                        view.Option("取出 S-17", delegate { BeginContact(item, Model.TakeSensor); });
                    break;
                case InteractionKind.Calibration:
                    view.Option("设置校准修正量", Calibration);
                    view.Option("记录误差，保留未校准状态", delegate { Result(Model.DiscloseError()); });
                    break;
                case InteractionKind.Socket:
                    view.Option("将 S-17 安装到接口", delegate { BeginContact(item, Model.InstallSensor); }, Model.State.SensorLocation == SensorPosition.Carried);
                    view.Option("打开实验配置", Experiment);
                    break;
                case InteractionKind.Experiment:
                    view.Option("打开实验配置", Experiment);
                    break;
                case InteractionKind.Power:
                    view.Option(Model.State.PowerOn ? "检查供电状态" : "接入备用电源", delegate { BeginContact(item, Model.EnablePower); });
                    break;
                case InteractionKind.Assistant:
                    Dialogue(); return;
                case InteractionKind.Door:
                    view.Option(visuals.doorOpen ? "关闭实验室门" : "打开实验室门", delegate
                    {
                        if (visuals.doorOpen && Mathf.Abs(player.transform.position.z + 3.5f) < 0.7f && Mathf.Abs(player.transform.position.x) < 1.2f)
                        { view.Notify("先离开门的移动范围。"); return; }
                        visuals.doorOpen = !visuals.doorOpen; sound.Play(sound.door); Save(false); Resume();
                    });
                    break;
            }
            if (item.stableId == "handwritten_derivation")
                view.Option("重新计算这一步，补回负号", delegate { Result(Model.CorrectMinusSign()); });
            AddChapterObjectChoices(item);
            view.Option("返回", Resume, style: ChoiceStyle.Back);
        }

        void Result(ActionResult result)
        {
            ApplyWorld();
            inspection.Close();
            orbit.ResetView();
            SetPhase(InputPhase.Inspect);
            view.Present(result.Success ? "记录已更新" : "还需要一步", nearest ? nearest.title : "研究记录", result.Message);
            view.Option("返回调查", Resume, style: ChoiceStyle.Back);
            if (result.Success && result.Changed) Save(false);
        }

        void Calibration()
        {
            SetPhase(InputPhase.Experiment);
            inspection.Close();
            view.Present("S-17  /  校准", "抵消已知偏差", "参考值  0.00    当前读数  +0.02\n\n" + ChapterCatalog.ModeGuidance(Model.State.Collaboration) + "\n\n这只是在校正仪器，不是证明材料理论。确认成功的校准消耗 1 个研究时段；重复确认不扣费。");
            view.Option("协作方式：" + ChapterCatalog.ModeTitle(Model.State.Collaboration), delegate { Collaboration(Calibration); });
            if (Model.State.Collaboration == AiMode.Delegate)
                view.Option("确认委托：施加 −0.02 修正", delegate { Result(Model.Calibrate(AiMode.Delegate, -2)); });
            else
            {
                view.Option("修正量 −0.02", delegate { Result(Model.Calibrate(Model.State.Collaboration, -2)); });
                view.Option("修正量 +0.02", delegate { Result(Model.Calibrate(Model.State.Collaboration, 2)); });
                view.Option("修正量 0.00", delegate { Result(Model.Calibrate(Model.State.Collaboration, 0)); });
            }
            if (Model.State.Calibrated)
                view.Option("亲自复核：为什么使用负修正量？", ReviewCalibration);
            view.Option("返回", Resume, style: ChoiceStyle.Back);
        }

        void ReviewCalibration()
        {
            view.Present("操作复核", "正偏差与负修正", "参考输入为零，仪表却读出 +0.02。下列哪一项能够说明校正关系？\n\n完成这次复核消耗 1 个研究时段。它不代表理解完整理论。");
            view.Option("读数 + 修正量 = 参考值，所以修正量为 −0.02", delegate { Result(Model.ReviewOperation("calibration", 1)); });
            view.Option("系统建议这样做，因此无需知道关系", delegate { Result(Model.ReviewOperation("calibration", 0)); });
            view.Option("返回", Calibration, style: ChoiceStyle.Back);
        }

        void Collaboration(Action back)
        {
            view.Present("协作安排", "决定如何合作", "委托、解释、提示和独立操作都会留下各自记录。委托后可以复核；独立尝试仍需证据。\n\n无障碍操作设置不改变这些记录。");
            for (int i = 0; i < 4; i++)
            {
                AiMode mode = (AiMode)i;
                view.Option(ChapterCatalog.ModeTitle(mode), delegate { ActionResult choice = Model.SetCollaboration(mode); if (choice.Changed) Save(false); back(); });
            }
            view.Option("返回", back, style: ChoiceStyle.Back);
        }

        void Experiment()
        {
            SetPhase(InputPhase.Experiment);
            inspection.Close();
            int cost = ChapterModel.ExperimentTimeCost(range, sampling);
            int sampleCost = ChapterModel.ExperimentSampleCost(range, sampling);
            view.Present("追加验证  /  游戏内简化模型", "限定这次测量", "测试范围与采样安排共同决定证据覆盖和不确定性。相同配置与仪器状态产生相同读数。\n\n范围：" + (range == TestRange.Core ? "核心区间 292—302 K" : "扩展区间 286—308 K") + "\n采样：" + (sampling == SamplingPlan.Single ? "单次扫描" : "重复扫描（3次）") + "\n\n确认后使用 " + cost + " 个时段、" + sampleCost + " 份样本。\n目前剩余 " + Model.State.TimeSlots + " 个时段、" + Model.State.Samples + " 份样本。\n\n" + (Model.State.PowerOn ? "供电已接入。" : "尚未接入备用电源。") + (Model.State.SensorLocation == SensorPosition.Installed ? "S-17 已安装。" : "S-17 尚未安装。"));
            view.ReplaceBody(view.body.text + "\n\n" + ExperimentGuidance());
            view.Option("切换测试范围", delegate { range = range == TestRange.Core ? TestRange.Extended : TestRange.Core; Experiment(); });
            view.Option("切换采样安排", delegate { sampling = sampling == SamplingPlan.Single ? SamplingPlan.Repeated : SamplingPlan.Single; Experiment(); });
            view.Option("协作方式：" + ChapterCatalog.ModeTitle(Model.State.Collaboration), delegate { Collaboration(Experiment); });
            // A stable request token is captured by this rendered confirmation. A double click cannot spend twice.
            string request = Guid.NewGuid().ToString("N");
            view.Option("确认配置并运行", delegate
            {
                ActionResult result = Model.RunExperiment(range, sampling, Model.State.Collaboration, request);
                if (result.Success && result.Changed) sound.Play(sound.equipment);
                Result(result);
            });
            view.Option("返回", Resume, style: ChoiceStyle.Back);
        }

        void Dialogue() { DialogueCharacter("assistant"); }

        void OpenJournal()
        {
            SetPhase(InputPhase.Journal);
            inspection.Close();
            StringBuilder b = new StringBuilder("取得传感器 → 校准或披露误差 → 安装 → 供电 → 选择配置 → 追加测试\n阅读、查看记录和思考不消耗研究时段。\n\n");
            foreach (string id in Model.State.Evidence)
            {
                EvidenceCard card = ChapterCatalog.FindEvidence(id);
                if (card != null) b.Append(card.Kind).Append(" / ").Append(card.Title).Append("\n").Append(Model.EvidenceText(id)).Append("\n\n");
            }
            if (Model.State.Evidence.Count == 0) b.Append("还没有归档材料。从校准记录开始。\n\n");
            b.Append("本轮行动\n");
            foreach (var e in Model.State.Events) if (e.Action != "inspect" && e.Action != "draft") b.Append("· ").Append(e.Description).Append("\n");
            view.Present("调查日志", "知道什么，做过什么", b.ToString());
            if (chapter) view.Option("整理报告与证据", delegate { OpenReport(false, false, null); });
            if (Model.State.Outcome != ChapterOutcome.None) view.Option("查看本次分支回顾", ShowEndingSummary);
            view.Option("协作方式", delegate { Collaboration(OpenJournal); }, Model.State.Outcome == ChapterOutcome.None);
            view.Option("保存检查点", delegate { Save(true); });
            view.Option("返回", Resume, style: ChoiceStyle.Back);
        }

        void Pause()
        {
            if (Model.State.Outcome != ChapterOutcome.None) { CancelContact(); ShowEndingSummary(); return; }
            CancelContact();
            inspection.Close();
            SetPhase(InputPhase.Pause);
            view.Present("暂停", "签字之前", "WASD 移动  ·  鼠标视角  ·  Shift 快走\nE 交互  ·  Tab 日志  ·  Esc 返回或暂停\n\n查看模型时在模型区域拖动旋转，滚轮缩放。");
            view.Option("继续", Resume);
            view.Option("保存检查点", delegate { Save(true); });
            if (CheckpointStore.Exists) view.Option("读取检查点", Load);
            view.Option("操作与设置", Settings);
            view.Option("返回标题", StartMenu, style: ChoiceStyle.Back);
        }

        void Settings()
        {
            if (Phase != InputPhase.Settings) settingsReturnPhase = Phase;
            inspection.Close();
            SetPhase(InputPhase.Settings);
            view.Present("操作与设置", "按照自己的节奏", "WASD 移动 · 鼠标视角 · E 交互\nTab 日志 · Esc 暂停或返回\n阅读与思考不限时，设置自动保存。");
            view.Option("接触动作：" + (automaticContact ? "自动完成" : "完整动作"), delegate
            {
                automaticContact = !automaticContact; PlayerPrefs.SetInt("accessibility.contact", automaticContact ? 1 : 0); Settings();
            });
            view.Option("文字：" + (largeText ? "大号" : "标准"), delegate
            {
                largeText = !largeText; PlayerPrefs.SetInt("accessibility.largeText", largeText ? 1 : 0); view.SetLargeText(largeText); if (chapter && chapter.workbench) chapter.workbench.SetLargeText(largeText); Settings();
            });
            LowResolutionWorld quality = outputCamera ? outputCamera.GetComponent<LowResolutionWorld>() : null;
            if (quality) view.Option("世界画面：" + LowResolutionWorld.QualityName(quality.Mode), delegate { quality.SetQuality((quality.Mode + 1) % 3); Settings(); });
            view.Option("音量：" + (sound.MasterVolume < .05f ? "静音" : sound.MasterVolume < .8f ? "中" : "正常"), delegate
            { float volume = sound.MasterVolume < .05f ? .6f : sound.MasterVolume < .8f ? 1f : 0f; sound.SetVolume(volume, .6f); Settings(); });
            view.Option("显示：1920 × 1080 窗口", delegate { Screen.SetResolution(1920, 1080, FullScreenMode.Windowed); });
            view.Option("显示：1280 × 720 窗口", delegate { Screen.SetResolution(1280, 720, FullScreenMode.Windowed); });
            view.Option("阴影：" + (QualitySettings.shadows == ShadowQuality.Disable ? "关闭" : "开启"), delegate
            { QualitySettings.shadows = QualitySettings.shadows == ShadowQuality.Disable ? ShadowQuality.All : ShadowQuality.Disable; Settings(); });
            view.Option("返回", BackFromSettings, style: ChoiceStyle.Back);
        }

        void BackFromSettings()
        {
            PlayerPrefs.Save();
            if (settingsReturnPhase == InputPhase.Pause) Pause(); else StartMenu();
        }

        void Save(bool notify)
        {
            try
            {
                Vector3 p = player.SafePosition;
                float bodyYaw = player.visual ? player.visual.eulerAngles.y : player.transform.eulerAngles.y;
                ChapterRoomRegion room = chapter ? chapter.RoomAt(p) : null;
                Model.State.SafeRoom = chapter ? (room != null ? room.id : Model.State.SafeRoom) : p.z < -3.6f ? "corridor" : "laboratory";
                Model.State.SafeX = p.x; Model.State.SafeY = p.y; Model.State.SafeZ = p.z; Model.State.SafeYaw = bodyYaw;
                CheckpointStore.Save(new Checkpoint { FileVersion = chapter ? 2 : 1, SceneId = chapter ? "chapter1_signing" : "laboratory_slice", Workspace = chapter && chapter.workbench ? chapter.workbench.CaptureWorkspace(Model) : null, State = Model.State, PlayerPosition = p, PlayerYaw = bodyYaw, CameraYaw = orbit.yaw, CameraPitch = orbit.pitch, DoorOpen = visuals.doorOpen, OpeningComplete = openingComplete });
                if (notify) view.Notify("检查点已保存。");
            }
            catch (Exception e) { view.Notify("未能保存：" + e.Message); Debug.LogException(e); }
        }

        void Load()
        {
            try
            {
                Checkpoint checkpoint = CheckpointStore.Read();
                ChapterModel restored = new ChapterModel(checkpoint.State);
                CancelContact();
                inspection.Close();
                visuals.doorOpen = checkpoint.DoorOpen;
                if (visuals.doorLeaf) visuals.doorLeaf.localPosition = checkpoint.DoorOpen ? visuals.openPosition : visuals.closedPosition;
                Physics.SyncTransforms();
                Vector3 p = checkpoint.PlayerPosition;
                if (chapter && checkpoint.SceneId == "laboratory_slice") p = chapter.SafePoint("laboratory", spawnPoint);
                Vector3 fallback = chapter ? chapter.SafePoint(checkpoint.State.SafeRoom, spawnPoint) : spawnPoint;
                if (!ValidSavedPosition(p)) p = ValidSavedPosition(fallback) ? fallback : spawnPoint;
                Model = restored;
                if (chapter && chapter.workbench) chapter.workbench.RestoreWorkspace(Model, checkpoint.Workspace);
                player.Teleport(p);
                if (player.visual) player.visual.rotation = Quaternion.Euler(0, checkpoint.PlayerYaw, 0);
                orbit.yaw = checkpoint.CameraYaw;
                orbit.pitch = Mathf.Clamp(checkpoint.CameraPitch, -18f, 48f);
                openingComplete = checkpoint.OpeningComplete;
                ApplyWorld();
                if (Model.State.Outcome != ChapterOutcome.None) ShowEndingSummary();
                else if (openingComplete) Resume(); else { openingPage = 0; Opening(); }
                view.Notify("检查点已恢复。");
            }
            catch (Exception e) { view.Notify("未能读取：" + e.Message); Debug.LogException(e); }
        }

        void BeginContact(Interactable item, Func<ActionResult> commit, Action completed = null)
        {
            if (action != null) return;
            if (!item || !item.AvailableFrom(player.transform, outputCamera.transform))
            { view.Notify("请靠近物件，并保持操作部件可见。"); return; }
            inspection.Close();
            view.Hide();
            SetPhase(InputPhase.Action);
            player.SetPose("Locomotion");
            action = StartCoroutine(Contact(item, commit, completed));
        }

        void CancelContact()
        {
            if (action != null) { StopCoroutine(action); action = null; }
            if (contact) { contact.weight = 0; contact.target = null; contact.lookTarget = null; }
            if (player) player.SetPose("Locomotion");
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) ignoreLookUntilFrame = Time.frameCount + 3;
            if (!focused && Model != null && (Phase == InputPhase.Explore || Phase == InputPhase.Action)) Pause();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Model != null && (Phase == InputPhase.Explore || Phase == InputPhase.Action)) Pause();
        }

        IEnumerator Contact(Interactable item, Func<ActionResult> commit, Action completed)
        {
            Vector3 destination = item.standPoint ? item.standPoint.position : player.transform.position;
            float elapsed = 0;
            while (Vector3.Distance(new Vector3(player.transform.position.x, 0, player.transform.position.z), new Vector3(destination.x, 0, destination.z)) > 0.07f && elapsed < 3)
            {
                Vector3 d = destination - player.transform.position;
                Vector2 planar = new Vector2(d.x, d.z);
                float step = player.walkSpeed * Mathf.Max(Time.deltaTime, 0.001f);
                player.Tick(planar.normalized * Mathf.Min(1, planar.magnitude / Mathf.Max(step, 0.001f)), 0, false, true);
                elapsed += Time.deltaTime;
                yield return null;
            }
            if (elapsed >= 3)
            {
                view.Notify("操作位置被挡住了。换一个位置再试。");
                action = null; Resume(); yield break;
            }
            float turnTime = 0;
            while (player.visual && turnTime < 0.8f)
            {
                Vector3 direction = item.Focus - player.visual.position;
                direction.y = 0;
                if (direction.sqrMagnitude < 0.01f || Vector3.Angle(player.visual.forward, direction) < 5) break;
                player.Tick(Vector2.zero, 0, false, false);
                player.Face(item.Focus);
                turnTime += Time.deltaTime;
                yield return null;
            }
            Vector3 from = player.transform.position + Vector3.up * 1.25f;
            Vector3 target = item.contactPoint ? item.contactPoint.position : item.Focus;
            Vector3 reach = target - from;
            RaycastHit obstacle;
            bool blocked = Physics.Raycast(from, reach.normalized, out obstacle, reach.magnitude, 1, QueryTriggerInteraction.Ignore)
                && obstacle.transform != item.transform && !obstacle.transform.IsChildOf(item.transform);
            if (!contact || !item.contactPoint || reach.magnitude > 1.2f || blocked)
            {
                action = null; Resume(); view.Notify("现在够不到操作部件。请调整位置后再试。"); yield break;
            }
            float duration = automaticContact ? 0.25f : 1.2f;
            float t = 0;
            bool committed = false;
            ActionResult result = null;
            player.SetPose("Reach");
            contact.target = item.contactPoint; contact.lookTarget = item.contactPoint;
            contact.forwardLean = item.stableId == "signing_table" ? 25f : 0f;
            while (t < duration)
            {
                player.Tick(Vector2.zero, 0, false, false);
                player.Face(item.Focus);
                contact.weight = Mathf.Sin(Mathf.PI * t / duration);
                if (!committed && t + Time.deltaTime >= duration * 0.5f)
                {
                    // Give the animator a frame at full reach before changing the visible object.
                    contact.weight = 1;
                    yield return null;
                    Transform hand = player.animator && player.animator.isHuman ? player.animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
                    if (!hand || Vector3.Distance(hand.position, item.contactPoint.position) > 0.2f)
                    {
                        Debug.LogWarning("Contact did not reach " + item.stableId + "; no domain event was committed.");
                        action = null; Resume(); view.Notify("手还没有碰到操作部件。这次操作没有提交，请调整位置后再试。"); yield break;
                    }
                    result = commit();
                    committed = true;
                    ApplyWorld();
                    if (result.Success && result.Changed)
                    {
                        sound.Play(sound.equipment);
                        Save(false);
                    }
                }
                t += Time.deltaTime;
                yield return null;
            }
            // A skipped/blocked reach cannot move objects; a completed reach has already committed once.
            contact.weight = 0; contact.target = null; contact.lookTarget = null;
            action = null;
            Resume();
            view.Notify(result != null ? result.Message : "操作没有提交，请重试。");
            if (result != null && result.Success && completed != null) completed();
        }
    }
}

