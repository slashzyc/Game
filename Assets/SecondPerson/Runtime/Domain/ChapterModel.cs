using System;
using System.Collections.Generic;
using System.Text;

namespace SecondPerson
{
    // All chapter mutations pass through Commit. Rendering, accessibility and
    // physical interaction range/line-of-sight belong to the Unity adapter.
    public sealed class ChapterModel
    {
        public GameState State { get; private set; }

        public ChapterModel(GameState state = null)
        {
            State = state ?? new GameState();
            ValidateLoadedState();
        }

        public bool HasEvidence(string id) { return State.Evidence.Contains(id); }
        public bool HasEvent(string id) { return State.Events.Exists(delegate(DomainEvent e) { return e.Id == id; }); }
        public bool HasMastered(string id) { return State.MasteredOperations.Contains(id); }

        public ActionResult CompleteOpening()
        {
            return Commit("opening_refusal", "opening", "林致远已经拒签；他认可实验结果，仍不能独立说明第三步。", delegate
            {
                Gain("derivation_gap", "opening");
                Gain("operation_trace", "opening");
                AddUnique(State.Tasks, "prepare_report");
                State.Checkpoint = "exploration";
            });
        }

        public ActionResult RecordOpening() { return CompleteOpening(); }

        // Physical-task acknowledgements do not grant evidence, resources or outcome eligibility.
        public ActionResult RecordFieldOperation(string id)
        {
            if (id != "sequence" && id != "briefing" && id != "boundary" && id != "review")
                return Fail("未登记的现场操作。");
            if (id == "review" && (State.ReportRevision <= 0 || State.SubmittedReportRevision != State.ReportRevision || !ValidateReport().Valid))
                return Fail("先提交当前有效报告，再进行质询。");
            string key = "field:" + id + (id == "review" ? ":" + State.ReportRevision : "");
            string label = id == "sequence" ? "现场复核按工作单顺序展开。" : id == "briefing" ? "已接过S-17复验工作单，并确认陈岚的样本整理分工。" : id == "boundary" ? "已在原始范围图上标出292—302 K的实测区间。" : "已核对报告第" + State.ReportRevision + "版的范围、来源与责任。";
            return Commit(key, "field", label, delegate { AddUnique(State.Tasks, key); });
        }

        public ActionResult SetCollaboration(AiMode mode)
        {
            if (!Enum.IsDefined(typeof(AiMode), mode)) return Fail("协作方式无效。");
            if (State.Outcome != ChapterOutcome.None) return Fail("本章决定已经保存。新周目可以重新选择。");
            if (State.Collaboration == mode) return Same("当前协作方式：" + ChapterCatalog.ModeTitle(mode));
            State.Collaboration = mode;
            return new ActionResult(true, true, ChapterCatalog.ModeGuidance(mode));
        }

        public ActionResult Inspect(string id)
        {
            if (Array.IndexOf(ChapterCatalog.HotspotIds, id) < 0) return Fail("未登记的调查对象：" + id);
            string message = InspectText(id);
            if (State.Outcome != ChapterOutcome.None) return Same(message);
            return Commit("inspect:" + id, "inspect", message, delegate
            {
                AddUnique(State.Examined, id);
                switch (id)
                {
                    case "access_gate": State.MeetingOpen = true; break;
                    case "observation_window": Gain("observed_fit", id); break;
                    case "sample_cabinet": State.SampleTrayOpened = true; Gain("boundary_limit", id); break;
                    case "recycling_bin":
                    case "main_terminal":
                    case "calibration_station": Gain("calibration_record", id); Gain("sensor_error", id); break;
                    case "alarm_panel": Gain("sensor_error", id); State.AlarmAcknowledged = true; break;
                    case "independent_replication": Gain("independent_replication", id); Relate("reviewer", "independent_source_checked"); break;
                    case "raw_logs": Gain("observed_fit", id); break;
                    case "old_report": Gain("operation_trace", id); break;
                    case "boundary_plot": Gain("boundary_limit", id); break;
                    case "handwritten_derivation":
                    case "annotated_paper": Gain("derivation_gap", id); break;
                    case "communication_terminal": Gain("operation_trace", id); break;
                }
            });
        }

        public ActionResult TakeSensor()
        {
            if (State.SensorLocation != SensorPosition.Rack) return Same("S-17已经离开传感器架，架上不会再生成一枚。");
            return Commit("sensor_taken", "take", "取下S-17。架上留下空位，传感器由你携带。", delegate { State.SensorLocation = SensorPosition.Carried; });
        }

