using System;
using System.Collections.Generic;

namespace TheLastEvidence.Core.Contracts
{
    public enum AccusationValidationResult
    {
        VoteRecorded = 0,
        AccusationCorrectDetectivesWin = 1,
        AccusationIncorrectPenaltyApplied = 2,
        AccusationAlreadyUsed = 3,
        Unauthorized = 4,
        InvalidSuspect = 5,
        InsufficientEvidence = 6
    }

    public enum MatchOutcome
    {
        None = 0,
        DetectivesWinAccusation = 1,
        ThiefWinEscape = 2,
        ThiefWinTimeout = 3,
        Aborted = 4
    }

    [Serializable]
    public sealed class InnocentAlibiRecord
    {
        public string AlibiId;
        public string UserId;
        public MansionZoneId ZoneId;
        public string Description;
    }

    [Serializable]
    public sealed class SuspectRankingEntry
    {
        public string UserId;
        public string DisplayName;
        public float RawSuspicionScore;
        public float NormalizedSuspicionPercent; // 0..100 normalized across suspects
        public float ConfidenceScore;            // 0..1 based on evidence integrity
        public List<string> SupportingClueSummaries = new List<string>();
    }

    [Serializable]
    public sealed class ForensicAnalysisReport
    {
        public string MatchId;
        public int SubmittedClueCount;
        public int CompromisedClueCount;
        public float OverallConfidence;
        public List<SuspectRankingEntry> RankedSuspects = new List<SuspectRankingEntry>();
    }
}
