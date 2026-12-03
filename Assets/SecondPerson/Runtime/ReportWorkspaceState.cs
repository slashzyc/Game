using System;
using System.Collections.Generic;

namespace SecondPerson.UnityRuntime
{
    [Serializable]
    public sealed class ReportWorkspaceState
    {
        public int ModelRevision;
        public bool ClaimChosen;
        public bool ResponsibilityChosen;
        public ClaimScope Claim = ClaimScope.Reservation;
        public string Responsibility = "reserve";
        public List<EvidencePlacement> Placements = new List<EvidencePlacement>();

        public void Validate(GameState state)
        {
            if (state == null || ModelRevision != state.ReportRevision || Placements == null || !Enum.IsDefined(typeof(ClaimScope), Claim))
                throw new ArgumentException("报告工作区与存档版本不一致。");
            if (Responsibility != "reserve" && Responsibility != "verified_delegation" && Responsibility != "limited_verification" && Responsibility != "complete_theory")
                throw new ArgumentException("报告工作区的责任说明无效。");
            HashSet<string> ids = new HashSet<string>();
            foreach (EvidencePlacement card in Placements)
                if (card == null || !state.Evidence.Contains(card.EvidenceId) || !ids.Add(card.EvidenceId) || !Enum.IsDefined(typeof(ReportSlot), card.Slot))
                    throw new ArgumentException("报告工作区包含无效或重复的证据。");
            if (ClaimChosen && ResponsibilityChosen)
            {
                if (state.ReportRevision < 1 || Claim != state.Draft.Claim || Responsibility != state.Draft.Responsibility || Placements.Count != state.Draft.Placements.Count)
                    throw new ArgumentException("已选定的报告工作区与领域草案不一致。");
                foreach (EvidencePlacement card in Placements)
                    if (!state.Draft.Placements.Exists(p => p.EvidenceId == card.EvidenceId && p.Slot == card.Slot))
                        throw new ArgumentException("报告工作区中的槽位与草案不一致。");
            }
        }
        public static ReportWorkspaceState FromDraft(GameState state)
        {
            var result = new ReportWorkspaceState { ModelRevision = state.ReportRevision, Claim = state.Draft.Claim, Responsibility = state.Draft.Responsibility,
                ClaimChosen = state.ReportRevision > 0, ResponsibilityChosen = state.ReportRevision > 0 };
            foreach (EvidencePlacement card in state.Draft.Placements) result.Placements.Add(new EvidencePlacement(card.EvidenceId, card.Slot));
            return result;
        }
    }
}
