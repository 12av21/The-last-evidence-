using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Gameplay.Settings;
using TheLastEvidence.Networking;
using TheLastEvidence.Networking.Evidence;
using TheLastEvidence.Networking.Extraction;
using TheLastEvidence.Networking.Forensics;
using TheLastEvidence.Networking.Roles;
using TheLastEvidence.Networking.Scoring;
using TheLastEvidence.Networking.Thief;

namespace TheLastEvidence.Tests.PlayMode
{
    [TestFixture]
    public sealed class SixPlayerEndToEndMatchTests
    {
        [UnityTest]
        public IEnumerator SixClientSimulation_EnforcesZeroRoleLeakage_Forensics_AndAccusationVictory()
        {
            var matchConfig = ScriptableObject.CreateInstance<MatchConfigSO>();
            matchConfig.lobbyCountdownSeconds = 1.0f;
            var roleConfig = ScriptableObject.CreateInstance<RoleObjectivesConfigSO>();
            var evConfig = ScriptableObject.CreateInstance<EvidenceSpawnConfigSO>();
            var abilityConfig = ScriptableObject.CreateInstance<ThiefAbilityConfigSO>();
            var weightsConfig = ScriptableObject.CreateInstance<ForensicWeightsConfigSO>();
            weightsConfig.teamVoteConsensusRatio = 0.6f;
            var scoreConfig = ScriptableObject.CreateInstance<ScoringRulesConfigSO>();

            var coordinator = new AuthoritativeMatchCoordinator(matchConfig, GameModeType.ClassicMultiplayer, "play_m1", "ROOM01");
            var serverTransport = new SimulatedAuthoritativeTransport(coordinator, isServer: true);
            serverTransport.StartDedicatedServer(new MatchRoomConfig { MatchId = "play_m1", Mode = GameModeType.ClassicMultiplayer });

            var clients = new List<SimulatedAuthoritativeTransport>(6);
            var privateStores = new List<LocalPrivateRoleStore>(6);
            for (int i = 0; i < 6; i++)
            {
                var client = new SimulatedAuthoritativeTransport(coordinator, isServer: false);
                var store = new LocalPrivateRoleStore();
                client.PrivateRoleReceived += store.ApplyPrivateRolePacket;
                client.RegisterServerPeer(serverTransport);
                client.ConnectClient("ROOM01", $"p_{i}", $"Player_{i}", $"tok_{i}");
                clients.Add(client);
                privateStores.Add(store);
            }

            // 5/6 ready must not start match
            for (int i = 0; i < 5; i++)
            {
                clients[i].SendReadyState(true);
            }
            Assert.AreEqual(MatchPhase.Lobby, coordinator.CurrentPhase);

            // 6/6 ready starts countdown -> transitions cleanly to RoleReveal
            clients[5].SendReadyState(true);
            Assert.AreEqual(MatchPhase.Countdown, coordinator.CurrentPhase);

            yield return null;
            coordinator.Tick(1.2f);
            Assert.AreEqual(MatchPhase.RoleReveal, coordinator.CurrentPhase);

            // Server assigns 1 Thief & 5 Detectives; deliver ONLY targeted private packets
            var roleService = new ServerRoleAssignmentService("play_m1", roleConfig);
            Dictionary<string, PrivateRolePacket> packets = roleService.AssignRolesAndBuildPrivatePackets(coordinator.Players);
            foreach (KeyValuePair<string, PrivateRolePacket> kv in packets)
            {
                serverTransport.SendPrivateRolePacket(kv.Key, kv.Value);
            }

            int thiefStores = 0;
            int detectiveStores = 0;
            string trueThiefId = null;
            var detectiveIds = new List<string>();
            for (int i = 0; i < 6; i++)
            {
                LocalPrivateRoleStore s = privateStores[i];
                Assert.IsTrue(s.HasReceivedRole);
                if (s.LocalRole == PlayerRole.Thief)
                {
                    thiefStores++;
                    trueThiefId = clients[i].LocalUserId;
                }
                else
                {
                    detectiveStores++;
                    detectiveIds.Add(clients[i].LocalUserId);
                    // Zero-leakage check: Detectives hold no reference to thief role or objectives
                    Assert.AreEqual(PlayerRole.Detective, s.LocalRole);
                }
            }
            Assert.AreEqual(1, thiefStores);
            Assert.AreEqual(5, detectiveStores);
            Assert.IsNotNull(trueThiefId);

            // Evidence + Thief tampering + Discovery + Forensic Analysis
            var registry = new ServerEvidenceRegistry(evConfig);
            ServerEvidenceRecord ev1 = registry.SpawnEvidence(
                new SpawnAnchorDescriptor { SpawnPointId = "sp_a", ZoneId = MansionZoneId.SafeVault, Position = new Vector3(1f, 0f, 1f) },
                EvidenceCategory.DnaTraces,
                trueThiefId);
            ServerEvidenceRecord ev2 = registry.SpawnEvidence(
                new SpawnAnchorDescriptor { SpawnPointId = "sp_b", ZoneId = MansionZoneId.MainHall, Position = new Vector3(3f, 0f, 1f) },
                EvidenceCategory.SecurityLogs,
                trueThiefId);

            var thiefService = new ServerThiefAbilityService("play_m1", abilityConfig, evConfig, roleService, registry);
            Assert.AreEqual(ThiefAbilityResult.Success,
                thiefService.TryExecuteEvidenceTamper(trueThiefId, ThiefAbilityType.EvidenceContamination, ev2.UniqueId, new Vector3(3f, 0f, 1f), 20f));
            Assert.AreEqual(1, thiefService.AuditEvents.Count);

            // Detective collects ev1 & rejects duplicate; discovers tampering on ev2
            Assert.AreEqual(EvidenceActionResult.Success, registry.TryCollectEvidence(detectiveIds[0], PlayerRole.Detective, ev1.UniqueId, new Vector3(1f, 0f, 1f)));
            Assert.AreEqual(EvidenceActionResult.AlreadyCollected, registry.TryCollectEvidence(detectiveIds[0], PlayerRole.Detective, ev1.UniqueId, new Vector3(1f, 0f, 1f)));
            Assert.AreEqual(EvidenceActionResult.Success, registry.TrySubmitEvidence(detectiveIds[0], ev1.UniqueId));
            Assert.AreEqual(EvidenceActionResult.Success, registry.TryDiscoverTampering(detectiveIds[1], PlayerRole.Detective, ev2.UniqueId, new Vector3(3f, 0f, 1f)));

            var forensicService = new ServerForensicAndAccusationService("play_m1", weightsConfig, registry, roleService);
            ForensicAnalysisReport report = forensicService.RunServerAnalysis(coordinator.Players);
            Assert.AreEqual(trueThiefId, report.RankedSuspects[0].UserId);

            // 3 of 5 Detectives vote for top ranked suspect -> Detectives Win
            Assert.AreEqual(AccusationValidationResult.VoteRecorded, forensicService.CastTeamAccusationVote(detectiveIds[0], trueThiefId, coordinator.Players));
            Assert.AreEqual(AccusationValidationResult.VoteRecorded, forensicService.CastTeamAccusationVote(detectiveIds[1], trueThiefId, coordinator.Players));
            Assert.AreEqual(AccusationValidationResult.AccusationCorrectDetectivesWin, forensicService.CastTeamAccusationVote(detectiveIds[2], trueThiefId, coordinator.Players));

            var scoring = new ServerMatchScoringService("play_m1", GameModeType.ClassicMultiplayer, scoreConfig, roleService);
            scoring.RecordValidClueDiscovery(detectiveIds[0], ev1.UniqueId);
            scoring.RecordTamperingDiscovery(detectiveIds[1], ev2.UniqueId);
            MatchResultSummary summary = scoring.FinalizeMatchScores(coordinator.Players, MatchOutcome.DetectivesWinAccusation, 650f);

            Assert.AreEqual(MatchOutcome.DetectivesWinAccusation, summary.Outcome);
            Assert.AreEqual(trueThiefId, summary.TrueThiefUserId);
            Assert.AreEqual(6, summary.PlayerScores.Count);

            Object.DestroyImmediate(matchConfig);
            Object.DestroyImmediate(roleConfig);
            Object.DestroyImmediate(evConfig);
            Object.DestroyImmediate(abilityConfig);
            Object.DestroyImmediate(weightsConfig);
            Object.DestroyImmediate(scoreConfig);
        }