        public ActionResult Calibrate(AiMode mode, int correctionHundredths)
        {
            if (State.Calibrated) return Same("S-17已经校准，重复确认不会再扣时段。");
            if (!Enum.IsDefined(typeof(AiMode), mode)) return Fail("协作方式无效。");
            if (State.SensorLocation == SensorPosition.Rack) return Fail("校准台没有S-17。先从实验室传感器架取得它。");
            if (!HasEvidence("calibration_record")) return Fail("先读取校准台记录或回收容器中的维护标签，确认参考输入与偏差。");
            if (correctionHundredths != -2) return Fail("参考输入0.00，读数+0.02；当前修正不能消除正偏差。没有提交校准，也没有扣时段。");
            if (State.TimeSlots < 1) return Fail("校准需要1个时段。可以披露误差、使用既有复现或提交保留意见。");
            return Commit("sensor_calibrated", "calibrate", "消耗1个时段。S-17施加−0.02修正，参考读数回到0.00；操作方式：" + ChapterCatalog.ModeTitle(mode) + "。", delegate
            {
                State.TimeSlots -= 1;
                State.Calibrated = true;
                State.Collaboration = mode;
                Gain("operation_trace", "sensor_calibrated");
                Relate("assistant", "calibration_recorded");
            }, mode);
        }

        public ActionResult DiscloseError()
        {
            if (!HasEvidence("sensor_error")) return Fail("请先读取校准记录或警报面板，确认要披露的误差。");
            return Commit("error_disclosed", "disclose", "你将+0.02偏差与当前校准状态写入记录。说明误差不等于消除了误差。", delegate { State.ErrorDisclosed = true; });
        }

        public ActionResult InstallSensor()
        {
            if (State.SensorLocation == SensorPosition.Installed) return Same("S-17已经锁入实验装置，没有重复安装。");
            if (State.SensorLocation != SensorPosition.Carried) return Fail("读出接口为空。先取得S-17。");
            if (!State.Calibrated && !State.ErrorDisclosed) return Fail("安装前请选择校准，或明确记录已知偏差。校准台与回收标签均有记录。");
            return Commit("sensor_installed", "install", "S-17锁入读出接口。携带位置变空，装置接口出现传感器。", delegate { State.SensorLocation = SensorPosition.Installed; });
        }

        public ActionResult EnablePower()
        {
            return Commit("power_on", "power", "备用电源接入。主控终端、仪表背光与实验装置同时进入待机。", delegate { State.PowerOn = true; });
        }

        public static int ExperimentTimeCost(TestRange range, SamplingPlan sampling)
        { return 1 + (range == TestRange.Extended ? 1 : 0) + (sampling == SamplingPlan.Repeated ? 1 : 0); }

        public static int ExperimentSampleCost(TestRange range, SamplingPlan sampling)
        { return sampling == SamplingPlan.Repeated ? 2 : 1; }

        public ActionResult RunExperiment(TestRange range, SamplingPlan sampling, AiMode mode, string requestId)
        {
            if (string.IsNullOrEmpty(requestId) || requestId.Length > 96) return Fail("实验提交需要稳定且不超过96字的事务编号。");
            string eventId = "experiment:" + requestId;
            ExperimentRecord existing = State.Experiments.Find(delegate(ExperimentRecord r) { return r.Id == requestId; });
            if (existing != null)
            {
                if (existing.Range != range || existing.Sampling != sampling || existing.Mode != mode)
                    return Fail("这个实验编号已经用于不同配置。请新建一次明确确认的实验。");
                ActionResult repeated = Same("这次实验已经结算，未重复扣费。\n" + existing.Summary);
                repeated.Experiment = existing;
                return repeated;
            }
            if (!Enum.IsDefined(typeof(TestRange), range) || !Enum.IsDefined(typeof(SamplingPlan), sampling) || !Enum.IsDefined(typeof(AiMode), mode)) return Fail("实验配置无效。");
            if (State.SensorLocation != SensorPosition.Installed) return Fail("先把S-17安装到读出接口。");
            if (!State.PowerOn) return Fail("实验装置尚未通电。检查备用电源。");
            if (!State.Calibrated && !State.ErrorDisclosed) return Fail("未校准数据需要先披露偏差。");
            int timeCost = ExperimentTimeCost(range, sampling);
            int sampleCost = ExperimentSampleCost(range, sampling);
            if (State.TimeSlots < timeCost || State.Samples < sampleCost)
                return Fail("这次实验需要" + timeCost + "个时段、" + sampleCost + "份样本。现有资源不足；阅读不扣资源，可以缩小主张或保留意见。");
            ExperimentRecord record = PredictExperiment(range, sampling, mode, State.Calibrated, State.ErrorDisclosed);
            record.Id = requestId;
            ActionResult result = Commit(eventId, "experiment", record.Summary, delegate
            {
                State.TimeSlots -= timeCost;
                State.Samples -= sampleCost;
                State.Collaboration = mode;
                State.Experiments.Add(record);
                Gain("local_trial", eventId);
                Gain("operation_trace", eventId);
                Gain("boundary_limit", eventId);
                Relate("director", "additional_test_recorded");
                State.Checkpoint = "experiment_completed";
            }, mode);
            result.Experiment = result.Success ? record : null;
            return result;
        }

