using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using SecondPerson;

internal static class DomainTests
{
    private static int assertions;
    private static int cases;

    private static void Check(bool value, string message)
    {
        assertions++;
        if (!value) throw new Exception("FAIL: " + message);
    }
    private static void Case(string name, Action test)
    {
        test(); cases++;
        Console.WriteLine("PASS " + name);
    }
    private static List<EvidencePlacement> Layout(ClaimScope claim)
    {
        List<EvidencePlacement> cards = new List<EvidencePlacement>();
        cards.Add(new EvidencePlacement("derivation_gap", ReportSlot.Limitations));
        cards.Add(new EvidencePlacement("operation_trace", ReportSlot.Responsibility));
        if (claim == ClaimScope.VerifiedResult)
        {
            cards.Add(new EvidencePlacement("observed_fit", ReportSlot.Support));
            cards.Add(new EvidencePlacement("independent_replication", ReportSlot.Support));
            cards.Add(new EvidencePlacement("boundary_limit", ReportSlot.Limitations));
        }
        if (claim == ClaimScope.LimitedRange)
        {
            cards.Add(new EvidencePlacement("local_trial", ReportSlot.Support));
            cards.Add(new EvidencePlacement("boundary_limit", ReportSlot.Limitations));
        }
        return cards;
    }
    private static ChapterModel Fresh()
    {
        ChapterModel model = new ChapterModel();
        Check(model.RecordOpening().Success, "opening");
        return model;
    }
    private static void PrepareDevice(ChapterModel model, AiMode mode, bool calibrate)
    {
        Check(model.Inspect("calibration_station").Success, "read calibration");
        Check(model.TakeSensor().Success, "take sensor");
        if (calibrate) Check(model.Calibrate(mode, -2).Success, "calibrate");
        else Check(model.DiscloseError().Success, "disclose");
        Check(model.InstallSensor().Success, "install");
        Check(model.EnablePower().Success, "power");
    }
    private static void PrepareA(ChapterModel model)
    {
        model.Inspect("raw_logs"); model.Inspect("independent_replication"); model.Inspect("boundary_plot");
        Check(model.SetReport(ClaimScope.VerifiedResult, "verified_delegation", Layout(ClaimScope.VerifiedResult)).Success, "set A");
    }
    private static void PrepareC(ChapterModel model)
    {
        model.Inspect("raw_logs"); model.PreserveRawLogs();
        Check(model.SetReport(ClaimScope.Reservation, "reserve", Layout(ClaimScope.Reservation)).Success, "set C");
    }
    private static void Finish(ChapterModel model, ChapterOutcome outcome)
    {
        Check(model.SubmitReport().Valid, "submit valid report");
        Check(model.Finish(outcome).Success, "normal finish");
        Check(model.State.Outcome == outcome, "outcome stored");
        int events = model.State.Events.Count;
        ActionResult replay = model.Finish(outcome);
        Check(replay.Success && !replay.Changed && events == model.State.Events.Count, "finish idempotent");
    }

