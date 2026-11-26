using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Networking.Evidence;
using TheLastEvidence.Networking.Forensics;
using TheLastEvidence.Networking.Roles;

namespace TheLastEvidence.Tests.EditMode
{
    [TestFixture]
    public sealed class ForensicAnalysisAndAccusationTests
    {
        [Test]
        public void ForensicAnalysis_DeterministicWeightedRanking_AndContaminationConfidenceReduction()
        {
            var objConfig = ScriptableObject.CreateInstance<RoleObjectivesConfigSO>();
            var evConfig = ScriptableObject.CreateInstance<EvidenceSpawnConfigSO>();
            var weightsConfig = ScriptableObject.CreateInstance<ForensicWeightsConfigSO>();

            var players = BuildSixPlayers();
            var roleService = new ServerRoleAssignmentService("m_for", objConfig);
            roleService.AssignRolesAndBuildPrivatePackets(players);

            string thiefId = FindRoleUsers(roleService, players, PlayerRole.Thief)[0];
            List<string> detectives = FindRoleUsers(roleService, players, PlayerRole.Detective);
            string innocentId = detectives[0];

            var evRegistry = new ServerEvidenceRegistry(evConfig);
            var machinePos = new Vector3(13f, 0f, 6f);

            // Spawn & submit Fingerprint (+30) + CCTV (+25) linked to Thief
            ServerEvidenceRecord fp = evRegistry.SpawnEvidence(
                new SpawnAnchorDescriptor { SpawnPointId = "sp1", ZoneId = MansionZoneId.Office, Position = Vector3.zero },
                EvidenceCategory.Fingerprints,
                thiefId);
            ServerEvidenceRecord cctv = evRegistry.SpawnEvidence(
                new SpawnAnchorDescriptor { SpawnPointId = "sp2", ZoneId = MansionZoneId.SecurityRoom, Position = Vector3.zero },
                EvidenceCategory.CctvRecordings,
                thiefId);
            // Spawn & submit Footprint linked to innocent detective, then register innocent alibi
            ServerEvidenceRecord ft = evRegistry.SpawnEvidence(
                new SpawnAnchorDescriptor { SpawnPointId = "sp3", ZoneId = MansionZoneId.Garden, Position = Vector3.zero },
                EvidenceCategory.Footprints,
                innocentId);

            foreach (ServerEvidenceRecord rec in new[] { fp, cctv, ft })
            {
                evRegistry.TryCollectEvidence(detectives[1], rec.UniqueId, Vector3.zero, 20f, out _, out _);
                evRegistry.TrySubmitToForensicMachine(detectives[1], rec.UniqueId, machinePos, machinePos, out _);
            }

            var forensicService = new ServerForensicAndAccusationService("m_for", weightsConfig, evRegistry, roleService);
            forensicService.RegisterVerifiedInnocentAlibi(new InnocentAlibiRecord
            {
                AlibiId = "alibi_1",
                UserId = innocentId,
                ZoneId = MansionZoneId.Kitchen,
                Description = "Seen on Kitchen log during vault breach"
            });

            ForensicAnalysisReport report1 = forensicService.RunServerAnalysis(players);
            ForensicAnalysisReport report2 = forensicService.RunServerAnalysis(players);

            // Deterministic: running twice produces identical top suspect & scores
            Assert.AreEqual(thiefId, report1.RankedSuspects[0].UserId);
            Assert.AreEqual(report1.RankedSuspects[0].NormalizedSuspicionPercent, report2.RankedSuspects[0].NormalizedSuspicionPercent, 0.001f);
            // Uncertainty preserved: normalized suspicion < 100% because baseline & other suspects exist
            Assert.Less(report1.RankedSuspects[0].NormalizedSuspicionPercent, 100f);

            // Contaminating CCTV lowers overall confidence
            float intactConfidence = report1.OverallConfidence;
            cctv.IntegrityStatus = EvidenceIntegrityStatus.Contaminated;
            ForensicAnalysisReport compromisedReport = forensicService.RunServerAnalysis(players);
            Assert.Less(compromisedReport.OverallConfidence, intactConfidence);
            Assert.AreEqual(1, compromisedReport.CompromisedClueCount);

            Object.DestroyImmediate(objConfig);
            Object.DestroyImmediate(evConfig);
            Object.DestroyImmediate(weightsConfig);
        }

