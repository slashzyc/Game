using System;
using System.Text;
using UnityEngine;

namespace SecondPerson.UnityRuntime
{
    public sealed partial class LabSession
    {
        public ChapterFlow chapter;
        Transform conversationActor;
        Animator conversationAnimator;
        Interactable reportOrigin;
        Action reportReturn;
        bool closingReportForAction;
        int ignoreUiShortcutsUntilFrame;
        int endingPage;

        void InitializeChapter()
        {
            if (!chapter) return;
            if (chapter.officeSpawn) spawnPoint = chapter.officeSpawn.position;
            if (chapter.workbench)
            {
                chapter.workbench.Changed += ReportDraftChanged;
                chapter.workbench.FinishRequested += FinishFromWorkbench;
                chapter.workbench.Clicked = delegate { sound.Play(sound.confirm); };
                chapter.workbench.SetLargeText(largeText);
            }
        }
        void ReleaseChapter()
        {
            if (!chapter || !chapter.workbench) return;
            chapter.workbench.Changed -= ReportDraftChanged;
            chapter.workbench.FinishRequested -= FinishFromWorkbench;
            chapter.workbench.Clicked = null;
        }
        void ApplyWorld()
        {
            visuals.Apply(Model.State);
            if (chapter) chapter.Apply(Model);
        }
        void CloseReportSilently()
        {
            if (!chapter || !chapter.workbench || !chapter.workbench.IsOpen) return;
            closingReportForAction = true;
            chapter.workbench.Close();
            closingReportForAction = false;
        }
        void ResetChapterWorkspace()
        {
            if (chapter && chapter.workbench) chapter.workbench.RestoreWorkspace(Model, null);
        }
        void UseShot(Transform cameraAnchor, Transform lookAnchor, Vector3 fallbackCamera, Vector3 fallbackLook)
        {
            orbit.cinematic = true;
            orbit.cinematicPosition = cameraAnchor ? cameraAnchor.position : fallbackCamera;
            orbit.cinematicLookAt = lookAnchor ? lookAnchor.position : fallbackLook;
        }
        void StartTitleShot()
        {
            if (chapter) UseShot(chapter.titleCamera, chapter.titleLookAt, spawnPoint + new Vector3(2, 1.8f, -2.5f), spawnPoint + Vector3.up);
        }
        void StartOpeningShot()
        {
            if (chapter) UseShot(chapter.openingCamera, chapter.openingLookAt, spawnPoint + new Vector3(1.6f, 1.6f, -1.8f), spawnPoint + Vector3.up * 1.2f);
        }
        string ChapterObjective()
        {
            MissionStep mission = CurrentMission;
            return mission.Destination + "：" + mission.Title;
        }
        void UpdateConversation()
        {
            if (!conversationActor || (Phase != InputPhase.Dialogue && Phase != InputPhase.Ending)) return;
            if (Phase == InputPhase.Dialogue) player.Face(conversationActor.position);
            Vector3 direction = player.transform.position - conversationActor.position; direction.y = 0;
            if (direction.sqrMagnitude > .01f) conversationActor.rotation = Quaternion.RotateTowards(conversationActor.rotation, Quaternion.LookRotation(direction), 80 * Time.deltaTime);
        }
        void SetConversationPose(InputPhase before, InputPhase after)
        {
            if (!conversationAnimator || before == after) return;
            bool speaking = after == InputPhase.Dialogue || after == InputPhase.Ending;
            bool wasSpeaking = before == InputPhase.Dialogue || before == InputPhase.Ending;
            if (!speaking && !wasSpeaking) return;
            int hash = Animator.StringToHash("Base Layer." + (speaking ? "Gesture" : "Locomotion"));
            if (conversationAnimator.HasState(0, hash)) conversationAnimator.CrossFadeInFixedTime(hash, .2f, 0);
        }
        void SelectSpeaker(string id)
        {
            Transform next = id == "director" && chapter ? chapter.director : id == "reviewer" && chapter ? chapter.reviewer : assistant;
            if (conversationAnimator && conversationActor != next)
            {
                int idle = Animator.StringToHash("Base Layer.Locomotion");
                if (conversationAnimator.HasState(0, idle)) conversationAnimator.CrossFadeInFixedTime(idle, .2f, 0);
            }
            conversationActor = next;
            conversationAnimator = next ? next.GetComponent<Animator>() : null;
        }
        void DialogueCharacter(string id)
        {
            inspection.Close(); SelectSpeaker(id); SetPhase(InputPhase.Dialogue);
            if (conversationActor)
            {
                Vector3 mid = (player.transform.position + conversationActor.position) * .5f + Vector3.up * 1.2f;
                UseShot(null, null, mid + new Vector3(1.4f, .3f, -2), mid);
            }
            string name = id == "director" ? "沈衡 / 研究负责人" : id == "reviewer" ? "许遥 / 独立评审" : "陈岚 / 研究助手";
            string body = Model.NarrativeFor(id);
            if (Model.State.Outcome != ChapterOutcome.None) body += "\n\n" + ChapterCatalog.OutcomeText(Model.State.Outcome);
            view.Present(name, id == "director" ? "项目仍要往前走" : id == "reviewer" ? "你准备承担哪一部分" : "验证之后", body);
            if (id == "assistant")
            {
                if (!Model.HasEvent("field:briefing") && Model.State.Outcome == ChapterOutcome.None)
                    view.Option("接过 S-17 复验工作单", AcceptFieldBriefing, style: ChoiceStyle.Primary);
                view.Option("确认本轮协作方式", delegate { Collaboration(delegate { DialogueCharacter("assistant"); }); }, Model.State.Outcome == ChapterOutcome.None);
                view.Option("把你的样本整理贡献写入记录", delegate { Result(Model.CreditAssistant()); }, Model.State.Outcome == ChapterOutcome.None);
                view.Option("谈谈第三步推导", delegate
                {
                    view.Present(name, "还没弄明白的部分", "陈岚：你还没签字，是觉得结果不可靠？\n\n林致远：结果有支持。我不能独立说明第三步为什么这样组合，这是另一个问题。\n\n陈岚：那就把两件事都写进去。也把我们已经核查过的部分留下。");
                    view.Option("结束交流", Resume, style: ChoiceStyle.Back);
                });
                if (Model.State.Calibrated) view.Option("一起复核这次校准", ReviewCalibration);
            }
            else if (id == "director")
            {
                view.Option("核对当前资源与后续安排", delegate
                {
                    view.Present(name, "把资源用在明确的问题上", "还剩 " + Model.State.TimeSlots + " 个研究时段、" + Model.State.Samples + " 份样本。已经完成 " + Model.State.Experiments.Count + " 组追加测试。\n\n沈衡：签署已有验证、缩小本次主张、保存材料后延后个人署名，都需要说清楚下一步由谁负责。资源不足时，档案核查和报告整理仍然开放。");
                    view.Option("查看我的调查日志", OpenJournal);
                    view.Option("结束交流", Resume, style: ChoiceStyle.Back);
                });
                if (chapter) view.Option("查看准备中的报告", delegate { OpenReport(false, false, null); });
            }
            else
            {
                view.Option("请核对我的报告范围", ReviewReport);
                if (chapter) view.Option("查看实际报告与材料", delegate { OpenReport(false, false, null); });
            }
            view.Option("结束交流", Resume, style: ChoiceStyle.Back);
        }
        void AddChapterObjectChoices(Interactable item)
        {
            switch (item.stableId)
            {
                case "raw_logs": view.Option(Model.State.RawLogsPreserved ? "核对已保留的材料入口" : "保留原始日志，禁止覆盖", delegate { Result(Model.PreserveRawLogs()); }); break;
                case "communication_terminal": view.Option("确认助手的样本整理与复核贡献", delegate { Result(Model.CreditAssistant()); });
                    if (chapter) view.Option("整理报告草案", delegate { OpenReport(false, false, item); }); break;
                case "draft_projection":
                    if (chapter) view.Option("整理报告并送入会议投影", delegate { OpenReport(true, false, item); }); break;
                case "review_terminal":
                    view.Option("查看评审对当前报告的质询", ReviewReport);
                    if (chapter) view.Option("核对或重新提交报告", delegate { OpenReport(true, false, item); }); break;
                case "signing_table":
                    if (chapter) view.Option(Model.State.Outcome == ChapterOutcome.None ? "核对报告，决定是否署名" : "查看已归档的报告", delegate { OpenReport(true, true, item); }); break;
                case "participants":
                    view.Option("查看公开陈述的准备情况", ReviewReport); break;
                case "main_terminal":
                    if (Model.State.Experiments.Count > 0) view.Option("查看本轮测量与复核入口", ExperimentRecords); break;
                case "access_gate":
                    if (chapter) view.Option("查看会议准备说明", delegate
                    {
                        view.Present("会议准备", "必要区域可以往返", "办公室、实验室、控制室和档案室都可继续调查。会议室的投影终端可正式提交报告；签字台保留最后一次确认。阅读和整理不消耗研究时段。");
                        view.Option("返回走廊", Resume, style: ChoiceStyle.Back);
                    }); break;
            }
        }
        void ReviewReport()
        {
            if (chapter && Model.HasEvent("field:sequence") && CurrentMission.Index == 12)
            { StartReportReviewTask(MissionObject("review_terminal")); return; }
            inspection.Close(); SelectSpeaker("reviewer"); SetPhase(InputPhase.Dialogue);
            if (conversationActor)
            {
                Vector3 mid = (player.transform.position + conversationActor.position) * .5f + Vector3.up * 1.2f;
                UseShot(null, null, mid + new Vector3(1.4f, .3f, -2), mid);
            }
            var validation = Model.ValidateReport();
            bool submitted = Model.State.ReportRevision > 0 && Model.State.SubmittedReportRevision == Model.State.ReportRevision;
            string body = Model.NarrativeFor("reviewer") + "\n\n";
            if (Model.State.ReportRevision == 0) body += "还没有明确选择的报告草案。先在日志或报告工作台中选定主张与责任，再安排已取得的证据。";
            else body += (submitted ? "当前正式报告" : "当前尚未提交的草案") + "\n“" + ChapterCatalog.ClaimTitle(Model.State.Draft.Claim) + "”\n\n" + ChapterCatalog.ResponsibilityText(Model.State.Draft.Responsibility)
                + "\n\n" + (validation.Valid ? "范围与已放入的材料一致。最后的署名决定在签字台确认。" : "需要补充的具体内容\n• " + string.Join("\n• ", validation.Issues.ToArray()));
            view.Present("许遥 / 独立评审", "范围、依据与未解决的问题", body);
            if (chapter) view.Option("回到报告工作台", delegate { OpenReport(false, false, null); });
            view.Option("返回调查", Resume, style: ChoiceStyle.Back);
        }
        void ExperimentRecords()
        {
            SetPhase(InputPhase.Journal); StringBuilder body = new StringBuilder();
            foreach (ExperimentRecord record in Model.State.Experiments) body.Append(record.Summary).Append("\n协作方式：").Append(ChapterCatalog.ModeTitle(record.Mode)).Append("\n\n");
            view.Present("本轮测量", "每一次实验都有自己的范围", body.ToString());
            view.Option("亲自复核：重复采样能说明什么？", ReviewExperiment);
            view.Option("返回", Resume, style: ChoiceStyle.Back);
        }
        void ReviewExperiment()
        {
            if (chapter) { StartMeasurementTask(TestRange.Core, SamplingPlan.Repeated, Model.State.Collaboration, Guid.NewGuid().ToString("N"), true); return; }
            SetPhase(InputPhase.Experiment);
            view.Present("操作复核", "采样与覆盖范围", "重复扫描能帮助估计测量的不确定性，但相同区间的重复不能自动覆盖全部温度。\n\n确认正确复核消耗 1 个研究时段；重复确认不重复收费。哪项说明与这次测量一致？");
            view.Option("重复采样约束已测区间的不确定性，范围外仍需补测", delegate { Result(Model.ReviewOperation("experiment", 1)); });
            view.Option("重复三次就证明全部条件和完整理论", delegate { Result(Model.ReviewOperation("experiment", 0)); });
            view.Option("返回记录", ExperimentRecords, style: ChoiceStyle.Back);
        }
        string ExperimentGuidance()
        {
            switch (Model.State.Collaboration)
            {
                case AiMode.Delegate: return "委托建议：若要为本轮有限范围承担责任，可选择校准后的重复扫描。是否采用、选择哪个温区以及是否消耗资源，都由你确认。";
                case AiMode.Explain: return "范围决定测到哪些条件；重复扫描降低这组读数的不确定性。扩展区间增加覆盖，也消耗更多时段。重复采样不会自动证明完整理论。";
                case AiMode.Hint: return "比较‘范围’和‘采样’各自改变的部分。你准备写进报告的主张，需要哪种覆盖和复核？";
                default: return "自行选择范围与采样。校准、误差、已有证据和成本仍可核对；操作方式不改变相同配置的读数。";
            }
        }
        void OpenReport(bool submission, bool finish, Interactable origin)
        {
            if (!chapter || !chapter.workbench) { view.Notify("报告工作台尚未连接。"); return; }
            bool meetingOrigin = origin && (origin.stableId == "draft_projection" || origin.stableId == "review_terminal" || origin.stableId == "signing_table")
                && origin.AvailableFrom(player.transform, outputCamera.transform);
            reportOrigin = origin;
            reportReturn = Phase == InputPhase.Ending ? (Action)ShowEndingSummary : Phase == InputPhase.Journal ? OpenJournal : (Action)Resume;
            inspection.Close(); view.Hide(); SetPhase(InputPhase.Report);
            int missionIndex = CurrentMission.Index;
            chapter.workbench.ConfigureContext(submission && meetingOrigin && missionIndex >= 11, finish && meetingOrigin && origin.stableId == "signing_table" && missionIndex >= 13);
            chapter.workbench.SetLargeText(largeText);
            chapter.workbench.Open(Model, ReportClosed, ReportSubmitted);
        }
        void ReportDraftChanged() { ApplyWorld(); Save(false); }
        void ReportSubmitted(string projection) { ApplyWorld(); Save(false); }
        void ReportClosed()
        {
            Save(false);
            ignoreUiShortcutsUntilFrame = Time.frameCount + 1;
            if (!closingReportForAction) { Action back = reportReturn; reportReturn = null; if (back != null) back(); else Resume(); }
        }
        void FinishFromWorkbench(ChapterOutcome outcome)
        {
            if (Model.HasEvent("field:sequence") && CurrentMission.Index < 13)
            { chapter.workbench.ShowMessage("先完成当前行动", CurrentMission.Title + "。修改报告后需重新提交并核对当前版本。"); return; }
            if (!reportOrigin || reportOrigin.stableId != "signing_table" || !reportOrigin.AvailableFrom(player.transform, outputCamera.transform))
            { chapter.workbench.ShowMessage("需要在签字台确认", "请关闭工作台，靠近签字台后再次核对，才能作最后决定。"); return; }
            if (outcome == ChapterOutcome.Reserved)
            {
                // The second confirmation archives a reservation; it must not perform a signature.
                // Finish still enforces the submitted report, owned evidence and responsibility rules.
                ActionResult result = Model.Finish(outcome);
                if (!result.Success) { chapter.workbench.ShowMessage("暂未归档", result.Message); return; }
                CloseReportSilently(); // ReportClosed saves the decided state and its exact workspace.
                ApplyWorld();
                BeginEnding();
                view.Notify("保留意见已归档。原始材料继续开放，个人署名延后。");
                return;
            }
            Interactable table = reportOrigin;
            CloseReportSilently();
            nearest = table;
            if (chapter)
                StartFieldTask(table, FieldTaskKind.Signature, "确认署名", ChapterCatalog.ClaimTitle(Model.State.Draft.Claim) + " / " + FieldResponsibilityLabel(),
                    delegate { return Model.Finish(outcome); }, null, 1, false, BeginEnding);
            else BeginContact(table, delegate { return Model.Finish(outcome); }, BeginEnding);
        }
        void BeginEnding()
        {
            if (Model.State.Outcome == ChapterOutcome.None) return;
            endingPage = 0; ShowEndingPage();
        }
        void ShowEndingPage()
        {
            SetPhase(InputPhase.Ending);
            if (chapter) UseShot(chapter.meetingCamera, chapter.meetingLookAt, player.transform.position + new Vector3(1.5f, 1.6f, -2), player.transform.position + Vector3.up);
            string body = endingPage == 0 ? ChapterCatalog.OutcomeText(Model.State.Outcome)
                : endingPage == 1 ? "沈衡（会议通讯）：" + Model.NarrativeFor("director") + "\n\n" + (Model.State.Outcome == ChapterOutcome.LimitedSignature ? "阶段安排按你签下的范围执行，下一轮先补测边界。" : Model.State.Outcome == ChapterOutcome.Reserved ? "你的保留意见会随材料归档。其他团队将按自己的授权继续。" : "委托关系与验证责任会和论文一起提交。后续复核继续开放。")
                : "许遥：" + Model.NarrativeFor("reviewer") + "\n\n" + (Model.State.AssistantCredited ? "贡献表保留了陈岚的样本整理与复核建议。" : "操作记录保留了样本整理的分工；本轮没有另行确认助手贡献。") + "\n\n记录者：本次决定与所依据的材料已保存。第三步尚未贯通，记录中仍然如此。";
            view.Present("第一章 / 签字", ChapterCatalog.OutcomeTitle(Model.State.Outcome), body);
            view.Option(endingPage < 2 ? "继续" : "查看本次分支回顾", AdvanceEnding, style: ChoiceStyle.Primary);
            if (endingPage < 2) view.Option("转到本次记录", ShowEndingSummary, style: ChoiceStyle.Back);
        }
        void AdvanceEnding() { if (++endingPage < 3) ShowEndingPage(); else ShowEndingSummary(); }
        void ShowEndingSummary()
        {
            SetPhase(InputPhase.Ending); view.SetPresentation(InputPhase.Journal);
            StringBuilder body = new StringBuilder(ChapterCatalog.OutcomeText(Model.State.Outcome));
            body.Append("\n\n实际留下的记录\n\n");
            foreach (string entry in Model.BranchReview()) body.Append("· ").Append(entry).Append("\n\n");
            view.Present("第一章 / 已归档", "你经过的这一条路", body.ToString());
            if (chapter) view.Option("查看正式报告", delegate { OpenReport(false, false, null); });
            view.Option("继续查看研究所", Resume);
            view.Option("返回标题", StartMenu, style: ChoiceStyle.Back);
        }
        bool ValidSavedPosition(Vector3 p)
        {
            bool bounds = chapter ? chapter.RoomAt(p) != null : p.x > safeMin.x && p.x < safeMax.x && p.y >= safeMin.y && p.y < safeMax.y && p.z > safeMin.z && p.z < safeMax.z;
            if (!bounds) return false;
            foreach (Collider blocker in Physics.OverlapCapsule(p + Vector3.up * .35f, p + Vector3.up * 1.45f, .25f, 1 | (1 << 8), QueryTriggerInteraction.Ignore))
                if (blocker.transform != player.transform && !blocker.transform.IsChildOf(player.transform)) return false;
            return Physics.Raycast(p + Vector3.up * .15f, Vector3.down, .5f, player.groundMask, QueryTriggerInteraction.Ignore);
        }
    }
}