        [Test]
        public void SixClientSimulation_SupportsReconnectTicket_AndThiefHelicopterEscape()
        {
            var matchConfig = ScriptableObject.CreateInstance<MatchConfigSO>();
            matchConfig.lobbyCountdownSeconds = 0.5f;
            var roleConfig = ScriptableObject.CreateInstance<RoleObjectivesConfigSO>();
            var evConfig = ScriptableObject.CreateInstance<EvidenceSpawnConfigSO>();
            var abilityConfig = ScriptableObject.CreateInstance<ThiefAbilityConfigSO>();
            var extConfig = ScriptableObject.CreateInstance<ExtractionConfigSO>();
            extConfig.requiredThiefObjectiveActions = 1;
            extConfig.helicopterArrivalCountdownSeconds = 5f;
            extConfig.boardingChannelSeconds = 3f;

            var coordinator = new AuthoritativeMatchCoordinator(matchConfig, GameModeType.ClassicMultiplayer, "play_m2", "ROOM02");
            var serverTransport = new SimulatedAuthoritativeTransport(coordinator, isServer: true);
            serverTransport.StartDedicatedServer(new MatchRoomConfig { MatchId = "play_m2", Mode = GameModeType.ClassicMultiplayer });

            var clients = new List<SimulatedAuthoritativeTransport>(6);
            for (int i = 0; i < 6; i++)
            {
                var c = new SimulatedAuthoritativeTransport(coordinator, isServer: false);
                c.RegisterServerPeer(serverTransport);
                c.ConnectClient("ROOM02", $"u_{i}", $"User_{i}", $"t_{i}");
                c.SendReadyState(true);
                clients.Add(c);
            }
            coordinator.Tick(0.6f);
            Assert.AreEqual(MatchPhase.RoleReveal, coordinator.CurrentPhase);

            // Disconnect & reconnect via ticket without losing slot
            long nowMs = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            ReconnectTicket ticket = coordinator.HandlePlayerDisconnected("u_2", nowMs);
            Assert.IsTrue(coordinator.TryReconnectWithTicket(ticket, nowMs + 1000));

            var roleService = new ServerRoleAssignmentService("play_m2", roleConfig);
            roleService.AssignRolesAndBuildPrivatePackets(coordinator.Players);
            string thiefId = null;
            foreach (LobbyPlayerInfo p in coordinator.Players)
            {
                if (roleService.IsThief(p.UserId))
                {
                    thiefId = p.UserId;
                    break;
                }
            }

            var registry = new ServerEvidenceRegistry(evConfig);
            ServerEvidenceRecord clue = registry.SpawnEvidence(
                new SpawnAnchorDescriptor { SpawnPointId = "sp_x", ZoneId = MansionZoneId.Garage, Position = Vector3.zero },
                EvidenceCategory.SecurityLogs,
                thiefId);

            var thiefService = new ServerThiefAbilityService("play_m2", abilityConfig, evConfig, roleService, registry);
            Assert.AreEqual(ThiefAbilityResult.Success,
                thiefService.TryExecuteEvidenceTamper(thiefId, ThiefAbilityType.EvidenceDestruction, clue.UniqueId, Vector3.zero, 20f));

            Vector3 helipad = new Vector3(20f, 0f, 20f);
            var extraction = new ServerHelicopterExtractionService(extConfig, roleService, thiefService, helipad);
            Assert.AreEqual(ExtractionActionResult.Success, extraction.TryActivateExtraction(thiefId));
            extraction.Tick(5.1f, helipad, true, thiefId);
            Assert.AreEqual(ExtractionPhase.ReadyForBoarding, extraction.Phase);
            Assert.AreEqual(ExtractionActionResult.Success, extraction.TryBeginBoarding(thiefId, helipad));
            extraction.Tick(3.2f, helipad, true, thiefId);
            Assert.AreEqual(ExtractionPhase.EscapedThiefVictory, extraction.Phase);

            Object.DestroyImmediate(matchConfig);
            Object.DestroyImmediate(roleConfig);
            Object.DestroyImmediate(evConfig);
            Object.DestroyImmediate(abilityConfig);
            Object.DestroyImmediate(extConfig);
        }

