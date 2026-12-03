using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SecondPerson.UnityRuntime
{
    [Serializable]
    public sealed class ChapterRoomRegion
    {
        public string id;
        public string displayName;
        public Bounds bounds;
        public Transform safePoint;
    }

    // Scene references and visible consequences. Decisions remain in ChapterModel.
    public sealed class ChapterFlow : MonoBehaviour
    {
        public ReportWorkbench workbench;
        public Transform officeSpawn, titleCamera, titleLookAt, openingCamera, openingLookAt;
        public Transform meetingCamera, meetingLookAt, meetingExit, director, reviewer;
        public TextMesh projectionText, noticeText, signatureText;
        public TextMesh[] poweredDisplays;
        public GameObject sampleTrayClosed, sampleTrayOpen, alarmActive, alarmAcknowledged;
        public ChapterRoomRegion[] rooms = new ChapterRoomRegion[0];

        public ChapterRoomRegion RoomAt(Vector3 position)
        {
            foreach (ChapterRoomRegion room in rooms)
                if (room != null && room.bounds.Contains(position)) return room;
            return null;
        }
        public Vector3 SafePoint(string roomId, Vector3 fallback)
        {
            foreach (ChapterRoomRegion room in rooms)
                if (room != null && room.safePoint && (room.id == roomId || (roomId == "laboratory" && room.id == "lab")))
                    return room.safePoint.position;
            return officeSpawn ? officeSpawn.position : fallback;
        }
        public void Apply(ChapterModel model)
        {
            GameState s = model.State;
            if (sampleTrayClosed) sampleTrayClosed.SetActive(!s.SampleTrayOpened);
            if (sampleTrayOpen) sampleTrayOpen.SetActive(s.SampleTrayOpened);
            if (alarmActive) alarmActive.SetActive(!s.AlarmAcknowledged);
            if (alarmAcknowledged) alarmAcknowledged.SetActive(s.AlarmAcknowledged);
            bool submitted = s.ReportRevision > 0 && s.SubmittedReportRevision == s.ReportRevision;
            if (projectionText) projectionText.text = submitted ? ProjectionSummary(model) : ProjectionPendingText;
            if (noticeText) noticeText.text = Wrap(s.Outcome == ChapterOutcome.None
                ? "今日会议：量子相干材料项目。现有验证继续保留；个人署名需说明核查范围与委托关系。"
                : ChapterCatalog.OutcomeText(s.Outcome), 22);
            if (signatureText) signatureText.text = s.Outcome == ChapterOutcome.None ? "待签文件\n\n签名：________________"
                : s.Outcome == ChapterOutcome.Reserved ? "保留意见已归档\n\n签名：________________\n\n材料保留 · 个人署名延后"
                : "林致远\n\n" + ChapterCatalog.OutcomeTitle(s.Outcome) + "\n\n范围与责任见附页";
            if (poweredDisplays != null) foreach (TextMesh display in poweredDisplays)
                if (display) display.text = s.Outcome == ChapterOutcome.LimitedSignature ? "阶段批准\n边界补测待安排"
                    : s.Outcome == ChapterOutcome.DelegatedSignature ? "验证记录已归档\n后续复核保持开放"
                    : s.Outcome == ChapterOutcome.Reserved ? "原始材料继续开放\n后续授权独立安排"
                    : !s.PowerOn ? "备用供电待接入" : "设备就绪\n追加测试 " + s.Experiments.Count + " 组";
            if (s.Outcome != ChapterOutcome.None)
            {
                Face(director, s.Outcome == ChapterOutcome.Reserved && meetingExit ? meetingExit : meetingLookAt);
                Face(reviewer, s.Outcome == ChapterOutcome.LimitedSignature ? meetingLookAt : signatureText ? signatureText.transform : meetingLookAt);
            }
        }
        static void Face(Transform actor, Transform target)
        {
            if (!actor || !target) return;
            Vector3 forward = target.position - actor.position; forward.y = 0;
            if (forward.sqrMagnitude > .001f) actor.rotation = Quaternion.LookRotation(forward);
        }
        // One fixed seven-line slide; the complete report remains available at the review terminal.
        public const string ProjectionPendingText = "会议报告尚未提交\n主张与责任待确认\n核对支持材料\n说明适用限制\n在投影终端整理草案";
        public const string ProjectionFitSample = "报告第999999版\n主张：已验证范围可靠\n推导：由系统提供\n支持：8份\n限制：8份\n责任：实证核查·委托披露\n全文：评审终端";
        public static string ProjectionSummary(ChapterModel model)
        {
            ReportDraft draft = model.State.Draft;
            string claim;
            switch (draft.Claim)
            {
                case ClaimScope.VerifiedResult: claim = "主张：已验证范围可靠\n推导：由系统提供"; break;
                case ClaimScope.LimitedRange: claim = "主张：仅本轮验证范围\n依据：校准后重复实验"; break;
                case ClaimScope.UniversalTheory: claim = "主张：独立证明理论\n范围：声称全部条件"; break;
                default: claim = "主张：明确保留意见\n决定：延后个人署名"; break;
            }
            int support = 0, limitations = 0;
            foreach (EvidencePlacement placement in draft.Placements)
            {
                if (placement.Slot == ReportSlot.Support) support++;
                else if (placement.Slot == ReportSlot.Limitations) limitations++;
            }
            string responsibility;
            switch (draft.Responsibility)
            {
                case "verified_delegation": responsibility = "实证核查·委托披露"; break;
                case "limited_verification": responsibility = "仅限本轮范围"; break;
                case "reserve": responsibility = "保存原始材料"; break;
                case "complete_theory": responsibility = "独立证明理论"; break;
                default: responsibility = "尚未选择"; break;
            }
            return "报告第" + model.State.ReportRevision + "版\n" + claim
                + "\n支持：" + support + "份\n限制：" + limitations + "份"
                + "\n责任：" + responsibility + "\n全文：评审终端";
        }
        static string Wrap(string value, int width)
        {
            StringBuilder result = new StringBuilder(); int column = 0;
            foreach (char c in value)
            {
                result.Append(c);
                if (c == '\n') column = 0;
                else if (++column >= width) { result.Append('\n'); column = 0; }
            }
            return result.ToString();
        }
    }
}
