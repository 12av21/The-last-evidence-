using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Core.Math;
using TheLastEvidence.Networking.Evidence;
using TheLastEvidence.Networking.Roles;

namespace TheLastEvidence.Networking.Forensics
{
    /// <summary>
    /// Server-authoritative Forensic Analysis & Coordinated Team Accusation manager.
    /// Computes deterministic weighted suspect rankings and validates the final team accusation.
    /// </summary>
    public sealed class ServerForensicAndAccusationService
    {
        private readonly string _matchId;
        private readonly ForensicWeightsConfigSO _weightsConfig;
        private readonly ServerEvidenceRegistry _evidenceRegistry;
        private readonly ServerRoleAssignmentService _roleService;

        private readonly List<InnocentAlibiRecord> _verifiedAlibis = new List<InnocentAlibiRecord>();
        private readonly Dictionary<string, string> _accusationVotesByVoter = new Dictionary<string, string>();

        public int TeamAccusationsUsed { get; private set; }
        public bool IsMatchResolved { get; private set; }
        public MatchOutcome ResolvedOutcome { get; private set; } = MatchOutcome.None;
        public ForensicAnalysisReport LatestReport { get; private set; }

        public event Action<ForensicAnalysisReport> ReportGenerated;
        public event Action<string, int, int> TeamVoteUpdated; // suspectUserId, currentVotes, requiredVotes
        public event Action<MatchOutcome, string, string> MatchConcluded; // outcome, trueThiefUserId, accusedUserId
        public event Action<int, float> WrongAccusationPenaltyApplied;

        public ServerForensicAndAccusationService(
            string matchId,
            ForensicWeightsConfigSO weightsConfig,
            ServerEvidenceRegistry evidenceRegistry,
            ServerRoleAssignmentService roleService)
        {
            _matchId = matchId;
            _weightsConfig = weightsConfig;
            _evidenceRegistry = evidenceRegistry;
            _roleService = roleService;
        }

        public void RegisterVerifiedInnocentAlibi(InnocentAlibiRecord alibi)
        {
            if (alibi != null && !string.IsNullOrEmpty(alibi.UserId))
            {
                _verifiedAlibis.Add(alibi);
            }
        }

        public ForensicAnalysisReport RunServerAnalysis(IReadOnlyList<LobbyPlayerInfo> players)
        {
            var analyzableRecords = new List<ServerEvidenceRecord>();
            if (_evidenceRegistry != null)
            {
                foreach (ServerEvidenceRecord rec in _evidenceRegistry.ServerRecords.Values)
                {
                    if (rec.SubmissionStatus == EvidenceSubmissionStatus.SubmittedToForensicMachine ||
                        rec.TamperingDetectedByDetectives)
                    {
                        analyzableRecords.Add(rec);
                    }
                }
            }

            LatestReport = ForensicAnalysisMath.ComputeSuspectRanking(
                _matchId,
                players,
                analyzableRecords,
                _verifiedAlibis,
                _weightsConfig);

            ReportGenerated?.Invoke(LatestReport);
            return LatestReport;
        }

        public AccusationValidationResult CastTeamAccusationVote(
            string voterUserId,
            string suspectUserId,
            IReadOnlyList<LobbyPlayerInfo> players)
        {
            if (IsMatchResolved)
            {
                return AccusationValidationResult.AccusationAlreadyUsed;
            }

            int maxAccusations = _weightsConfig != null ? _weightsConfig.maxTeamAccusationsClassic : 1;
            if (TeamAccusationsUsed >= maxAccusations)
            {
                return AccusationValidationResult.AccusationAlreadyUsed;
            }

            if (_roleService == null || !_roleService.TryGetServerRole(voterUserId, out _))
            {
                return AccusationValidationResult.Unauthorized;
            }

            if (string.IsNullOrEmpty(suspectUserId) || !_roleService.TryGetServerRole(suspectUserId, out _))
            {
                return AccusationValidationResult.InvalidSuspect;
            }

            int submittedCount = CountAnalyzableClues();
            int minClues = _weightsConfig != null ? _weightsConfig.minimumSubmittedCluesToAccuse : 1;
            if (submittedCount < minClues)
            {
                return AccusationValidationResult.InsufficientEvidence;
            }

            _accusationVotesByVoter[voterUserId] = suspectUserId;

            int activeDetectives = CountActiveDetectives(players);
            float ratio = _weightsConfig != null ? _weightsConfig.teamVoteConsensusRatio : 0.6f;
            int requiredDetectiveVotes = Mathf.Max(1, Mathf.CeilToInt(activeDetectives * ratio));

            int detectiveVotesForSuspect = 0;
            foreach (KeyValuePair<string, string> vote in _accusationVotesByVoter)
            {
                if (vote.Value == suspectUserId &&
                    _roleService.TryGetServerRole(vote.Key, out PlayerRole voterRole) &&
                    voterRole == PlayerRole.Detective)
                {
                    detectiveVotesForSuspect++;
                }
            }

            TeamVoteUpdated?.Invoke(suspectUserId, detectiveVotesForSuspect, requiredDetectiveVotes);

            if (detectiveVotesForSuspect < requiredDetectiveVotes)
            {
                return AccusationValidationResult.VoteRecorded;
            }

            TeamAccusationsUsed++;
            bool isCorrect = _roleService.IsThief(suspectUserId);
            if (isCorrect)
            {
                IsMatchResolved = true;
                ResolvedOutcome = MatchOutcome.DetectivesWinAccusation;
                MatchConcluded?.Invoke(ResolvedOutcome, suspectUserId, suspectUserId);
                return AccusationValidationResult.AccusationCorrectDetectivesWin;
            }

            int scorePenalty = _weightsConfig != null ? _weightsConfig.wrongAccusationScorePenalty : -10;
            float timePenalty = _weightsConfig != null ? _weightsConfig.wrongAccusationTimePenaltySec : 120f;
            WrongAccusationPenaltyApplied?.Invoke(scorePenalty, timePenalty);
            return AccusationValidationResult.AccusationIncorrectPenaltyApplied;
        }

        private int CountAnalyzableClues()
        {
            if (_evidenceRegistry == null)
            {
                return 0;
            }

            int count = 0;
            foreach (ServerEvidenceRecord rec in _evidenceRegistry.ServerRecords.Values)
            {
                if (rec.SubmissionStatus == EvidenceSubmissionStatus.SubmittedToForensicMachine ||
                    rec.TamperingDetectedByDetectives)
                {
                    count++;
                }
            }
            return count;
        }

        private int CountActiveDetectives(IReadOnlyList<LobbyPlayerInfo> players)
        {
            if (players == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].ConnectionStatus != PlayerConnectionStatus.TimedOut &&
                    _roleService.TryGetServerRole(players[i].UserId, out PlayerRole role) &&
                    role == PlayerRole.Detective)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
