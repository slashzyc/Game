// External Editor probe. It reads UI/state but performs every interaction through ChapterInputDriver.
// Load ChapterInputDriver.Run("snapshot", "{}") first; no gameplay methods are invoked here.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SecondPerson;
using SecondPerson.UnityRuntime;

internal static class AcceptanceReportDriver
{
    
    static LabSession session;
    static ReportWorkbench board;
    static string evidenceDirectory;
    static readonly List<object> operations = new List<object>();
    static readonly List<object> screenshots = new List<object>();
    static int screenshotIndex;

    public static async Task<object> Run(string operation, string arguments)
    {
        AcceptanceRun.RequireEnabled(); if (!Application.isPlaying) throw new InvalidOperationException("A running owner-controlled Play session is required.");
        session = UnityEngine.Object.FindFirstObjectByType<LabSession>();
        if (!session || !session.chapter || !session.chapter.workbench) throw new InvalidOperationException("Open the full chapter scene through its normal entry first.");
        board = session.chapter.workbench;
        JObject args = string.IsNullOrWhiteSpace(arguments) ? new JObject() : JObject.Parse(arguments);
        if (operation == "snapshot") return Snapshot();
        if (!board.IsOpen) throw new InvalidOperationException("Open the report via a normal journal or meeting interaction first.");
        evidenceDirectory = Path.Combine(AcceptanceRun.RunDirectory,"Reports", "report-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(evidenceDirectory);
        operations.Clear(); screenshots.Clear(); screenshotIndex = 0;
        object before = Snapshot(); string result = "failed", failure = null;
        DateTime started = DateTime.UtcNow;
        try
        {
            switch (operation)
            {
                case "choose-claim": await ChooseClaim((string)args["value"]); break;
                case "choose-responsibility": await ChooseResponsibility((string)args["value"]); break;
                case "place": await Place((string)args["evidenceId"], (ReportSlot)Enum.Parse(typeof(ReportSlot), (string)args["slot"], true), (string)args["method"] == "drag"); break;
                case "click-label": await ClickLabel((string)args["label"], (bool?)args["prefix"] ?? false); break;
                case "overclaim": await Overclaim(); break;
                case "scenario": await Scenario(((string)args["route"] ?? "C").ToUpperInvariant(), (bool?)args["overclaim"] ?? true, (bool?)args["submit"] ?? false); break;
                case "finish": await Finish(((string)args["route"] ?? "C").ToUpperInvariant()); break;
                case "capture": await Capture((string)args["label"] ?? "report"); break;
                default: throw new ArgumentException("Use snapshot, choose-claim, choose-responsibility, place, click-label, overclaim, scenario, finish or capture.");
            }
            result = "passed";
        }
        catch (Exception exception)
        {
            failure = exception.ToString();
            try { await Capture("failure"); } catch (Exception captureFailure) { screenshots.Add(new { error = captureFailure.Message }); }
        }
        var evidence = new { operation, arguments, result, failure, startedUtc = started.ToString("O"), finishedUtc = DateTime.UtcNow.ToString("O"),
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path, editorVersion = Application.unityVersion,
            scope = "Windows Player engine-virtual UI input via cross-frame MouseState/KeyboardState in ChapterInputDriver. No onClick.Invoke, ExecuteEvents, transform, Phase or Model mutations. Only the observed operations listed here are verified.",
            before, after = Snapshot(), operations = operations.ToArray(), screenshots = screenshots.ToArray() };
        string file = Path.Combine(evidenceDirectory, "result.json");
        File.WriteAllText(file, JsonConvert.SerializeObject(evidence, Formatting.Indented));
        return new { result, failure, evidence = file, operations = operations.Count, screenshots = screenshots.ToArray(), after = Snapshot() };
    }
    static object Snapshot()
    {
        var state = session.Model.State;
        return new { frame = Time.frameCount, phase = session.Phase.ToString(), reportOpen = board.IsOpen, modalOpen = board.modal.activeSelf,
            modalTitle = board.modalTitle.text, modalBody = board.modalBody.text, status = board.statusText.text,
            resources = new { time = state.TimeSlots, samples = state.Samples }, reportRevision = state.ReportRevision,
            submittedRevision = state.SubmittedReportRevision, outcome = state.Outcome.ToString(), collaboration = state.Collaboration.ToString(),
            claim = state.Draft.Claim.ToString(), responsibility = state.Draft.Responsibility,
            placements = state.Draft.Placements.Select(p => new { id = p.EvidenceId, slot = p.Slot.ToString() }).ToArray(),
            displayedPlacements = board.GetComponentsInChildren<EvidenceDragCard>().Where(c => !c.onShelf && !string.IsNullOrEmpty(c.evidenceId)).Select(c => new { id = c.evidenceId, slot = c.slot.ToString() }).ToArray(),
            selectedClaimText = board.claimText.text, selectedResponsibilityText = board.responsibilityText.text,
            ownedEvidence = state.Evidence.ToArray(), eventIds = state.Events.Select(e => e.Id).ToArray(),
            allowSubmission = board.AllowSubmission, allowFinish = board.AllowFinish,
            buttons = board.GetComponentsInChildren<Button>().Where(b => b.gameObject.activeInHierarchy)
                .Select(b => new { label = Label(b), interactable = b.interactable, rect = Box((RectTransform)b.transform).ToString() }).ToArray() };
    }
    static async Task<object> Input(string command, object arguments)
    {
        string json = JsonConvert.SerializeObject(arguments);
        object output = await AcceptanceInputDriver.Run(command,json);
        JObject record = JObject.FromObject(output);
        operations.Add(new { command, arguments, outcome = (string)record["outcome"], inputPath = (string)record["inputPath"],
            before = record.SelectToken("before.sample"), after = record.SelectToken("after.sample"), performedActions = record["performedActions"] });
        return output;
    }
    static async Task Wait(int frames = 4) { await Input("wait", new { frames }); }
    static string Label(Button button) { var text = button.GetComponentInChildren<TMP_Text>(true); return text ? text.text : button.name; }
    static Rect Box(RectTransform rect)
    {
        Vector3[] corners = new Vector3[4]; rect.GetWorldCorners(corners);
        Canvas canvas = rect.GetComponentInParent<Canvas>(); Camera camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 low = RectTransformUtility.WorldToScreenPoint(camera, corners[0]), high = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
    }
    static bool Visible(RectTransform rect, out Vector2 point)
    {
        Rect area = Box(rect); point = area.center;
        if (!new Rect(0, 0, Screen.width, Screen.height).Contains(point)) return false;
        foreach (ScrollRect scroll in rect.GetComponentsInParent<ScrollRect>())
            if (scroll.viewport && !Box(scroll.viewport).Contains(point)) return false;
        return true;
    }
    static async Task<Vector2> EnsureVisible(RectTransform rect)
    {
        float amount = 1; int lastDirection = 0; // Input System normalizes a wheel tick to 1; raw 120 is not one tick.
        for (int i = 0; i < 40; i++)
        {
            Vector2 point;
            if (Visible(rect, out point)) return point;
            ScrollRect scroll = rect.GetComponentInParent<ScrollRect>();
            if (!scroll || !scroll.viewport) throw new InvalidOperationException("Target is outside the screen and has no player-scrollable viewport: " + rect.name);
            Rect viewport = Box(scroll.viewport); Rect target = Box(rect);
            if (target.center.x < viewport.xMin || target.center.x > viewport.xMax) throw new InvalidOperationException("Horizontal UI overflow: " + rect.name);
            int direction = target.center.y < viewport.yMin ? -1 : 1;
            if (lastDirection != 0 && lastDirection != direction) amount = Mathf.Max(.015625f, amount / 2);
            lastDirection = direction;
            await Input("scroll", new { x = viewport.center.x, y = viewport.center.y, dx = 0, dy = direction * amount });
            await Input("wait", new { seconds = .12f });
            operations.Add(new { assertion = "wheel scroll geometry", attempt = i, target = rect.name,
                viewport = viewport.ToString(), targetBefore = target.ToString(), targetAfter = Box(rect).ToString(),
                rawWheelDelta = direction * amount, scrollSensitivity = scroll.scrollSensitivity,
                normalizedPosition = scroll.verticalNormalizedPosition });
        }
        throw new InvalidOperationException("Could not bring the target into view using the actual mouse wheel: " + rect.name);
    }
    static async Task Click(Button button)
    {
        if (!button || !button.gameObject.activeInHierarchy || !button.interactable) throw new InvalidOperationException("Required UI button is missing or disabled.");
        Vector2 position = await EnsureVisible((RectTransform)button.transform);
        await Input("click-point", new { x = position.x, y = position.y }); await Wait();
    }
    static async Task ClickLabel(string label, bool prefix = false)
    {
        Transform container = board.modal.activeSelf ? board.modal.transform : board.transform;
        var buttons = container.GetComponentsInChildren<Button>().Where(b => b.gameObject.activeInHierarchy && b.interactable && !b.GetComponent<EvidenceDragCard>()
            && (prefix ? Label(b).StartsWith(label, StringComparison.Ordinal) : Label(b) == label)).ToArray();
        if (buttons.Length != 1) throw new InvalidOperationException("Expected one report button: " + label + "; found " + buttons.Length);
        await Click(buttons[0]);
    }
    static async Task ChooseClaim(string value)
    {
        ClaimScope claim = (ClaimScope)Enum.Parse(typeof(ClaimScope), value, true);
        await Click(board.claimButton); await ClickLabel(ChapterCatalog.ClaimTitle(claim));
        Require(session.Model.State.Draft.Claim == claim || session.Model.State.ReportRevision == 0, "Claim button did not record the explicit choice.");
    }
    static async Task ChooseResponsibility(string value)
    {
        string prefix = value == "reserve" ? "延后个人署名，保存材料" : value == "verified_delegation" ? "核查实证，披露委托"
            : value == "limited_verification" ? "限定验证责任与补测条件" : value == "complete_theory" ? "声称已独立证明完整理论" : throw new ArgumentException("Unknown responsibility.");
        await Click(board.responsibilityButton); await ClickLabel(prefix, true);
    }
    static EvidenceDragCard Card(string id, bool shelf)
    {
        var matches = board.GetComponentsInChildren<EvidenceDragCard>().Where(c => c.gameObject.activeInHierarchy && c.evidenceId == id && c.onShelf == shelf && !c.isSlot).ToArray();
        if (matches.Length != 1) throw new InvalidOperationException("Expected one acquired UI card " + id + "; found " + matches.Length);
        return matches[0];
    }
    static Vector2 SlotHeader(ReportSlot slot)
    {
        var target = board.GetComponentsInChildren<EvidenceDragCard>().Single(c => c.gameObject.activeInHierarchy && c.isSlot && c.slot == slot && c.transform.name == ReportWorkbench.SlotTitle(slot));
        Rect box = Box((RectTransform)target.transform);
        Vector2 point = new Vector2(box.center.x, box.yMin + box.height * .925f);
        if (!new Rect(0, 0, Screen.width, Screen.height).Contains(point)) throw new InvalidOperationException("Slot is offscreen.");
        return point;
    }
    static async Task Place(string id, ReportSlot slot, bool drag)
    {
        EvidenceDragCard card = Card(id, true);
        Vector2 from = await EnsureVisible((RectTransform)card.transform), to = SlotHeader(slot);
        if (drag) await Input("drag", new { fromX = from.x, fromY = from.y, toX = to.x, toY = to.y, frames = 16 });
        else { await Click(card.GetComponent<Button>()); await Input("click-point", new { x = to.x, y = to.y }); }
        await Wait();
        var placed = Card(id, false); Require(placed.slot == slot, "Card did not reach the selected slot through actual pointer input.");
        operations.Add(new { assertion = "card placed", id, slot = slot.ToString(), method = drag ? "cross-frame drag" : "card click then slot click", frame = Time.frameCount });
    }
    static async Task Overclaim()
    {
        int time = session.Model.State.TimeSlots, samples = session.Model.State.Samples;
        await ChooseClaim("UniversalTheory"); await ChooseResponsibility("complete_theory");
        await Click(board.validateButton);
        Require(board.modal.activeSelf && board.modalBody.text.Contains("没有完整理论的独立推导"), "Overclaim did not show its concrete evidentiary gap.");
        Require(session.Model.State.Outcome == ChapterOutcome.None, "Rejected overclaim produced an outcome.");
        Require(session.Model.State.TimeSlots == time && session.Model.State.Samples == samples, "Report editing consumed research resources.");
        await Capture("overclaim-specific-gaps");
        operations.Add(new { assertion = "overclaim rejected with specific gap and no resource loss", frame = Time.frameCount, actualFeedback = board.modalBody.text });
        await ClickLabel("返回整理");
    }
    static async Task Scenario(string route, bool overclaim, bool submit)
    {
        if (route != "A" && route != "B" && route != "C") throw new ArgumentException("Route must be A, B or C.");
        if (overclaim) await Overclaim();
        await ChooseClaim(route == "A" ? "VerifiedResult" : route == "B" ? "LimitedRange" : "Reservation");
        await ChooseResponsibility(route == "A" ? "verified_delegation" : route == "B" ? "limited_verification" : "reserve");
        var desired = new Dictionary<string, ReportSlot> { { "derivation_gap", ReportSlot.Limitations }, { "operation_trace", ReportSlot.Responsibility } };
        if (route == "A") { desired.Add("observed_fit", ReportSlot.Support); desired.Add("independent_replication", ReportSlot.Support); desired.Add("boundary_limit", ReportSlot.Limitations); }
        if (route == "B") { desired.Add("local_trial", ReportSlot.Support); desired.Add("boundary_limit", ReportSlot.Limitations);
            if (session.Model.State.Experiments.Any(e => !e.WasCalibrated)) desired.Add("sensor_error", ReportSlot.Limitations); }
        string[] previousCards = board.GetComponentsInChildren<EvidenceDragCard>().Where(c => !c.onShelf && !string.IsNullOrEmpty(c.evidenceId)).Select(c => c.evidenceId).ToArray();
        foreach (string previous in previousCards)
            if (!desired.ContainsKey(previous)) await Click(Card(previous, false).removeButton);
        bool dragged = false;
        foreach (var pair in desired) { await Place(pair.Key, pair.Value, !dragged); dragged = true; }
        await Capture("assembled-" + route);
        await Click(board.validateButton);
        Require(board.modal.activeSelf && board.modalTitle.text == "报告范围与证据一致", "Expected valid report; actual: " + board.modalBody.text);
        await Capture("validated-" + route); await ClickLabel("返回整理");
        if (submit)
        {
            Require(board.AllowSubmission, "This UI was opened outside a physical meeting submission point.");
            await Click(board.submitButton);
            Require(session.Model.State.ReportRevision > 0 && session.Model.State.SubmittedReportRevision == session.Model.State.ReportRevision, "Report was not submitted through the UI.");
            Require(board.projectionText.text.Contains(ChapterCatalog.ClaimTitle(session.Model.State.Draft.Claim)), "Projection does not quote the actual claim.");
            await Capture("submitted-" + route);
        }
        else if (!board.AllowSubmission) Require(!board.submitButton.interactable, "Remote journal allowed formal submission.");
    }
    static async Task Finish(string route)
    {
        int index = route == "A" ? 0 : route == "B" ? 1 : route == "C" ? 2 : throw new ArgumentException("Route must be A, B or C.");
        ChapterOutcome expected = index == 0 ? ChapterOutcome.DelegatedSignature : index == 1 ? ChapterOutcome.LimitedSignature : ChapterOutcome.Reserved;
        Require(board.AllowFinish, "Final decision must be opened at the physical signing table.");
        await Click(board.finishButtons[index]); await Capture("confirmation-" + route);
        await ClickLabel("确认" + ChapterCatalog.OutcomeTitle(expected));
        DateTime deadline = DateTime.UtcNow.AddSeconds(22);
        while (session.Model.State.Outcome == ChapterOutcome.None && DateTime.UtcNow < deadline)
        {
            await Wait(10);
            if (session.Phase == InputPhase.Explore) break;
        }
        Require(session.Model.State.Outcome == expected, "Physical finalization did not complete; current feedback: " + session.view.toast.text);
        Require(session.Model.State.Events.Count(e => e.Id == "chapter_outcome") == 1, "Ending did not commit exactly once.");
        await Capture("ending-" + route);
        operations.Add(new { assertion = "normal UI confirmation and physical contact produced expected outcome", expected = expected.ToString(), frame = Time.frameCount });
    }
    static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    static async Task Capture(string label)
    {
        string safe = new string(label.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray());
        string file = Path.Combine(evidenceDirectory, (++screenshotIndex).ToString("00") + "-" + safe + ".png");
        AcceptanceRun.CapturePendingUntilFrame=Time.frameCount+12;ScreenCapture.CaptureScreenshot(file); await Wait(5);
        DateTime until = DateTime.UtcNow.AddSeconds(8);
        while ((!File.Exists(file) || new FileInfo(file).Length == 0) && DateTime.UtcNow < until) await Wait(2);
        Require(File.Exists(file) && new FileInfo(file).Length > 0, "Game View capture was not written.");
        screenshots.Add(new { path = file, bytes = new FileInfo(file).Length, frame = Time.frameCount, width = Screen.width, height = Screen.height, source = "actual Windows Player composed frame with report UI" });
    }
}