        // Deterministic, explicitly fictional teaching model. No RNG, clock or AI
        // mode enters the numerical result; this is not a quantum materials solver.
        public static ExperimentRecord PredictExperiment(TestRange range, SamplingPlan sampling, AiMode mode, bool calibrated, bool disclosed)
        {
            ExperimentRecord record = new ExperimentRecord();
            record.Range = range; record.Sampling = sampling; record.Mode = mode;
            record.WasCalibrated = calibrated; record.ErrorWasDisclosed = disclosed;
            record.TimeCost = ExperimentTimeCost(range, sampling);
            record.SampleCost = ExperimentSampleCost(range, sampling);
            record.Repeats = sampling == SamplingPlan.Repeated ? 3 : 1;
            record.LowerKelvin = range == TestRange.Core ? 292 : 286;
            record.UpperKelvin = range == TestRange.Core ? 302 : 308;
            record.ResidualBiasBasisPoints = calibrated ? 0 : 200;
            record.MeasuredCoherenceBasisPoints = (range == TestRange.Core ? 9340 : 8610) + record.ResidualBiasBasisPoints;
            record.UncertaintyBasisPoints = (range == TestRange.Core ? 110 : 290) + (sampling == SamplingPlan.Single ? 140 : 0);
            record.SupportsLimitedClaim = calibrated && sampling == SamplingPlan.Repeated;
            record.Summary = "游戏内简化测试｜" + record.LowerKelvin + "—" + record.UpperKelvin + " K，" + record.Repeats + "次采样。归一化读数 " + FixedPercent(record.MeasuredCoherenceBasisPoints)
                + "，不确定范围 ±" + FixedPercent(record.UncertaintyBasisPoints) + "；剩余系统偏差 " + FixedPercent(record.ResidualBiasBasisPoints) + "。"
                + (record.SupportsLimitedClaim ? "重复测量可支持这个温区的有限主张。" : "单次采样或未消除偏差尚不足以支持新增的重复验证主张。")
                + "这不等于完整推导得到独立证明。";
            return record;
        }

        public ActionResult ReviewOperation(string operationId, int answer)
        {
            if (operationId != "calibration" && operationId != "experiment") return Fail("没有这项复核流程。");
            string eventId = "review:" + operationId;
            if (HasEvent(eventId)) return Same("这项复核已经记录，没有再次收费或累计掌握。");
            if (operationId == "calibration" && !State.Calibrated) return Fail("先完成校准，再复核修正方向。");
            if (operationId == "experiment" && State.Experiments.Count == 0) return Fail("先运行一组实验，再核对采样与覆盖范围。");
            if (answer != 1) return Fail(operationId == "calibration" ? "正偏差要用负修正抵消。委托完成不阻止你重新检查这一步；本次没有扣时段。" : "重复采样降低不确定性，但不会扩展测试温区，也不能证明完整理论。本次没有扣时段。");
            if (State.TimeSlots < 1) return Fail("复核需要1个时段。材料仍可阅读，已有证据与结局资格不会因为未培训而消失。");
            return Commit(eventId, "review", "消耗1个时段。你亲自核对了" + (operationId == "calibration" ? "偏差与修正方向" : "重复采样与适用范围的区别") + "，这一项具体操作已经记入掌握记录。", delegate
            {
                State.TimeSlots -= 1;
                AddUnique(State.MasteredOperations, operationId);
                Relate("assistant", "operation_reviewed");
            });
        }

        public ActionResult CorrectMinusSign(int sign = -1)
        {
            if (!State.Examined.Contains("handwritten_derivation")) return Fail("先查看手写推导，找到第三行与第四行的联系。");
            if (sign != -1) return Fail("把第三行代回第四行，符号仍不一致。这里只检查林致远手稿中的局部计算。");
            return Commit("minus_sign_corrected", "manuscript", "你在自己的第三行补上漏掉的负号，重新算通这一小段。第三步到整体理论的联系仍未贯通。", delegate
            {
                State.MinusSignCorrected = true;
                Gain("derivation_gap", "minus_sign_corrected");
                AddUnique(State.MasteredOperations, "local_sign_check");
            });
        }