    public static int Main()
    {
        try
        {
            Case("catalogue_has_24_hotspots_and_8_distinct_cards", delegate
            {
                Check(ChapterCatalog.HotspotIds.Length == 24, "24 hotspots");
                Check(new HashSet<string>(ChapterCatalog.HotspotIds).Count == 24, "unique hotspots");
                Check(ChapterCatalog.Evidence.Length == 8, "8 evidence");
                HashSet<string> ids = new HashSet<string>();
                foreach (EvidenceCard card in ChapterCatalog.Evidence) Check(ids.Add(card.Id), "unique evidence");
            });
            Case("all_inspections_free_idempotent_and_no_implicit_choices", delegate
            {
                ChapterModel model = Fresh();
                foreach (string id in ChapterCatalog.HotspotIds)
                {
                    Check(model.Inspect(id).Success, "inspect " + id);
                    int eventCount = model.State.Events.Count;
                    int evidenceCount = model.State.Evidence.Count;
                    Check(!model.Inspect(id).Changed && model.State.Events.Count == eventCount && model.State.Evidence.Count == evidenceCount, "idempotent " + id);
                }
                Check(model.State.TimeSlots == 6 && model.State.Samples == 4, "reading free");
                Check(!model.State.MinusSignCorrected && !model.State.AssistantCredited && !model.State.RawLogsPreserved, "observe != mutate");
                Check(model.State.SensorLocation == SensorPosition.Rack && !model.State.PowerOn, "observe != take/power");
            });
            foreach (AiMode mode in Enum.GetValues(typeof(AiMode)))
            {
                AiMode selected = mode;
                Case("route_A_" + mode, delegate
                {
                    ChapterModel model = Fresh(); model.SetCollaboration(selected); PrepareA(model);
                    Check(!model.Finish(ChapterOutcome.DelegatedSignature).Success, "must submit before signing");
                    Finish(model, ChapterOutcome.DelegatedSignature);
                    Check(model.State.TimeSlots == 6, "A can honestly use existing evidence");
                });
                Case("route_B_" + mode, delegate
                {
                    ChapterModel model = Fresh(); PrepareDevice(model, selected, true);
                    Check(model.RunExperiment(TestRange.Core, SamplingPlan.Repeated, selected, "route-b").Success, "run B");
                    Check(model.SetReport(ClaimScope.LimitedRange, "limited_verification", Layout(ClaimScope.LimitedRange)).Success, "set B");
                    Finish(model, ChapterOutcome.LimitedSignature);
                    Check(model.State.TimeSlots == 3 && model.State.Samples == 2, "B exact cost across modes");
                });
                Case("route_C_" + mode, delegate
                {
                    ChapterModel model = Fresh(); model.SetCollaboration(selected); PrepareC(model);
                    Finish(model, ChapterOutcome.Reserved);
                    Check(model.State.TimeSlots == 6, "C free");
                });
            }
            Case("determinism_ai_independence_and_configuration_effects", delegate
            {
                foreach (TestRange range in Enum.GetValues(typeof(TestRange)))
                    foreach (SamplingPlan sampling in Enum.GetValues(typeof(SamplingPlan)))
                        foreach (bool calibrated in new bool[] { false, true })
                        {
                            ExperimentRecord first = ChapterModel.PredictExperiment(range, sampling, AiMode.Delegate, calibrated, true);
                            foreach (AiMode mode in Enum.GetValues(typeof(AiMode)))
                            {
                                ExperimentRecord next = ChapterModel.PredictExperiment(range, sampling, mode, calibrated, true);
                                Check(first.MeasuredCoherenceBasisPoints == next.MeasuredCoherenceBasisPoints && first.UncertaintyBasisPoints == next.UncertaintyBasisPoints && first.TimeCost == next.TimeCost && first.SupportsLimitedClaim == next.SupportsLimitedClaim, "mode does not affect truth or cost");
                            }
                        }
                ExperimentRecord core = ChapterModel.PredictExperiment(TestRange.Core, SamplingPlan.Single, AiMode.Explain, true, true);
                ExperimentRecord wide = ChapterModel.PredictExperiment(TestRange.Extended, SamplingPlan.Single, AiMode.Explain, true, true);
                ExperimentRecord repeated = ChapterModel.PredictExperiment(TestRange.Core, SamplingPlan.Repeated, AiMode.Explain, true, true);
                Check(core.LowerKelvin != wide.LowerKelvin && core.TimeCost != wide.TimeCost && core.MeasuredCoherenceBasisPoints != wide.MeasuredCoherenceBasisPoints, "range affects coverage cost and result");
                Check(core.UncertaintyBasisPoints > repeated.UncertaintyBasisPoints && core.SampleCost < repeated.SampleCost && core.Repeats < repeated.Repeats, "sampling affects uncertainty cost and count");
                Check(!core.SupportsLimitedClaim && repeated.SupportsLimitedClaim, "repeated scope support");
            });
            Case("transaction_replay_does_not_consume_resources", delegate
            {
                ChapterModel model = Fresh(); PrepareDevice(model, AiMode.Delegate, true);
                ActionResult first = model.RunExperiment(TestRange.Core, SamplingPlan.Repeated, AiMode.Delegate, "confirmed-1");
                int time = model.State.TimeSlots; int samples = model.State.Samples; int events = model.State.Events.Count;
                ActionResult twice = model.RunExperiment(TestRange.Core, SamplingPlan.Repeated, AiMode.Delegate, "confirmed-1");
                Check(first.Success && twice.Success && !twice.Changed, "replayed successfully");
                Check(model.State.TimeSlots == time && model.State.Samples == samples && model.State.Events.Count == events && model.State.Experiments.Count == 1, "no duplicate side effects");
                Check(!model.RunExperiment(TestRange.Extended, SamplingPlan.Repeated, AiMode.Delegate, "confirmed-1").Success, "conflicting transaction rejected");
                Check(model.RunExperiment(TestRange.Core, SamplingPlan.Repeated, AiMode.Delegate, "confirmed-2").Success, "intentional repeat allowed");
                Check(model.State.Experiments[0].Summary == model.State.Experiments[1].Summary, "repeat actually reproduces");
                Check(!model.Calibrate(AiMode.Delegate, -2).Changed, "calibration idempotent");
                Check(!model.TakeSensor().Changed && !model.InstallSensor().Changed && !model.EnablePower().Changed, "world action idempotence");
            });
            Case("resource_exhaustion_keeps_three_honest_paths", delegate
            {
                ChapterModel model = Fresh(); PrepareDevice(model, AiMode.Independent, true);
                Check(model.RunExperiment(TestRange.Extended, SamplingPlan.Repeated, AiMode.Independent, "wide").Success, "wide repeat");
                Check(model.RunExperiment(TestRange.Core, SamplingPlan.Repeated, AiMode.Independent, "core").Success, "core repeat");
                Check(model.State.TimeSlots == 0 && model.State.Samples == 0, "all resources spent");
                Check(!model.RunExperiment(TestRange.Core, SamplingPlan.Single, AiMode.Independent, "no-budget").Success, "cannot overspend");
                Check(model.State.TimeSlots == 0 && model.State.Samples == 0, "no negative resources");
                Check(model.SetReport(ClaimScope.LimitedRange, "limited_verification", Layout(ClaimScope.LimitedRange)).Success && model.ValidateReport().Valid, "B remains available");
                PrepareA(model); Check(model.ValidateReport().Valid, "A remains available");
                PrepareC(model); Check(model.ValidateReport().Valid, "C remains available");
                Finish(model, ChapterOutcome.Reserved);
            });
            Case("delegation_then_review_learns_but_guessing_does_not", delegate
            {
                ChapterModel model = Fresh(); model.Inspect("calibration_station"); model.TakeSensor();
                Check(!model.Calibrate(AiMode.Independent, 2).Success, "wrong sign fails");
                Check(model.State.TimeSlots == 6 && model.State.MasteredOperations.Count == 0 && !model.State.Calibrated, "guess does not learn or spend");
                Check(model.Calibrate(AiMode.Delegate, -2).Success && model.State.MasteredOperations.Count == 0, "delegated operation is not mastery");
                Check(!model.ReviewOperation("calibration", 0).Success && !model.HasMastered("calibration"), "wrong review not mastery");
                Check(model.ReviewOperation("calibration", 1).Success && model.HasMastered("calibration"), "later review learns");
                int time = model.State.TimeSlots;
                Check(!model.ReviewOperation("calibration", 1).Changed && model.State.TimeSlots == time, "review idempotent");
            });
            Case("overclaims_and_missing_evidence_get_specific_gaps", delegate
            {
                ChapterModel model = Fresh(); model.Inspect("raw_logs");
                model.SetReport(ClaimScope.VerifiedResult, "verified_delegation", Layout(ClaimScope.Reservation));
                ReportValidation v = model.ValidateReport();
                Check(!v.Valid && v.Issues.Exists(delegate(string issue) { return issue.Contains("独立复现"); }), "specific independent-source gap");
                model.SetReport(ClaimScope.UniversalTheory, "complete_theory", Layout(ClaimScope.Reservation));
                v = model.ValidateReport();
                Check(!v.Valid && v.Issues.Exists(delegate(string issue) { return issue.Contains("完整理论"); }), "theory overclaim rejected");
                model.Inspect("handwritten_derivation"); model.CorrectMinusSign();
                Check(!model.ValidateReport().Valid, "local sign not full theory");
                Check(!model.Finish(ChapterOutcome.DelegatedSignature).Success, "invalid report cannot finish");
                List<EvidencePlacement> forged = Layout(ClaimScope.Reservation); forged.Add(new EvidencePlacement("local_trial", ReportSlot.Support));
                Check(!model.SetReport(ClaimScope.LimitedRange, "limited_verification", forged).Success, "unowned cards rejected");
            });
            Case("uncalibrated_results_require_disclosure_and_cannot_support_new_claim", delegate
            {
                ChapterModel model = Fresh(); model.TakeSensor();
                Check(!model.InstallSensor().Success, "installation requires known state");
                model.Inspect("recycling_bin"); model.DiscloseError(); model.InstallSensor(); model.EnablePower();
                ActionResult r = model.RunExperiment(TestRange.Core, SamplingPlan.Repeated, AiMode.Hint, "uncalibrated");
                Check(r.Success && r.Experiment.ResidualBiasBasisPoints == 200 && !r.Experiment.SupportsLimitedClaim, "unfixed bias preserved");
                model.SetReport(ClaimScope.LimitedRange, "limited_verification", Layout(ClaimScope.LimitedRange));
                ReportValidation v = model.ValidateReport();
                Check(!v.Valid && v.Issues.Exists(delegate(string issue) { return issue.Contains("校准后的重复采样"); }), "new claim requires valid repetition");
                model.Calibrate(AiMode.Hint, -2);
                Check(model.RunExperiment(TestRange.Core, SamplingPlan.Repeated, AiMode.Hint, "calibrated").Success, "can remediate");
                Check(!model.ValidateReport().Valid, "old biased result must still be disclosed");
                List<EvidencePlacement> layout = Layout(ClaimScope.LimitedRange); layout.Add(new EvidencePlacement("sensor_error", ReportSlot.Limitations));
                model.SetReport(ClaimScope.LimitedRange, "limited_verification", layout);
                Check(model.ValidateReport().Valid, "honest new and old record support B");
            });
            Case("report_edit_requires_resubmission_and_layout_is_copied", delegate
            {
                ChapterModel model = Fresh(); PrepareA(model); Check(model.SubmitReport().Valid, "first submit");
                List<EvidencePlacement> cards = Layout(ClaimScope.VerifiedResult);
                model.SetReport(ClaimScope.VerifiedResult, "verified_delegation", cards);
                cards.Clear();
                Check(model.State.Draft.Placements.Count == 5, "not aliased to UI draft");
                Check(!model.Finish(ChapterOutcome.DelegatedSignature).Success, "changed report cannot sign stale submission");
                Check(model.SubmitReport().Valid, "resubmit");
                Check(!model.Finish(ChapterOutcome.LimitedSignature).Success, "wrong outcome rejected");
                Check(model.BuildProjection().Contains("独立复现") && model.BuildProjection().Contains("理论推导"), "projection cites actual report");
            });
            Case("npc_report_dialogue_requires_current_nonzero_submission", delegate
            {
                string[] speakers = { "director", "reviewer" };
                foreach (GameState empty in new[] { new GameState(), new GameState { SubmittedReportRevision = 0 } })
                    foreach (string speaker in speakers)
                        Check(!new ChapterModel(empty).NarrativeFor(speaker).Contains("你提交的主张是"), "zero revision is not a submitted report");
                ChapterModel model = Fresh(); PrepareC(model);
                foreach (string speaker in speakers)
                    Check(!model.NarrativeFor(speaker).Contains("你提交的主张是"), "edited but unsubmitted draft not described as submitted");
                Check(model.SubmitReport().Valid, "submit current valid report");
                foreach (string speaker in speakers)
                    Check(model.NarrativeFor(speaker).Contains("你提交的主张是") && model.NarrativeFor(speaker).Contains(ChapterCatalog.ClaimTitle(ClaimScope.Reservation)), "current submission quoted accurately");
                Check(model.SetReport(ClaimScope.Reservation, "reserve", Layout(ClaimScope.Reservation)).Success, "revise previously submitted report");
                foreach (string speaker in speakers)
                    Check(!model.NarrativeFor(speaker).Contains("你提交的主张是"), "revision invalidates submission in NPC dialogue");
            });
            Case("checkpoint_json_roundtrip_preserves_world_ledger_and_routes", delegate
            {
                ChapterModel model = Fresh(); PrepareDevice(model, AiMode.Delegate, true);
                model.RunExperiment(TestRange.Core, SamplingPlan.Repeated, AiMode.Delegate, "checkpoint-trial");
                model.CreditAssistant(); model.State.SafeX = 3.5f; model.State.SafeY = 0.04f; model.State.SafeZ = -2f; model.State.SafeYaw = 93f;
                model.SetReport(ClaimScope.LimitedRange, "limited_verification", Layout(ClaimScope.LimitedRange)); model.SubmitReport();
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                string json = serializer.Serialize(model.State);
                ChapterModel loaded = new ChapterModel(serializer.Deserialize<GameState>(json));
                Check(loaded.State.SensorLocation == SensorPosition.Installed && loaded.State.Calibrated && loaded.State.PowerOn, "device state restored");
                Check(loaded.State.SafeX == 3.5f && loaded.State.SafeYaw == 93f, "safe position restored");
                Check(loaded.State.Events.Count == model.State.Events.Count && loaded.State.Evidence.Count == model.State.Evidence.Count && loaded.State.Relationships.Count == model.State.Relationships.Count, "ledger and relationship restored");
                int time = loaded.State.TimeSlots;
                Check(!loaded.RunExperiment(TestRange.Core, SamplingPlan.Repeated, AiMode.Delegate, "checkpoint-trial").Changed && loaded.State.TimeSlots == time, "reloaded transaction idempotent");
                Check(loaded.Finish(ChapterOutcome.LimitedSignature).Success, "route restored");
                Check(loaded.BranchReview().Exists(delegate(string line) { return line.Contains("委托"); }), "review contains actual use");
                Check(!loaded.BranchReview().Exists(delegate(string line) { return line.Contains("保留意见："); }), "review does not invent unvisited outcome");
            });
            Case("new_game_clears_facts_and_rejects_bad_versions", delegate
            {
                ChapterModel prior = Fresh(); PrepareA(prior); Finish(prior, ChapterOutcome.DelegatedSignature);
                ChapterModel fresh = new ChapterModel();
                Check(fresh.State.Events.Count == 0 && fresh.State.Evidence.Count == 0 && fresh.State.Outcome == ChapterOutcome.None && fresh.State.TimeSlots == 6, "new run fresh");
                GameState bad = new GameState(); bad.SchemaVersion = 99; bool rejected = false;
                try { new ChapterModel(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "future version rejected");
                bad = new GameState(); bad.TimeSlots = -1; rejected = false;
                try { new ChapterModel(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "negative resources rejected");
                bad = new GameState(); bad.SafeX = float.NaN; rejected = false;
                try { new ChapterModel(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "invalid safe position rejected");
            });
            Case("corrupt_checkpoint_cannot_invent_devices_evidence_or_results", delegate
            {
                GameState bad = new GameState(); bad.PowerOn = true; bool rejected = false;
                try { new ChapterModel(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "power without event rejected");
                bad = new GameState(); bad.Draft.Placements.Add(null); rejected = false;
                try { new ChapterModel(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "null card rejected");
                bad = new GameState(); bad.Draft.Placements.Add(new EvidencePlacement("local_trial", ReportSlot.Support)); rejected = false;
                try { new ChapterModel(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "unowned saved card rejected");
                ChapterModel model = Fresh(); PrepareDevice(model, AiMode.Explain, true);
                model.RunExperiment(TestRange.Core, SamplingPlan.Single, AiMode.Explain, "tamper-test");
                model.State.Experiments[0].SupportsLimitedClaim = true; rejected = false;
                try { new ChapterModel(model.State); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "invented support rejected");
                bad = new GameState(); bad.Events.Add(new DomainEvent("same", "test", "test", 0, AiMode.Explain)); bad.Events.Add(new DomainEvent("same", "test", "test", 1, AiMode.Explain)); rejected = false;
                try { new ChapterModel(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "duplicate events rejected");
            });
            Case("opening_skip_and_finish_follow_same_single_commit", delegate
            {
                ChapterModel model = Fresh(); int count = model.State.Events.Count;
                Check(!model.CompleteOpening().Changed && !model.RecordOpening().Changed && model.State.Events.Count == count, "opening skip idempotent");
                PrepareC(model); Finish(model, ChapterOutcome.Reserved);
                Check(!model.TakeSensor().Success && !model.CreditAssistant().Success, "completed run frozen");
                Check(model.State.SensorLocation == SensorPosition.Rack, "no post-ending object mutation");
            });
            Console.WriteLine("RESULT: " + cases + " cases, " + assertions + " assertions passed; 0 failed.");
            Console.WriteLine("SCOPE: standalone .NET Framework C# domain tests; NOT Unity import, Play Mode, navigation, animation, visual, build or physical-save validation.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.ToString());
            return 1;
        }
    }
}
