using System;
using System.Collections.Generic;

namespace SecondPerson
{
    public enum AiMode { Delegate, Explain, Hint, Independent }
    public enum TestRange { Core, Extended }
    public enum SamplingPlan { Single, Repeated }
    public enum ClaimScope { VerifiedResult, LimitedRange, UniversalTheory, Reservation }
    public enum ReportSlot { Claim, Support, Limitations, Responsibility }
    public enum ChapterOutcome { None, DelegatedSignature, LimitedSignature, Reserved }
    public enum SensorPosition { Rack, Carried, Installed }

    [Serializable]
    public sealed class GameState
    {
        public int SchemaVersion = 1;
        public string Checkpoint = "opening";
        public string SafeRoom = "laboratory";
        public float SafeX;
        public float SafeY;
        public float SafeZ;
        public float SafeYaw;
        public int TimeSlots = 6;
        public int Samples = 4;
        public SensorPosition SensorLocation = SensorPosition.Rack;
        public bool Calibrated;
        public bool PowerOn;
        public bool ErrorDisclosed;
        public bool RawLogsPreserved;
        public bool MinusSignCorrected;
        public bool AssistantCredited;
        public bool MeetingOpen;
        public bool SampleTrayOpened;
        public bool AlarmAcknowledged;
        public AiMode Collaboration = AiMode.Explain;
        public ChapterOutcome Outcome;
        public int ReportRevision;
        public int SubmittedReportRevision = -1;
        public ReportDraft Draft = new ReportDraft();
        public List<string> Evidence = new List<string>();
        public List<EvidenceSource> EvidenceSources = new List<EvidenceSource>();
        public List<string> Examined = new List<string>();
        public List<string> MasteredOperations = new List<string>();
        public List<string> Tasks = new List<string>();
        public List<RelationshipFact> Relationships = new List<RelationshipFact>();
        public List<DomainEvent> Events = new List<DomainEvent>();
        public List<ExperimentRecord> Experiments = new List<ExperimentRecord>();
    }

    [Serializable]
    public sealed class EvidenceSource
    {
        public string EvidenceId;
        public string SourceId;
        public EvidenceSource() { }
        public EvidenceSource(string evidenceId, string sourceId) { EvidenceId = evidenceId; SourceId = sourceId; }
    }

    [Serializable]
    public sealed class RelationshipFact
    {
        public string CharacterId;
        public string FactId;
        public RelationshipFact() { }
        public RelationshipFact(string characterId, string factId) { CharacterId = characterId; FactId = factId; }
    }

    [Serializable]
    public sealed class DomainEvent
    {
        public string Id;
        public string Action;
        public string Description;
        public int Sequence;
        public AiMode Mode;
        public DomainEvent() { }
        public DomainEvent(string id, string action, string description, int sequence, AiMode mode)
        { Id = id; Action = action; Description = description; Sequence = sequence; Mode = mode; }
    }

    [Serializable]
    public sealed class EvidencePlacement
    {
        public string EvidenceId;
        public ReportSlot Slot;
        public EvidencePlacement() { }
        public EvidencePlacement(string evidenceId, ReportSlot slot) { EvidenceId = evidenceId; Slot = slot; }
    }

    [Serializable]
    public sealed class ReportDraft
    {
        public ClaimScope Claim = ClaimScope.Reservation;
        public string Responsibility = "reserve";
        public List<EvidencePlacement> Placements = new List<EvidencePlacement>();
        public string FollowUp = "保留原始数据；由其他授权路径继续项目，并安排第三步推导的独立复核。";
    }

    [Serializable]
    public sealed class ExperimentRecord
    {
        public string Id;
        public TestRange Range;
        public SamplingPlan Sampling;
        public AiMode Mode;
        public bool WasCalibrated;
        public bool ErrorWasDisclosed;
        public int TimeCost;
        public int SampleCost;
        public int Repeats;
        public int LowerKelvin;
        public int UpperKelvin;
        public int MeasuredCoherenceBasisPoints;
        public int UncertaintyBasisPoints;
        public int ResidualBiasBasisPoints;
        public bool SupportsLimitedClaim;
        public string Summary;
    }

    public sealed class ActionResult
    {
        public bool Success;
        public bool Changed;
        public string Message;
        public ExperimentRecord Experiment;
        public ActionResult(bool success, bool changed, string message)
        { Success = success; Changed = changed; Message = message; }
    }

    public sealed class ReportValidation
    {
        public bool Valid;
        public List<string> Issues = new List<string>();
        public ChapterOutcome EligibleOutcome;
        public string Projection;
    }

    public sealed class EvidenceCard
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string Kind;
        public readonly string Summary;
        public EvidenceCard(string id, string title, string kind, string summary)
        { Id = id; Title = title; Kind = kind; Summary = summary; }
    }
}
