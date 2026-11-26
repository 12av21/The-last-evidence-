using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Networking.Evidence;
using TheLastEvidence.Networking.Roles;
using TheLastEvidence.Networking.Thief;

namespace TheLastEvidence.Tests.EditMode
{
    [TestFixture]
    public sealed class ThiefAbilitiesAndAuditTests
    {
        [Test]
        public void ThiefAbilities_RejectDetectives_AndEnforceCooldownAndCharges()
        {
            var objConfig = ScriptableObject.CreateInstance<RoleObjectivesConfigSO>();
            var evConfig = ScriptableObject.CreateInstance<EvidenceSpawnConfigSO>();
            var abilityConfig = ScriptableObject.CreateInstance<ThiefAbilityConfigSO>();

            var roleService = new ServerRoleAssignmentService("m_thief", objConfig);
            var players = BuildSixPlayers();
            roleService.AssignRolesAndBuildPrivatePackets(players);

            string thiefId = FindRoleUser(roleService, players, PlayerRole.Thief);
            string detectiveId = FindRoleUser(roleService, players, PlayerRole.Detective);

            var evRegistry = new ServerEvidenceRegistry(evConfig);
            var thiefService = new ServerThiefAbilityService("m_thief", abilityConfig, evConfig, roleService, evRegistry);

            // Detective cannot execute thief abilities
            Assert.AreEqual(
                ThiefAbilityResult.Unauthorized,
                thiefService.TryExecuteTacticalAbility(detectiveId, ThiefAbilityType.SilentMovement, Vector3.zero, Vector3.zero, MansionZoneId.MainEntrance, 10f));

            // Thief executes SilentMovement once -> active and on cooldown
            Assert.AreEqual(
                ThiefAbilityResult.Success,
                thiefService.TryExecuteTacticalAbility(thiefId, ThiefAbilityType.SilentMovement, Vector3.zero, Vector3.zero, MansionZoneId.MainEntrance, 10f));
            Assert.IsTrue(thiefService.IsSilentMovementActive);

            // Immediate reuse blocked by cooldown
            Assert.AreEqual(
                ThiefAbilityResult.OnCooldown,
                thiefService.TryExecuteTacticalAbility(thiefId, ThiefAbilityType.SilentMovement, Vector3.zero, Vector3.zero, MansionZoneId.MainEntrance, 11f));

            // Tick past cooldown and drain remaining charges -> NoChargesRemaining
            int maxCharges = abilityConfig.GetSpec(ThiefAbilityType.SilentMovement).maxCharges;
            for (int c = 1; c < maxCharges; c++)
            {
                thiefService.Tick(30f);
                Assert.AreEqual(
                    ThiefAbilityResult.Success,
                    thiefService.TryExecuteTacticalAbility(thiefId, ThiefAbilityType.SilentMovement, Vector3.zero, Vector3.zero, MansionZoneId.MainEntrance, 20f + c * 30f));
            }
            thiefService.Tick(30f);
            Assert.AreEqual(
                ThiefAbilityResult.NoChargesRemaining,
                thiefService.TryExecuteTacticalAbility(thiefId, ThiefAbilityType.SilentMovement, Vector3.zero, Vector3.zero, MansionZoneId.MainEntrance, 200f));

            Object.DestroyImmediate(objConfig);
            Object.DestroyImmediate(evConfig);
            Object.DestroyImmediate(abilityConfig);
        }

        [Test]
        public void EvidenceDestruction_PreservesAuditEvent_AndAllowsDetectiveTamperingDiscovery()
        {
            var objConfig = ScriptableObject.CreateInstance<RoleObjectivesConfigSO>();
            var evConfig = ScriptableObject.CreateInstance<EvidenceSpawnConfigSO>();
            var abilityConfig = ScriptableObject.CreateInstance<ThiefAbilityConfigSO>();

            var roleService = new ServerRoleAssignmentService("m_audit", objConfig);
            var players = BuildSixPlayers();
            roleService.AssignRolesAndBuildPrivatePackets(players);

            string thiefId = FindRoleUser(roleService, players, PlayerRole.Thief);
            string detectiveId = FindRoleUser(roleService, players, PlayerRole.Detective);

            var evRegistry = new ServerEvidenceRegistry(evConfig);
            var thiefService = new ServerThiefAbilityService("m_audit", abilityConfig, evConfig, roleService, evRegistry);

            ServerEvidenceRecord fp = evRegistry.SpawnEvidence(
                new SpawnAnchorDescriptor { SpawnPointId = "sp_fp", ZoneId = MansionZoneId.Office, Position = new Vector3(0f, 4.5f, 8f) },
                EvidenceCategory.Fingerprints,
                thiefId);

            ServerEvidenceRecord missingVal = evRegistry.SpawnEvidence(
                new SpawnAnchorDescriptor { SpawnPointId = "sp_val", ZoneId = MansionZoneId.UndergroundVault, Position = new Vector3(0f, -4.5f, 4f) },
                EvidenceCategory.MissingValuables,
                thiefId);

            // Non-destroyable category rejected
            Assert.AreEqual(
                ThiefAbilityResult.TargetNotEligible,
                thiefService.TryExecuteEvidenceTamper(thiefId, ThiefAbilityType.EvidenceDestruction, missingVal.UniqueId, missingVal.WorldPosition, 30f));

            // Destroy Fingerprints -> succeeds, leaves audit event, blocks normal collection, allows tampering discovery
            Assert.AreEqual(
                ThiefAbilityResult.Success,
                thiefService.TryExecuteEvidenceTamper(thiefId, ThiefAbilityType.EvidenceDestruction, fp.UniqueId, fp.WorldPosition, 35f));

            Assert.AreEqual(1, thiefService.AuditEvents.Count);
            Assert.AreEqual(EvidenceIntegrityStatus.Destroyed, fp.IntegrityStatus);
            Assert.AreEqual(
                EvidenceActionResult.EvidenceDestroyed,
                evRegistry.TryCollectEvidence(detectiveId, fp.UniqueId, fp.WorldPosition, 40f, out _, out _));

            Assert.AreEqual(
                EvidenceActionResult.Success,
                evRegistry.TryDiscoverTampering(detectiveId, fp.UniqueId, fp.WorldPosition, out EvidenceClientView view, out bool firstTampering));
            Assert.IsTrue(firstTampering);
            Assert.IsTrue(view.TamperingSignVisible);

            Object.DestroyImmediate(objConfig);
            Object.DestroyImmediate(evConfig);
            Object.DestroyImmediate(abilityConfig);
        }

        private static List<LobbyPlayerInfo> BuildSixPlayers()
        {
            var list = new List<LobbyPlayerInfo>(6);
            for (int i = 0; i < 6; i++)
            {
                list.Add(new LobbyPlayerInfo { UserId = $"u_{i}", DisplayName = $"P{i}", SlotIndex = i, ConnectionStatus = PlayerConnectionStatus.Connected });
            }
            return list;
        }

        private static string FindRoleUser(ServerRoleAssignmentService svc, List<LobbyPlayerInfo> players, PlayerRole role)
        {
            foreach (LobbyPlayerInfo p in players)
            {
                if (svc.TryGetServerRole(p.UserId, out PlayerRole r) && r == role)
                {
                    return p.UserId;
                }
            }
            return null;
        }
    }
}