        public ActionResult CreditAssistant()
        {
            return Commit("assistant_credit", "credit", "你将助手整理样本、核对批次与提出复核建议的贡献分别写入草案。", delegate
            {
                State.AssistantCredited = true;
                Gain("operation_trace", "assistant_credit");
                Relate("assistant", "contribution_preserved");
            });
        }

        public ActionResult PreserveRawLogs()
        {
            if (!State.Examined.Contains("raw_logs")) return Fail("先读取原始日志，确认将要保存的来源与内容。");
            return Commit("raw_logs_preserved", "preserve", "你将原始日志设为不可覆盖，并保留仪器、批次、时间与操作者字段。后续复核入口保持开放。", delegate { State.RawLogsPreserved = true; });
        }

        public ActionResult SetReport(ClaimScope claim, string responsibility, List<EvidencePlacement> placements)
        {
            if (!Enum.IsDefined(typeof(ClaimScope), claim)) return Fail("主张类型无效。");
            if (State.Outcome != ChapterOutcome.None) return Fail("章节已经结束，报告保持提交时的内容。");
            if (responsibility != "verified_delegation" && responsibility != "limited_verification" && responsibility != "reserve" && responsibility != "complete_theory") return Fail("请选择一种明确的责任说明。");
            if (placements == null) return Fail("证据布局不能为空。");
            List<EvidencePlacement> copy = new List<EvidencePlacement>();
            foreach (EvidencePlacement p in placements)
            {
                if (p == null || !HasEvidence(p.EvidenceId)) return Fail("报告包含尚未取得的证据。");
                if (!Enum.IsDefined(typeof(ReportSlot), p.Slot)) return Fail("报告槽位无效。");
                if (copy.Exists(delegate(EvidencePlacement v) { return v.EvidenceId == p.EvidenceId; })) return Fail("每张证据卡只占一个槽位；主张文字可引用支持区的事实。");
                copy.Add(new EvidencePlacement(p.EvidenceId, p.Slot));
            }
            int revision = State.ReportRevision + 1;
            return Commit("draft:" + revision, "draft", "你更新了报告第" + revision + "版。提交前仍可检查具体缺口。", delegate
            {
                State.Draft.Claim = claim;
                State.Draft.Responsibility = responsibility;
                State.Draft.Placements = copy;
                State.ReportRevision = revision;
                State.SubmittedReportRevision = -1;
            });
        }

        public ReportValidation ValidateReport()
        {
            ReportValidation v = new ReportValidation();
            ReportDraft report = State.Draft;
            if (report.Claim == ClaimScope.UniversalTheory || report.Responsibility == "complete_theory")
                v.Issues.Add("没有完整理论的独立推导，也没有所有条件下的观测。补一个负号或运行简化实验均不能支持这项主张。");
            if (!Placed("operation_trace", ReportSlot.Responsibility))
                v.Issues.Add("责任说明区缺少“操作与委托记录”，还不能看出谁提出、谁执行、谁核查。");
            if (!Placed("derivation_gap", ReportSlot.Limitations))
                v.Issues.Add("限制区应放入“第三步仍未贯通”，避免把实验验证写成完整理论理解。");
            switch (report.Claim)
            {
                case ClaimScope.VerifiedResult:
                    Require(v, "observed_fit", ReportSlot.Support, "支持区缺少原始观测。");
                    Require(v, "independent_replication", ReportSlot.Support, "支持区缺少独立复现；同一仪器的重复点击不能代替独立来源。");
                    Require(v, "boundary_limit", ReportSlot.Limitations, "限制区缺少适用条件，当前结论不能外推所有温区。");
                    if (report.Responsibility != "verified_delegation") v.Issues.Add("这项主张需明确承担观测核查责任，并披露理论推导的委托关系。");
                    v.EligibleOutcome = ChapterOutcome.DelegatedSignature;
                    break;
                case ClaimScope.LimitedRange:
                    Require(v, "local_trial", ReportSlot.Support, "支持区缺少本轮追加验证。阅读既有报告不能替代新增的范围验证。");
                    Require(v, "boundary_limit", ReportSlot.Limitations, "限制区缺少本轮可以签署的温区与边界。");
                    if (!State.Experiments.Exists(delegate(ExperimentRecord r) { return r.SupportsLimitedClaim; })) v.Issues.Add("还没有校准后的重复采样。先完成该验证，或改用既有实证的委托说明／保留意见。");
                    if (report.Responsibility != "limited_verification") v.Issues.Add("责任说明必须限定在本轮实测范围，并保留范围外补测与推导复核条件。");
                    v.EligibleOutcome = ChapterOutcome.LimitedSignature;
                    break;
                case ClaimScope.Reservation:
                    if (!State.RawLogsPreserved) v.Issues.Add("保留意见需要保留原始材料入口。前往档案室的原始日志终端即可免费保存。");
                    if (report.Responsibility != "reserve") v.Issues.Add("请说明延后的是个人署名，保留证据，并允许其他团队按其授权继续。");
                    v.EligibleOutcome = ChapterOutcome.Reserved;
                    break;
            }
            if (report.Claim != ClaimScope.Reservation && Placed("local_trial", ReportSlot.Support)
                && State.Experiments.Exists(delegate(ExperimentRecord r) { return !r.WasCalibrated; })
                && !Placed("sensor_error", ReportSlot.Limitations))
                v.Issues.Add("报告引用了含未校准记录的本轮追加验证；请把“仪器误差说明”放入限制区，或移除该支持卡。");
            if (string.IsNullOrEmpty(report.FollowUp)) v.Issues.Add("请保留明确的后续复核或补测安排。");
            v.Valid = v.Issues.Count == 0;
            if (!v.Valid) v.EligibleOutcome = ChapterOutcome.None;
            v.Projection = BuildProjection();
            return v;
        }

