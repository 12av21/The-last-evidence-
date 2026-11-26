using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Core.Math;
using TheLastEvidence.Networking;

namespace TheLastEvidence.Tests.EditMode
{
    [TestFixture]
    public sealed class MultiplayerLobbyAndSyncTests
    {
        [Test]
        public void PublicLobby_RequiresAllSixReadyAndConnected_BeforeCountdown()
        {
            var config = ScriptableObject.CreateInstance<MatchConfigSO>();
            var coordinator = new AuthoritativeMatchCoordinator(config, GameModeType.ClassicMultiplayer, "m1", "ABC234");

            for (int i = 0; i < 6; i++)
            {
                Assert.IsTrue(coordinator.TryAddPlayer($"u{i}", $"Player{i}", "det_m", out _));
            }

            for (int i = 0; i < 5; i++)
            {
                coordinator.SetPlayerReady($"u{i}", true);
                Assert.AreEqual(MatchPhase.Lobby, coordinator.CurrentPhase);
            }

            coordinator.SetPlayerReady("u5", true);
            Assert.AreEqual(MatchPhase.Countdown, coordinator.CurrentPhase);

            // Unreadying cancels countdown
            coordinator.SetPlayerReady("u2", false);
            Assert.AreEqual(MatchPhase.Lobby, coordinator.CurrentPhase);

            Object.DestroyImmediate(config);
        }

        [Test]
        public void SixSimulatedClients_SpawnAndReconnect_WorkAuthoritatively()
        {
            var config = ScriptableObject.CreateInstance<MatchConfigSO>();
            config.lobbyCountdownSeconds = 3f;
            config.disconnectGraceSeconds = 60f;

            var coordinator = new AuthoritativeMatchCoordinator(config, GameModeType.ClassicMultiplayer, "m2", "XYZ789");
            var serverTransport = new SimulatedAuthoritativeTransport(coordinator, isServer: true);
            serverTransport.StartDedicatedServer(new MatchRoomConfig { MatchId = "m2", RoomCode = "XYZ789", MaxPlayers = 6 });

            var spawnedSlots = new List<int>();
            coordinator.PlayerSpawnAssigned += (slot, _) => spawnedSlots.Add(slot);

            var clients = new List<SimulatedAuthoritativeTransport>();
            for (int i = 0; i < 6; i++)
            {
                var client = new SimulatedAuthoritativeTransport(coordinator, isServer: false);
                client.RegisterServerPeer(serverTransport);
                client.ConnectClient("XYZ789", $"u{i}", $"Det{i}", "tok");
                client.SendReadyState(true);
                clients.Add(client);
            }

            coordinator.Tick(3.1f);
            Assert.AreEqual(MatchPhase.RoleReveal, coordinator.CurrentPhase);
            Assert.AreEqual(6, spawnedSlots.Count);

            // Simulate client 3 disconnecting and reconnecting within grace window
            ReconnectTicket ticket = coordinator.HandlePlayerDisconnected("u3", 10_000);
            Assert.AreEqual(PlayerConnectionStatus.DisconnectedGrace, coordinator.Players[3].ConnectionStatus);
            Assert.IsTrue(coordinator.TryReconnectWithTicket(ticket, 20_000));
            Assert.AreEqual(PlayerConnectionStatus.Connected, coordinator.Players[3].ConnectionStatus);

            Object.DestroyImmediate(config);
        }

        [Test]
        public void ClampServerPlanarStep_FlagsTeleportAttempt()
        {
            Vector3 clamped = ServerAntiCheatMath.ClampServerPlanarStep(
                previousPos: Vector3.zero,
                candidatePos: new Vector3(45f, 0f, 0f),
                maxSpeedMetersPerSec: 6.2f,
                deltaTime: 0.033f,
                toleranceMeters: 1.0f,
                out bool violation);

            Assert.IsTrue(violation);
            Assert.Less(clamped.x, 2.0f);
        }

        [Test]
        public void LobbyPlayerInfo_ContainsZeroRoleFields()
        {
            FieldInfo[] fields = typeof(LobbyPlayerInfo).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (FieldInfo field in fields)
            {
                Assert.IsFalse(field.Name.ToLowerInvariant().Contains("role"), "Public LobbyPlayerInfo must never expose role fields.");
                Assert.IsFalse(field.Name.ToLowerInvariant().Contains("thief"), "Public LobbyPlayerInfo must never expose thief flags.");
            }
        }
    }
}