        [Test]
        public void GraphicsQualityManager_SwitchesUrpTiers_AndTargetsExpectedFrameRates()
        {
            var go = new GameObject("QualityMgr");
            var mgr = go.AddComponent<GraphicsQualityManager>();

            mgr.ApplyTier(AndroidGraphicsTier.Low, persist: false);
            Assert.AreEqual(AndroidGraphicsTier.Low, mgr.CurrentTier);
            Assert.AreEqual(0.70f, mgr.CurrentSpec.RenderScale, 0.001f);
            Assert.AreEqual(30, Application.targetFrameRate);

            mgr.ApplyTier(AndroidGraphicsTier.High, persist: false);
            Assert.AreEqual(AndroidGraphicsTier.High, mgr.CurrentTier);
            Assert.AreEqual(1.00f, mgr.CurrentSpec.RenderScale, 0.001f);
            Assert.AreEqual(60, Application.targetFrameRate);

            mgr.ApplyTier(AndroidGraphicsTier.Medium, persist: false);
            Assert.AreEqual(AndroidGraphicsTier.Medium, mgr.CurrentTier);
            Assert.AreEqual(0.85f, mgr.CurrentSpec.RenderScale, 0.001f);
            Assert.AreEqual(30, Application.targetFrameRate);

            Object.DestroyImmediate(go);
        }
    }
}
