using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using SecondPerson;
using SecondPerson.UnityRuntime;

static class WorkspaceTests
{
    static int checks;
    static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    static void Reject(Action action, string message)
    {
        checks++;
        try { action(); } catch (ArgumentException) { return; }
        throw new Exception(message);
    }
    public static int Main()
    {
        try
        {
            ChapterModel model = new ChapterModel(); model.RecordOpening();
            ReportWorkspaceState partial = ReportWorkspaceState.FromDraft(model.State);
            partial.Placements.Add(new EvidencePlacement("derivation_gap", ReportSlot.Limitations));
            partial.Claim = ClaimScope.Reservation; partial.ClaimChosen = true;
            partial.Validate(model.State);
            Check(model.State.ReportRevision == 0 && model.State.Draft.Placements.Count == 0, "partial arrangement must not invent a confirmed domain draft");
            JavaScriptSerializer json = new JavaScriptSerializer();
            ReportWorkspaceState restored = json.Deserialize<ReportWorkspaceState>(json.Serialize(partial));
            restored.Validate(model.State);
            Check(restored.ClaimChosen && !restored.ResponsibilityChosen && restored.Placements.Count == 1, "partial choices and placements survive JSON");
            partial.Placements.Add(new EvidencePlacement("derivation_gap", ReportSlot.Support));
            Reject(delegate { partial.Validate(model.State); }, "duplicate card accepted"); partial.Placements.RemoveAt(1);
            partial.Placements.Add(new EvidencePlacement("independent_replication", ReportSlot.Support));
            Reject(delegate { partial.Validate(model.State); }, "unowned card accepted"); partial.Placements.RemoveAt(1);
            partial.ResponsibilityChosen = true;
            Reject(delegate { partial.Validate(model.State); }, "chosen draft with no committed domain version accepted");
            model.Inspect("raw_logs"); model.PreserveRawLogs();
            var cards = new List<EvidencePlacement> { new EvidencePlacement("derivation_gap", ReportSlot.Limitations), new EvidencePlacement("operation_trace", ReportSlot.Responsibility) };
            Check(model.SetReport(ClaimScope.Reservation, "reserve", cards).Success, "set report");
            ReportWorkspaceState complete = ReportWorkspaceState.FromDraft(model.State); complete.Validate(model.State);
            Check(complete.ClaimChosen && complete.ResponsibilityChosen && complete.ModelRevision == 1, "confirmed draft flags");
            complete.Placements[0].Slot = ReportSlot.Support;
            Check(model.State.Draft.Placements[0].Slot == ReportSlot.Limitations, "workspace capture aliases domain cards");
            Reject(delegate { complete.Validate(model.State); }, "changed workspace masqueraded as persisted domain layout");
            complete = ReportWorkspaceState.FromDraft(model.State);
            var decodedState = json.Deserialize<GameState>(json.Serialize(model.State)); new ChapterModel(decodedState);
            json.Deserialize<ReportWorkspaceState>(json.Serialize(complete)).Validate(decodedState);
            Check(decodedState.ReportRevision == 1 && decodedState.SubmittedReportRevision == -1, "save roundtrip submitted an unsubmitted report");
            Check(model.SubmitReport().Valid, "submit valid C report");
            Check(model.Finish(ChapterOutcome.Reserved).Success, "finish valid C report");
            ReportWorkspaceState.FromDraft(model.State).Validate(model.State);
            ChapterModel other = new ChapterModel(); other.RecordOpening(); other.SetReport(ClaimScope.Reservation, "reserve", cards); other.SetReport(ClaimScope.Reservation, "reserve", cards);
            Reject(delegate { complete.Validate(other.State); }, "stale workspace revision accepted");
            Console.WriteLine("RESULT: " + checks + " report-workspace checks passed; 0 failed.");
            Console.WriteLine("SCOPE: standalone .NET serialization, partial draft ownership/revision checks and domain consistency; not Unity physical save, UI drag/drop or real gameplay.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
