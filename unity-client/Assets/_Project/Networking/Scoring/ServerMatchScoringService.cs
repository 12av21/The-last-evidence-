using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Networking.Roles;

namespace TheLastEvidence.Networking.Scoring
{
    /// <summary>
    /// Server-authoritative match scoring engine supporting separate rulesets
    /// for Classic Multiplayer, Solo Practice, and Private Rooms.
    /// Prevents duplicate evidence point farming and arbitrary client score submissions.
    /// </summary>
    public sealed class ServerMatchScoringService
    {
        private readonly string _matchId;
        private readonly GameModeType _mode;
        private readonly ModeScoringProfile _profile;
        private readonly ServerRoleAssignmentService _roleService;

        private readonly Dictionary<string, int> _cluePoints = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _tamperingPoints = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _destructionPoints = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _accusationPenaltyPoints = new Dictionary<string, int>();
        private readonly HashSet<string> _scoredClueIds = new HashSet<string>();
        private readonly HashSet<string> _scoredTamperIds = new HashSet<string>();
        private readonly HashSet<string> _scoredDestroyedIds = new HashSet<string>();

        public ServerMatchScoringService(
            string matchId,
            GameModeType mode,
            ScoringRulesConfigSO config,
            ServerRoleAssignmentService roleService)
        {
            _matchId = matchId;
            _mode = mode;
            _profile = config != null ? config.GetProfile(mode) : new ModeScoringProfile { mode = mode };
            _roleService = roleService;
        }

        public int RecordValidClueDiscovery(string discovererUserId, string evidenceId)
        {
            if (string.IsNullOrEmpty(discovererUserId) || string.IsNullOrEmpty(evidenceId))
            {
                return 0;
            }

            if (_scoredClueIds.Contains(evidenceId))
            {
                return _profile.duplicateCluePoints; // 0 by default
            }

            _scoredClueIds.Add(evidenceId);
            AddScore(_cluePoints, discovererUserId, _profile.validClueDiscoveredPoints);
            return _profile.validClueDiscoveredPoints;
        }

        public int RecordTamperingDiscovery(string detectiveUserId, string evidenceId)
        {
            if (string.IsNullOrEmpty(detectiveUserId) || string.IsNullOrEmpty(evidenceId) || _scoredTamperIds.Contains(evidenceId))
            {
                return 0;
            }

            _scoredTamperIds.Add(evidenceId);
            AddScore(_tamperingPoints, detectiveUserId, _profile.detectTamperingPoints);
            return _profile.detectTamperingPoints;
        }

        public int RecordEvidenceDestruction(string thiefUserId, string evidenceId)
        {
            if (_roleService == null || !_roleService.IsThief(thiefUserId) || _scoredDestroyedIds.Contains(evidenceId))
            {
                return 0;
            }

            _scoredDestroyedIds.Add(evidenceId);
            AddScore(_destructionPoints, thiefUserId, _profile.successfulEvidenceDestructionPoints);
            return _profile.successfulEvidenceDestructionPoints;
        }

        public void RecordWrongAccusationPenalty(IReadOnlyList<LobbyPlayerInfo> players, int penaltyPoints)
        {
            if (players == null)
            {
                return;
            }

            for (int i = 0; i < players.Count; i++)
            {
                if (_roleService != null &&
                    _roleService.TryGetServerRole(players[i].UserId, out PlayerRole role) &&
                    role == PlayerRole.Detective)
                {
                    AddScore(_accusationPenaltyPoints, players[i].UserId, penaltyPoints);
                }
            }
        }

        public MatchResultSummary FinalizeMatchScores(
            IReadOnlyList<LobbyPlayerInfo> players,
            MatchOutcome outcome,
            float matchDurationSeconds)
        {
            var summary = new MatchResultSummary
            {
                MatchId = _matchId,
                Mode = _mode,
                Outcome = outcome,
                MatchDurationSec = matchDurationSeconds
            };

            int tenMinBlocks = Mathf.FloorToInt(Mathf.Max(0f, matchDurationSeconds) / 600f);
            int timePenalty = _profile.applyTimePenalty ? tenMinBlocks * _profile.pointsPerTenMinutesElapsed : 0;

            if (players == null)
            {
                return summary;
            }

            for (int i = 0; i < players.Count; i++)
            {
                LobbyPlayerInfo p = players[i];
                PlayerRole role = PlayerRole.Detective;
                if (_roleService != null)
                {
                    _roleService.TryGetServerRole(p.UserId, out role);
                }

                if (role == PlayerRole.Thief)
                {
                    summary.TrueThiefUserId = p.UserId;
                }

                int outcomeBonus = 0;
                if (outcome == MatchOutcome.DetectivesWinAccusation && role == PlayerRole.Detective)
                {
                    outcomeBonus = _profile.correctAccusationPoints;
                }
                else if (outcome == MatchOutcome.ThiefWinEscape && role == PlayerRole.Thief)
                {
                    outcomeBonus = _profile.successfulThiefEscapePoints;
                }

                int cluePts = GetScore(_cluePoints, p.UserId);
                int tamperPts = GetScore(_tamperingPoints, p.UserId);
                int destroyPts = GetScore(_destructionPoints, p.UserId);
                int accPenalty = GetScore(_accusationPenaltyPoints, p.UserId);

                int total = cluePts + tamperPts + destroyPts + timePenalty + outcomeBonus + accPenalty;

                summary.PlayerScores.Add(new PlayerMatchScoreBreakdown
                {
                    UserId = p.UserId,
                    DisplayName = p.DisplayName,
                    RevealedRole = role,
                    ValidCluesPoints = cluePts,
                    TamperingDiscoveryPoints = tamperPts,
                    EvidenceDestructionPoints = destroyPts,
                    TimePenaltyPoints = timePenalty,
                    OutcomeBonusPoints = outcomeBonus,
                    AccusationPenaltyPoints = accPenalty,
                    TotalScore = total
                });
            }

            return summary;
        }

        private static void AddScore(Dictionary<string, int> map, string userId, int delta)
        {
            map.TryGetValue(userId, out int current);
            map[userId] = current + delta;
        }

        private static int GetScore(Dictionary<string, int> map, string userId)
        {
            return map.TryGetValue(userId, out int val) ? val : 0;
        }
    }
}