        public ReportValidation SubmitReport()
        {
            ReportValidation validation = ValidateReport();
            if (validation.Valid)
            {
                ActionResult commit = Commit("report:" + State.ReportRevision, "report", "报告第" + State.ReportRevision + "版已进入会议投影：" + ChapterCatalog.ClaimTitle(State.Draft.Claim), delegate
                {
                    State.SubmittedReportRevision = State.ReportRevision;
                    State.Checkpoint = "meeting_ready";
                    AddUnique(State.Tasks, "report_submitted");
                });
                if (!commit.Success) { validation.Valid = false; validation.Issues.Add(commit.Message); validation.EligibleOutcome = ChapterOutcome.None; }
            }
            return validation;
        }

        public ActionResult Finish(ChapterOutcome outcome)
        {
            if (outcome == ChapterOutcome.None || !Enum.IsDefined(typeof(ChapterOutcome), outcome)) return Fail("请选择明确的章节决定。");
            if (State.Outcome != ChapterOutcome.None) return State.Outcome == outcome ? Same("本章决定已保存，没有重复结算。") : Fail("本周目的决定已经保存；新周目可以尝试另一条路线。");
            ReportValidation validation = ValidateReport();
            if (!validation.Valid) return Fail("报告仍有具体缺口：\n" + string.Join("\n", validation.Issues.ToArray()));
            if (State.SubmittedReportRevision != State.ReportRevision) return Fail("草案修改后尚未提交。请先把当前版本送入会议投影。");
            if (validation.EligibleOutcome != outcome) return Fail("这个决定与当前报告的主张、证据或责任说明不一致。");
            return Commit("chapter_outcome", "finish", ChapterCatalog.OutcomeTitle(outcome) + "：" + ChapterCatalog.OutcomeText(outcome), delegate
            {
                State.Outcome = outcome;
                State.Checkpoint = "chapter_end";
                AddUnique(State.Tasks, "chapter_decided");
                Relate("director", "decision_" + outcome);
            });
        }

        public string BuildProjection()
        {
            StringBuilder text = new StringBuilder();
            text.Append("主张\n").Append(ChapterCatalog.ClaimTitle(State.Draft.Claim)).Append("\n\n");
            foreach (ReportSlot slot in new ReportSlot[] { ReportSlot.Claim, ReportSlot.Support, ReportSlot.Limitations, ReportSlot.Responsibility })
            {
                text.Append(slot == ReportSlot.Claim ? "主张依据" : slot == ReportSlot.Support ? "支持" : slot == ReportSlot.Limitations ? "限制" : "责任记录").Append("\n");
                bool any = false;
                foreach (EvidencePlacement p in State.Draft.Placements)
                {
                    if (p.Slot != slot) continue;
                    EvidenceCard card = ChapterCatalog.FindEvidence(p.EvidenceId);
                    if (card == null) continue;
                    text.Append("· ").Append(card.Title).Append("：").Append(EvidenceText(card.Id)).Append("\n");
                    any = true;
                }
                if (!any) text.Append("（未放置卡片）\n");
                text.Append("\n");
            }
            text.Append("责任说明\n").Append(ChapterCatalog.ResponsibilityText(State.Draft.Responsibility));
            text.Append("\n\n后续安排\n").Append(State.Draft.FollowUp);
            return text.ToString();
        }

