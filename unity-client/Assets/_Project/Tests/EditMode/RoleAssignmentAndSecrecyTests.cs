using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Networking;
using TheLastEvidence.Networking.Roles;

namespace TheLastEvidence.Tests.EditMode
{
    [TestFixture]
    public sealed class RoleAssignmentAndSecrecyTests
    {
        [Test]
        public void AssignRoles_SixPlayers_ProducesExactlyOneThiefAndFiveDetectives()
        {
            var config = ScriptableObject.CreateInstance<RoleObjectivesConfigSO>();
            var players = BuildSixPlayers();

            for (int run = 0; run < 25; run++)
            {
                var service = new ServerRoleAssignmentService($"m_{run}", config);
                Dictionary<string, PrivateRolePacket> packets = service.AssignRolesAndBuildPrivatePackets(players);

                Assert.AreEqual(6, packets.Count);

                int thiefCount = 0;
                int detectiveCount = 0;
                foreach (PrivateRolePacket packet in packets.Values)
                {
                    if (packet.AssignedRole == PlayerRole.Thief) thiefCount++;
                    else detectiveCount++;
                }

                Assert.AreEqual(1, thiefCount);
                Assert.AreEqual(5, detectiveCount);
            }

            Object.DestroyImmediate(config);
        }

        [Test]
        public void SimulatedSixClientDispatch_NeverExposesThiefIdentityToDetectives()
        {
            var matchConfig = ScriptableObject.CreateInstance<MatchConfigSO>();
            var objConfig = ScriptableObject.CreateInstance<RoleObjectivesConfigSO>();

            var coordinator = new AuthoritativeMatchCoordinator(matchConfig, GameModeType.ClassicMultiplayer, "m_sec", "SEC123");
            var serverTransport = new SimulatedAuthoritativeTransport(coordinator, isServer: true);
            serverTransport.StartDedicatedServer(new MatchRoomConfig { MatchId = "m_sec", RoomCode = "SEC123", MaxPlayers = 6 });

            var clients = new List<SimulatedAuthoritativeTransport>();
            var receivedByClient = new Dictionary<string, List<PrivateRolePacket>>();
            var localStores = new Dictionary<string, LocalPrivateRoleStore>();

            for (int i = 0; i < 6; i++)
            {
                string uid = $"user_{i}";
                var client = new SimulatedAuthoritativeTransport(coordinator, isServer: false);
                client.RegisterServerPeer(serverTransport);
                receivedByClient[uid] = new List<PrivateRolePacket>();
                localStores[uid] = new LocalPrivateRoleStore(uid);

                client.PrivateRoleReceived += packet =>
                {
                    receivedByClient[uid].Add(packet);
                    localStores[uid].AcceptPrivateRolePacket(packet);
                };

                client.ConnectClient("SEC123", uid, $"Player_{i}", "tok");
                clients.Add(client);
            }

            var roleService = new ServerRoleAssignmentService("m_sec", objConfig);
            roleService.DispatchPrivateRoles(coordinator.Players, serverTransport);

            string thiefUserId = null;
            for (int i = 0; i < 6; i++)
            {
                string uid = $"user_{i}";
                if (roleService.IsThief(uid))
                {
                    thiefUserId = uid;
                }
            }
            Assert.IsNotNull(thiefUserId);

            // Verify every Detective client received ONLY their own Detective packet and zero Thief info
            for (int i = 0; i < 6; i++)
            {
                string uid = $"user_{i}";
                List<PrivateRolePacket> clientPackets = receivedByClient[uid];
                Assert.AreEqual(1, clientPackets.Count);
                Assert.AreEqual(uid, clientPackets[0].RecipientUserId);

                if (uid != thiefUserId)
                {
                    Assert.AreEqual(PlayerRole.Detective, clientPackets[0].AssignedRole);
                    Assert.AreEqual(PlayerRole.Detective, localStores[uid].LocalRole);
                }
                else
                {
                    Assert.AreEqual(PlayerRole.Thief, clientPackets[0].AssignedRole);
                    Assert.AreEqual(PlayerRole.Thief, localStores[uid].LocalRole);
                }
            }

            Object.DestroyImmediate(matchConfig);
            Object.DestroyImmediate(objConfig);
        }

        [Test]
        public void LocalPrivateRoleStore_RejectsMisaddressedPacket()
        {
            var store = new LocalPrivateRoleStore("detective_1");
            var forgedOrMisrouted = new PrivateRolePacket
            {
                MatchId = "m1",
                RecipientUserId = "thief_user",
                AssignedRole = PlayerRole.Thief
            };

            Assert.IsFalse(store.AcceptPrivateRolePacket(forgedOrMisrouted));
            Assert.IsFalse(store.HasAssignedRole);
        }

        private static List<LobbyPlayerInfo> BuildSixPlayers()
        {
            var list = new List<LobbyPlayerInfo>(6);
            for (int i = 0; i < 6; i++)
            {
                list.Add(new LobbyPlayerInfo
                {
                    UserId = $"user_{i}",
                    DisplayName = $"Player {i}",
                    SlotIndex = i,
                    SelectedCharacterId = "det_m",
                    IsReady = true,
                    ConnectionStatus = PlayerConnectionStatus.Connected
                });
            }
            return list;
        }
    }
}
