using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using SecondPerson;
using SecondPerson.UnityRuntime;

static class MissionTests
{
    static int checks;
    static void Check(bool condition,string message){checks++;if(!condition)throw new Exception(message);}
    static void At(ChapterModel model,int step){Check(ChapterMissionPlan.Resolve(model).Index==step,"Expected step "+step+", got "+ChapterMissionPlan.Resolve(model).Index);}
    static void Archives(ChapterModel model){model.Inspect("raw_logs");model.PreserveRawLogs();model.Inspect("independent_replication");model.Inspect("boundary_plot");model.RecordFieldOperation("boundary");}
    static List<EvidencePlacement> ReserveCards(){return new List<EvidencePlacement>{new EvidencePlacement("derivation_gap",ReportSlot.Limitations),new EvidencePlacement("operation_trace",ReportSlot.Responsibility)};}
    public static int Main()
    {
        try
        {
            var m=new ChapterModel();m.RecordOpening();Check(m.RecordFieldOperation("sequence").Success,"sequence marker");At(m,1);
            int t=m.State.TimeSlots,s=m.State.Samples;
            Check(!m.RecordFieldOperation("unsupported").Success,"unknown operation rejected");
            Check(!m.RecordFieldOperation("review").Success,"review cannot preapprove absent report");
            m.Inspect("handwritten_derivation");At(m,1);m.CorrectMinusSign();At(m,2);
            m.CreditAssistant();At(m,2);m.RecordFieldOperation("briefing");At(m,3);
            Check(!m.RecordFieldOperation("briefing").Changed,"briefing idempotent");
            Check(m.State.TimeSlots==t&&m.State.Samples==s,"free field acknowledgements do not charge");
            m.TakeSensor();At(m,4);m.Inspect("calibration_station");m.Calibrate(AiMode.Explain,-2);At(m,5);
            m.EnablePower();At(m,6);m.InstallSensor();At(m,7);
            m.RunExperiment(TestRange.Core,SamplingPlan.Repeated,AiMode.Explain,"mission-repeat");At(m,8);
            Check(m.State.TimeSlots==3&&m.State.Samples==2,"existing calibration and experiment costs preserved");
            m.Inspect("raw_logs");m.PreserveRawLogs();At(m,9);m.Inspect("independent_replication");At(m,10);
            Check(m.HasEvidence("boundary_limit"),"measurement already provides boundary evidence");At(m,10);
            m.RecordFieldOperation("boundary");At(m,11);
            Check(m.SetReport(ClaimScope.Reservation,"reserve",ReserveCards()).Success,"reservation report");At(m,11);
            Check(m.SubmitReport().Valid,"reservation submission");At(m,12);m.RecordFieldOperation("review");At(m,13);
            var json=new JavaScriptSerializer();var copy=new ChapterModel(json.Deserialize<GameState>(json.Serialize(m.State)));At(copy,13);
            int version=m.State.ReportRevision;
            m.SetReport(ClaimScope.Reservation,"reserve",ReserveCards());At(m,11);m.SubmitReport();At(m,12);
            Check(!m.HasEvent("field:review:"+m.State.ReportRevision),"old review does not approve new version");
            m.RecordFieldOperation("review");At(m,13);Check(m.State.ReportRevision==version+1,"draft revision advanced");
            Check(m.Finish(ChapterOutcome.Reserved).Success,"preserved reservation qualification");Check(ChapterMissionPlan.Resolve(m).Complete,"ending completes mission");
            var legacy=new ChapterModel();legacy.RecordOpening();legacy.Inspect("handwritten_derivation");At(legacy,2);
            legacy.TakeSensor();At(legacy,4);Check(legacy.State.TimeSlots==6,"old carried sensor does not force new fee");
            legacy.Inspect("raw_logs");legacy.PreserveRawLogs();At(legacy,9);Check(!legacy.HasEvent("field:sequence"),"legacy checkpoint not silently migrated/reset");
            var exhausted=new ChapterModel();exhausted.RecordOpening();exhausted.RecordFieldOperation("sequence");exhausted.Inspect("handwritten_derivation");exhausted.CorrectMinusSign();exhausted.RecordFieldOperation("briefing");
            // Isolated resource-boundary fixture, never a player save.
            exhausted.State.TimeSlots=0;At(exhausted,8);Archives(exhausted);At(exhausted,11);
            Check(exhausted.State.Experiments.Count==0,"resource fallback invents no experiments");
            Console.WriteLine("RESULT: "+checks+" sequential mission, migration, revision and resource checks passed; 0 failed.");
            Console.WriteLine("SCOPE: pure domain orchestration tests, not pointer interaction, camera or completed gameplay evidence.");return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