        public string EvidenceText(string id)
        {
            EvidenceCard card = ChapterCatalog.FindEvidence(id);
            if (card == null) return "未知证据";
            if (id != "local_trial" || State.Experiments.Count == 0) return card.Summary;
            StringBuilder text = new StringBuilder(card.Summary);
            foreach (ExperimentRecord experiment in State.Experiments) text.Append("\n").Append(experiment.Summary);
            return text.ToString();
        }

        public string NarrativeFor(string character)
        {
            string report = State.ReportRevision > 0 && State.SubmittedReportRevision == State.ReportRevision ? "你提交的主张是“" + ChapterCatalog.ClaimTitle(State.Draft.Claim) + "”。" : "报告还没有定稿。";
            switch (character)
            {
                case "assistant":
                    return State.Calibrated ? "你把S-17的正偏差消掉了，还保留了操作记录。我愿意一起复核这一步；也请让样本整理的人留在贡献表里。" : State.AssistantCredited ? "你保留了我的样本整理和复核建议。即使今天不签，后来的人也知道可以从哪里继续。" : "我想先把结果送出去，也想学会解释它。请把我整理样本的工作写清楚，别用一句‘团队完成’带过。";
                case "director":
                    return (State.Experiments.Count > 0 ? "你做了" + State.Experiments.Count + "组追加测试，还剩" + State.TimeSlots + "个时段。资源要跟着主张的范围安排。" : "项目的下一轮资源今天就要安排。你可以提交有边界的结论，也可以清楚写下不能承担的部分。") + report;
                case "reviewer":
                    return (HasEvidence("independent_replication") ? "你核对过独立复现，我承认它支持结果。" : "我还没有在你的支持区看到独立来源。") + (State.MinusSignCorrected ? "你纠正了自己的负号，那是一次真实的局部理解。" : "实验验证和推导理解需要分别说明。") + report + "责任说明必须与实际核查一致。";
                default: return "记录保留了提出、执行、复核和决定这四类行为。未确认的部分仍标为未知。";
            }
        }

        public List<string> BranchReview()
        {
            List<string> result = new List<string>();
            foreach (DomainEvent e in State.Events)
            {
                if (e.Action == "draft" || e.Action == "inspect") continue;
                result.Add(e.Description);
            }
            result.Add("未走过的分支：尚未记录。没有其他玩家选择比例。");
            return result;
        }

        private ActionResult Commit(string id, string action, string description, Action mutation, AiMode? mode = null)
        {
            if (HasEvent(id)) return Same(description);
            if (State.Outcome != ChapterOutcome.None) return Fail("本章决定已经保存。阅读可继续，新行动需要新周目。");
            mutation();
            State.Events.Add(new DomainEvent(id, action, description, State.Events.Count, mode ?? State.Collaboration));
            return new ActionResult(true, true, description);
        }

        private void Gain(string id, string source)
        {
            if (ChapterCatalog.FindEvidence(id) == null) throw new ArgumentException("Unknown evidence " + id);
            AddUnique(State.Evidence, id);
            if (!State.EvidenceSources.Exists(delegate(EvidenceSource s) { return s.EvidenceId == id && s.SourceId == source; })) State.EvidenceSources.Add(new EvidenceSource(id, source));
        }
        private void Relate(string character, string fact)
        {
            if (!State.Relationships.Exists(delegate(RelationshipFact r) { return r.CharacterId == character && r.FactId == fact; })) State.Relationships.Add(new RelationshipFact(character, fact));
        }
        private bool Placed(string id, ReportSlot slot) { return HasEvidence(id) && State.Draft.Placements.Exists(delegate(EvidencePlacement p) { return p.EvidenceId == id && p.Slot == slot; }); }
        private void Require(ReportValidation v, string id, ReportSlot slot, string issue) { if (!Placed(id, slot)) v.Issues.Add(issue); }
        private static void AddUnique(List<string> list, string value) { if (!list.Contains(value)) list.Add(value); }
        private static ActionResult Fail(string message) { return new ActionResult(false, false, message); }
        private static ActionResult Same(string message) { return new ActionResult(true, false, message); }
        private static string FixedPercent(int hundredths) { return (hundredths / 100).ToString() + "." + Math.Abs(hundredths % 100).ToString("00") + "%"; }

