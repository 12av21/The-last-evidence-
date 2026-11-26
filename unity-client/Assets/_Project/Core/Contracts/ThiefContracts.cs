using System;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Contracts
{
    public enum ThiefAbilityType
    {
        EvidenceDestruction = 0,
        CctvSabotage = 1,
        NoiseDistraction = 2,
        EvidenceContamination = 3,
        SilentMovement = 4,
        EmergencyEscapeGadget = 5
    }

    public enum ThiefAbilityResult
    {
        Success = 0,
        Unauthorized = 1,
        OnCooldown = 2,
        NoChargesRemaining = 3,
        TargetNotFound = 4,
        OutOfRange = 5,
        TargetNotEligible = 6
    }

    [Serializable]
    public struct ThiefAbilityRuntimeState
    {
        public ThiefAbilityType Ability;
        public int RemainingCharges;
        public int MaxCharges;
        public float CooldownRemainingSec;
        public float ActiveRemainingSec;
    }

    [Serializable]
    public struct ServerEvidenceAuditEvent
    {
        public string AuditId;
        public string MatchId;
        public string EvidenceId;
        public string ActorUserId;
        public ThiefAbilityType ActionType;
        public MansionZoneId ZoneId;
        public float IntegrityBefore;
        public float IntegrityAfter;
        public float OccurredAtMatchSec;
    }
}
