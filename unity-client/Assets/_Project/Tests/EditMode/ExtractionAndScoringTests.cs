using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Networking.Evidence;
using TheLastEvidence.Networking.Extraction;
using TheLastEvidence.Networking.Roles;
using TheLastEvidence.Networking.Scoring;
using TheLastEvidence.Networking.Thief;

namespace TheLastEvidence.Tests.EditMode
{
    [TestFixture]
    public sealed class ExtractionAndScoringTests
    {
        [Test]
        public void HelicopterExtraction_EnforcesObjectives_Distance_DetectiveInterrupt_AndVictory()
        {
            var objConfig = ScriptableObject.CreateInstance<RoleObjectivesConfigSO>();
            var evConfig = ScriptableObject.CreateInstance<EvidenceSpawnConfigSO>();
            var abilityConfig = ScriptableObject.CreateInstance<ThiefAbilityConfigSO>();
            var extConfig = ScriptableObject.CreateInstance<ExtractionConfigSO>();
            extConfig.requiredThiefObjectiveActions = 1;
            extConfig.helicopterArrivalCountdownSeconds = 10f;
            extConfig.boardingChannelSeconds = 4f;
            extConfig.boardingRadiusMeters = 4f;
            extConfig.detectiveInterruptRadiusMeters = 3f;

            var players = BuildSixPlayers();
            var roleService = new ServerRoleAssignmentService("m_ext", objConfig);
            roleService.AssignRolesAndBuildPrivatePackets(players);
            string thiefId = FindRoleUsers(roleService, players, PlayerRole.Thief)[0];
            string detId = FindRoleUsers(roleService, players, PlayerRole.Detective)[0];

            var evRegistry = new ServerEvidenceRegistry(evConfig);
            ServerEvidenceRecord clue = evRegistry.SpawnEvidence(
                new SpawnAnchorDescriptor { SpawnPointId = "sp1", ZoneId = MansionZoneId.Office, Position = Vector3.zero },
                EvidenceCategory.Fingerprints,
                thiefId);

            var thiefService = new ServerThiefAbilityService("m_ext", abilityConfig, evConfig, roleService, evRegistry);
            Vector3 helipadPos = new Vector3(24f, 0f, 18f);
            var extractionService = new ServerHelicopterExtractionService(extConfig, roleService, thiefService, helipadPos);

            // Cannot activate before objective actions
            Assert.AreEqual(ExtractionActionResult.ObjectivesIncomplete, extractionService.TryActivateExtraction(thiefId));
            // Detective cannot activate
            Assert.AreEqual(ExtractionActionResult.Unauthorized, extractionService.TryActivateExtraction(detId));

            // Thief destroys clue -> objective met -> activates extraction
            Assert.AreEqual(ThiefAbilityResult.Success, thiefService.TryExecuteEvidenceTamper(thiefId, ThiefAbilityType.EvidenceDestruction, clue.UniqueId, Vector3.zero, 20f));
            Assert.AreEqual(ExtractionActionResult.Success, extractionService.TryActivateExtraction(thiefId));
            Assert.AreEqual(ExtractionPhase.InboundCountdown, extractionService.Phase);

            // Advance countdown to ReadyForBoarding
            extractionService.Tick(10.5f, helipadPos, true, thiefId);
            Assert.AreEqual(ExtractionPhase.ReadyForBoarding, extractionService.Phase);

            // Out-of-range boarding rejected
            Assert.AreEqual(ExtractionActionResult.OutOfRange, extractionService.TryBeginBoarding(thiefId, Vector3.zero));

            // Start boarding at helipad, then detective interrupts
            Assert.AreEqual(ExtractionActionResult.Success, extractionService.TryBeginBoarding(thiefId, helipadPos));
            extractionService.Tick(2.0f, helipadPos, true, thiefId);
            Assert.AreEqual(ExtractionActionResult.Success, extractionService.TryInterruptBoarding(detId, helipadPos, helipadPos));
            Assert.AreEqual(ExtractionPhase.ReadyForBoarding, extractionService.Phase);

            // Cooldown passes -> Thief boards to completion -> ThiefWinEscape
            extractionService.Tick(6.5f, helipadPos, true, thiefId);
            Assert.AreEqual(ExtractionActionResult.Success, extractionService.TryBeginBoarding(thiefId, helipadPos));

            bool escapedFired = false;
            extractionService.ThiefEscapedVictory += (outcome, winner) =>
            {
                escapedFired = outcome == MatchOutcome.ThiefWinEscape && winner == thiefId;
            };
            extractionService.Tick(4.2f, helipadPos, true, thiefId);

            Assert.IsTrue(escapedFired);
            Assert.AreEqual(ExtractionPhase.EscapedThiefVictory, extractionService.Phase);

            Object.DestroyImmediate(objConfig);
            Object.DestroyImmediate(evConfig);
            Object.DestroyImmediate(abilityConfig);
            Object.DestroyImmediate(extConfig);
        }