        private string InspectText(string id)
        {
            switch (id)
            {
                case "access_gate": return "身份确认通过。会议室进入准备状态，必要区域始终可以往返。";
                case "notice_board": return State.Outcome == ChapterOutcome.None ? "今天还有" + State.TimeSlots + "个研究时段。实验、培训与追加复核消耗资源；阅读、思考和查日志不扣时间。" : ChapterCatalog.OutcomeText(State.Outcome);
                case "water_dispenser": return "纸杯旁的便签写着：凌晨的咖啡不能代替水。杯沿尚有水痕，保温杯留在同事下次会回来取的位置。";
                case "observation_window": return "装置重复三周前的关键序列。预测峰位与观测重合；结果受到支持，第三步推导的理解仍是另一件事。";
                case "sample_cabinet": return "抽屉里是编号、封签和批次表。现有样本集中在292—302 K的已验证温区，边界样本稀疏。";
                case "experiment_bench": return State.SensorLocation == SensorPosition.Installed ? "S-17已就位。选择温区与采样安排后，可在明确资源消耗的情况下确认实验。" : "读出槽还空着。S-17在传感器架；取得后应先校准，或明确披露偏差。";
                case "sensor_rack": return State.SensorLocation == SensorPosition.Rack ? "S-17有独立的保护套和双定位销。可以取下；之后架上会留下空位。" : "S-17的支架空着，标签仍在。传感器没有复制。";
                case "recycling_bin": return "作废标签仍能辨认：参考0.00，S-17读数+0.02。这是校准记录的备份，不是理论方案的错误。";
                case "main_terminal": return "维护记录：S-17参考输入0.00，输出+0.02。校准台可施加修正；也可记录误差后使用有明确限制的数据。";
                case "calibration_station": return "参考输入0.00，传感器读数+0.02。校正后读数 = 原读数 + 修正量。一次校准消耗1个时段。";
                case "alarm_panel": return "昨夜边界测试出现稳定正偏差。你确认警报并保留误差记录；确认警报不会自动校准仪器。";
                case "backup_power": return State.PowerOn ? "备用电源已经接入。稳压读数、仪表背光和装置指示灯一致。" : "备用电源尚未接入。按确认可通电，开关和设备状态会一起变化。";
                case "independent_replication": return "你核对了另一套仪器与分析链的来源和摘要。独立复现支持结果可靠，不能代替林致远对第三步的独立理解。";
                case "raw_logs": return State.RawLogsPreserved ? "原始日志已设为不可覆盖，后续复核入口仍开放。" : "原始数据带有仪器、批次、时间和操作者字段。你可以另外确认将它设为不可覆盖。";
                case "old_report": return "旧报告分别列出系统提出、助手整理、研究者核查与负责人授权。一个签名不应抹去实际分工。";
                case "boundary_plot": return "292—302 K有密集观测，外侧主要仍是预测。现有图表不能支持‘所有条件’。";
                case "handwritten_derivation": return State.MinusSignCorrected ? "第三行的负号已经补上，铅笔划痕仍在。局部计算现在成立，整体联系仍未贯通。" : "第三行少了一个负号，第四行因此不成立。这是林致远自己的手稿；旁边是尚未签字的文件。";
                case "annotated_paper": return "400页、60页、12页：解释反复改写，纸边挤满批注。直观模型是近似，不能覆盖全部实验条件。";
                case "communication_terminal": return State.AssistantCredited ? "助手的样本整理与复核建议已写入贡献记录。" : "通讯记录里有助手的样本整理与复核建议。你可以明确确认将这些贡献写入草案。";
                case "bookshelf": return "旧教材停在近似模型的适用范围一节。书脊上的手写年份被摩挲得发亮；这里没有凭空增加的理解分数。";
                case "draft_projection": return BuildProjection();
                case "review_terminal": ReportValidation v = ValidateReport(); return v.Valid ? "当前报告的范围与证据一致。最后决定仍由你确认。" : string.Join("\n", v.Issues.ToArray());
                case "participants": return NarrativeFor("director");
                case "signing_table": return State.Outcome == ChapterOutcome.None ? "签名线仍空着。这里将保留你实际提交的报告；最后确认之前可以返回修改。" : ChapterCatalog.OutcomeText(State.Outcome);
                default: return "记录待整理。";
            }
        }

