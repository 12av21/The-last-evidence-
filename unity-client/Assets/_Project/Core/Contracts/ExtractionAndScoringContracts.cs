using System;
using System.Collections.Generic;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Contracts
{
    public enum ExtractionPhase
    {
        Locked = 0,
        InboundCountdown = 1,
        ReadyForBoarding = 2,
        BoardingInProgress = 3,
        EscapedThiefVictory = 4
    }

    public enum ExtractionActionResult
    {
        Success = 0,
        Unauthorized = 1,
        ObjectivesIncomplete = 2,
        WrongPhase = 3,
        OutOfRange = 4,
        InterruptedByDetective = 5,
        PlayerDisconnected = 6,
        MatchAlreadyEnded = 7
    }

    [Serializable]
    public struct ExtractionPublicState
    {
        public ExtractionPhase Phase;
        public float CountdownRemainingSec;
        public float BoardingProgressNormalized;
        public bool AlertActive;
    }

    [Serializable]
    public struct PlayerMatchScoreBreakdown
    {
        public string UserId;
        public string DisplayName;
        public PlayerRole RevealedRole;
        public int ValidCluesPoints;
        public int TamperingDiscoveryPoints;
        public int EvidenceDestructionPoints;
        public int TimePenaltyPoints;
        public int OutcomeBonusPoints;
        public int AccusationPenaltyPoints;
        public int TotalScore;
    }

    [Serializable]
    public sealed class MatchResultSummary
    {
        public string MatchId;
        public GameModeType Mode;
        public MatchOutcome Outcome;
        public string TrueThiefUserId;
        public float MatchDurationSec;
        public List<PlayerMatchScoreBreakdown> PlayerScores = new List<PlayerMatchScoreBreakdown>();
    }
}