        [Test]
        public void ServerMatchScoring_AppliesClues_DuplicatesZero_Tampering_TimePenalty_AndOutcomeBonuses()
        {
            var objConfig = ScriptableObject.CreateInstance<RoleObjectivesConfigSO>();
            var scoreConfig = ScriptableObject.CreateInstance<ScoringRulesConfigSO>();

            var players = BuildSixPlayers();
            var roleService = new ServerRoleAssignmentService("m_score", objConfig);
            roleService.AssignRolesAndBuildPrivatePackets(players);
            string thiefId = FindRoleUsers(roleService, players, PlayerRole.Thief)[0];
            string detId = FindRoleUsers(roleService, players, PlayerRole.Detective)[0];

            var scoring = new ServerMatchScoringService("m_score", GameModeType.ClassicMultiplayer, scoreConfig, roleService);

            Assert.AreEqual(4, scoring.RecordValidClueDiscovery(detId, "ev_1"));
            Assert.AreEqual(0, scoring.RecordValidClueDiscovery(detId, "ev_1")); // Duplicate = 0
            Assert.AreEqual(5, scoring.RecordTamperingDiscovery(detId, "ev_2"));
            Assert.AreEqual(3, scoring.RecordEvidenceDestruction(thiefId, "ev_2"));

            // 25-minute match -> 2 full 10-min intervals -> -2 time penalty
            MatchResultSummary summary = scoring.FinalizeMatchScores(players, MatchOutcome.ThiefWinEscape, 1500f);

            PlayerMatchScoreBreakdown thiefRow = summary.PlayerScores.Find(p => p.UserId == thiefId);
            PlayerMatchScoreBreakdown detRow = summary.PlayerScores.Find(p => p.UserId == detId);

            // Thief: +3 destruction + 30 escape - 2 time = 31
            Assert.AreEqual(31, thiefRow.TotalScore);
            // Detective: +4 clue + 5 tamper - 2 time = 7
            Assert.AreEqual(7, detRow.TotalScore);

            Object.DestroyImmediate(objConfig);
            Object.DestroyImmediate(scoreConfig);
        }

        private static List<LobbyPlayerInfo> BuildSixPlayers()
        {
            var list = new List<LobbyPlayerInfo>(6);
            for (int i = 0; i < 6; i++)
            {
                list.Add(new LobbyPlayerInfo { UserId = $"u_{i}", DisplayName = $"Player {i}", SlotIndex = i, ConnectionStatus = PlayerConnectionStatus.Connected });
            }
            return list;
        }

        private static List<string> FindRoleUsers(ServerRoleAssignmentService svc, List<LobbyPlayerInfo> players, PlayerRole role)
        {
            var res = new List<string>();
            foreach (LobbyPlayerInfo p in players)
            {
                if (svc.TryGetServerRole(p.UserId, out PlayerRole r) && r == role)
                {
                    res.Add(p.UserId);
                }
            }
            return res;
        }
    }
}