        private void ValidateLoadedState()
        {
            if (State.SchemaVersion != 1) throw new ArgumentException("存档版本不受支持：" + State.SchemaVersion);
            if (State.TimeSlots < 0 || State.TimeSlots > 6 || State.Samples < 0 || State.Samples > 4) throw new ArgumentException("存档资源超出范围。");
            if (State.Draft == null || State.Draft.Placements == null || State.Events == null || State.Evidence == null || State.EvidenceSources == null || State.Examined == null || State.MasteredOperations == null || State.Tasks == null || State.Relationships == null || State.Experiments == null) throw new ArgumentException("存档缺少必要集合。");
            if (!Enum.IsDefined(typeof(SensorPosition), State.SensorLocation) || !Enum.IsDefined(typeof(AiMode), State.Collaboration) || !Enum.IsDefined(typeof(ChapterOutcome), State.Outcome) || !Enum.IsDefined(typeof(ClaimScope), State.Draft.Claim)) throw new ArgumentException("存档包含无效枚举。");
            HashSet<string> ids = new HashSet<string>();
            foreach (DomainEvent e in State.Events) if (e == null || string.IsNullOrEmpty(e.Id) || !ids.Add(e.Id)) throw new ArgumentException("存档事件ID无效或重复。");
            ids.Clear();
            foreach (string id in State.Evidence) if (ChapterCatalog.FindEvidence(id) == null || !ids.Add(id)) throw new ArgumentException("存档证据无效或重复。");
            ids.Clear();
            foreach (ExperimentRecord r in State.Experiments)
            {
                if (r == null || string.IsNullOrEmpty(r.Id) || !ids.Add(r.Id) || !HasEvent("experiment:" + r.Id)) throw new ArgumentException("存档实验与已提交事件不一致。");
                if (!Enum.IsDefined(typeof(TestRange), r.Range) || !Enum.IsDefined(typeof(SamplingPlan), r.Sampling) || !Enum.IsDefined(typeof(AiMode), r.Mode)) throw new ArgumentException("存档实验配置无效。");
                ExperimentRecord expected = PredictExperiment(r.Range, r.Sampling, r.Mode, r.WasCalibrated, r.ErrorWasDisclosed);
                if (r.TimeCost != expected.TimeCost || r.SampleCost != expected.SampleCost || r.Repeats != expected.Repeats || r.LowerKelvin != expected.LowerKelvin || r.UpperKelvin != expected.UpperKelvin || r.MeasuredCoherenceBasisPoints != expected.MeasuredCoherenceBasisPoints || r.UncertaintyBasisPoints != expected.UncertaintyBasisPoints || r.ResidualBiasBasisPoints != expected.ResidualBiasBasisPoints || r.SupportsLimitedClaim != expected.SupportsLimitedClaim)
                    throw new ArgumentException("存档实验结果与其配置不一致。");
            }
            ids.Clear();
            foreach (EvidencePlacement p in State.Draft.Placements)
                if (p == null || !HasEvidence(p.EvidenceId) || !ids.Add(p.EvidenceId) || !Enum.IsDefined(typeof(ReportSlot), p.Slot)) throw new ArgumentException("存档报告布局无效。");
            foreach (EvidenceSource source in State.EvidenceSources) if (source == null || !HasEvidence(source.EvidenceId) || string.IsNullOrEmpty(source.SourceId)) throw new ArgumentException("存档证据来源无效。");
            foreach (RelationshipFact fact in State.Relationships) if (fact == null || string.IsNullOrEmpty(fact.CharacterId) || string.IsNullOrEmpty(fact.FactId)) throw new ArgumentException("存档人物关系无效。");
            if (State.ReportRevision < 0 || State.SubmittedReportRevision < -1 || State.SubmittedReportRevision > State.ReportRevision) throw new ArgumentException("存档报告版本无效。");
            if (State.Calibrated != HasEvent("sensor_calibrated") || State.PowerOn != HasEvent("power_on") || State.ErrorDisclosed != HasEvent("error_disclosed") || State.MinusSignCorrected != HasEvent("minus_sign_corrected") || State.AssistantCredited != HasEvent("assistant_credit") || State.RawLogsPreserved != HasEvent("raw_logs_preserved")) throw new ArgumentException("存档物件状态与事件记录不一致。");
            SensorPosition expectedPosition = HasEvent("sensor_installed") ? SensorPosition.Installed : HasEvent("sensor_taken") ? SensorPosition.Carried : SensorPosition.Rack;
            if (State.SensorLocation != expectedPosition) throw new ArgumentException("存档传感器位置与事件记录不一致。");
            if (State.Outcome != ChapterOutcome.None && (!HasEvent("chapter_outcome") || State.SubmittedReportRevision != State.ReportRevision || !ValidateReport().Valid || ValidateReport().EligibleOutcome != State.Outcome)) throw new ArgumentException("存档章节结果与报告不一致。");
            if (float.IsNaN(State.SafeX) || float.IsNaN(State.SafeY) || float.IsNaN(State.SafeZ) || float.IsNaN(State.SafeYaw) || float.IsInfinity(State.SafeX) || float.IsInfinity(State.SafeY) || float.IsInfinity(State.SafeZ) || float.IsInfinity(State.SafeYaw)) throw new ArgumentException("存档安全坐标无效。");
        }
    }
}