        [Test]
        public void FinalAccusation_CorrectEndsMatch_IncorrectAppliesPenaltyAndBlocksRepeatGuessing()
        {
            var objConfig = ScriptableObject.CreateInstance<RoleObjectivesConfigSO>();
            var evConfig = ScriptableObject.CreateInstance<EvidenceSpawnConfigSO>();
            var weightsConfig = ScriptableObject.CreateInstance<ForensicWeightsConfigSO>();
            weightsConfig.maxTeamAccusationsClassic = 1;
            weightsConfig.teamVoteConsensusRatio = 0.6f; // 3 of 5 detectives

            var players = BuildSixPlayers();
            var roleService = new ServerRoleAssignmentService("m_acc", objConfig);
            roleService.AssignRolesAndBuildPrivatePackets(players);

            string thiefId = FindRoleUsers(roleService, players, PlayerRole.Thief)[0];
            List<string> detectives = FindRoleUsers(roleService, players, PlayerRole.Detective);

            var evRegistry = new ServerEvidenceRegistry(evConfig);
            ServerEvidenceRecord clue = evRegistry.SpawnEvidence(
                new SpawnAnchorDescriptor { SpawnPointId = "sp", ZoneId = MansionZoneId.Office, Position = Vector3.zero },
                EvidenceCategory.Fingerprints,
                thiefId);
            evRegistry.TryCollectEvidence(detectives[0], clue.UniqueId, Vector3.zero, 15f, out _, out _);
            evRegistry.TrySubmitToForensicMachine(detectives[0], clue.UniqueId, Vector3.zero, Vector3.zero, out _);

            // Case A: Correct consensus accusation -> Detectives win
            var correctService = new ServerForensicAndAccusationService("m_acc", weightsConfig, evRegistry, roleService);
            Assert.AreEqual(AccusationValidationResult.VoteRecorded, correctService.CastTeamAccusationVote(detectives[0], thiefId, players));
            Assert.AreEqual(AccusationValidationResult.VoteRecorded, correctService.CastTeamAccusationVote(detectives[1], thiefId, players));
            Assert.AreEqual(AccusationValidationResult.AccusationCorrectDetectivesWin, correctService.CastTeamAccusationVote(detectives[2], thiefId, players));
            Assert.IsTrue(correctService.IsMatchResolved);
            Assert.AreEqual(MatchOutcome.DetectivesWinAccusation, correctService.ResolvedOutcome);

            // Case B: Incorrect accusation -> Penalty applied, match stays active, repeat guessing blocked
            var wrongService = new ServerForensicAndAccusationService("m_acc2", weightsConfig, evRegistry, roleService);
            bool penaltyFired = false;
            wrongService.WrongAccusationPenaltyApplied += (_, _) => penaltyFired = true;

            wrongService.CastTeamAccusationVote(detectives[0], detectives[4], players);
            wrongService.CastTeamAccusationVote(detectives[1], detectives[4], players);
            AccusationValidationResult wrongResult = wrongService.CastTeamAccusationVote(detectives[2], detectives[4], players);

            Assert.AreEqual(AccusationValidationResult.AccusationIncorrectPenaltyApplied, wrongResult);
            Assert.IsTrue(penaltyFired);
            Assert.IsFalse(wrongService.IsMatchResolved);

            // Second guess blocked
            Assert.AreEqual(AccusationValidationResult.AccusationAlreadyUsed, wrongService.CastTeamAccusationVote(detectives[0], thiefId, players));

            Object.DestroyImmediate(objConfig);
            Object.DestroyImmediate(evConfig);
            Object.DestroyImmediate(weightsConfig);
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
