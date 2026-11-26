using System;
using System.Collections.Generic;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Networking
{
    /// <summary>
    /// Deterministic local/simulated transport implementing IMultiplayerTransport
    /// for 6-client EditMode/PlayMode automated verification and offline Solo Practice.
    /// </summary>
    public sealed class SimulatedAuthoritativeTransport : IMultiplayerTransport
    {
        private readonly AuthoritativeMatchCoordinator _coordinator;
        private readonly List<SimulatedAuthoritativeTransport> _peers = new List<SimulatedAuthoritativeTransport>();
        private SimulatedAuthoritativeTransport _serverHost;

        public bool IsServer { get; private set; }
        public bool IsConnected { get; private set; }
        public string LocalUserId { get; private set; }

        public event Action<IReadOnlyList<LobbyPlayerInfo>> LobbyStateUpdated;
        public event Action<MatchPhase, float> MatchPhaseChanged;
        public event Action<PlayerTransformSnapshot> TransformSnapshotReceived;
        public event Action<PrivateRolePacket> PrivateRoleReceived;
        public event Action<string> Disconnected;

        public SimulatedAuthoritativeTransport(AuthoritativeMatchCoordinator coordinator, bool isServer)
        {
            _coordinator = coordinator;
            IsServer = isServer;
        }

        public void RegisterServerPeer(SimulatedAuthoritativeTransport serverTransport)
        {
            _serverHost = serverTransport;
            serverTransport._peers.Add(this);
        }

        public void StartDedicatedServer(MatchRoomConfig roomConfig)
        {
            IsServer = true;
            IsConnected = true;
            _coordinator.LobbyChanged += BroadcastLobbyState;
            _coordinator.PhaseChanged += phase =>
            {
                for (int i = 0; i < _peers.Count; i++)
                {
                    _peers[i].MatchPhaseChanged?.Invoke(phase, _coordinator.CountdownRemaining);
                }
            };
        }

        public void ConnectClient(string sessionName, string userId, string displayName, string authToken)
        {
            LocalUserId = userId;
            IsConnected = true;

            if (_serverHost != null)
            {
                _serverHost._coordinator.TryAddPlayer(userId, displayName, "detective_default_m", out _);
            }
        }

        public void ReconnectClient(ReconnectTicket ticket)
        {
            if (_serverHost == null)
            {
                return;
            }

            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (_serverHost._coordinator.TryReconnectWithTicket(ticket, nowMs))
            {
                IsConnected = true;
            }
        }

        public void Disconnect()
        {
            IsConnected = false;
            if (_serverHost != null && !string.IsNullOrEmpty(LocalUserId))
            {
                _serverHost._coordinator.HandlePlayerDisconnected(LocalUserId, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            }
            Disconnected?.Invoke("Client disconnected");
        }

        public void SendReadyState(bool isReady)
        {
            if (_serverHost != null && !string.IsNullOrEmpty(LocalUserId))
            {
                _serverHost._coordinator.SetPlayerReady(LocalUserId, isReady);
            }
        }

        public void SendCharacterSelection(string characterId)
        {
            if (_serverHost != null && !string.IsNullOrEmpty(LocalUserId))
            {
                _serverHost._coordinator.SetPlayerCharacter(LocalUserId, characterId);
            }
        }

        public void SendInput(CharacterInputFrame input)
        {
            // Simulated input forwarding hook for PlayMode 6-client harness
        }

        public void BroadcastLobbyState(IReadOnlyList<LobbyPlayerInfo> players)
        {
            for (int i = 0; i < _peers.Count; i++)
            {
                if (_peers[i].IsConnected)
                {
                    _peers[i].LobbyStateUpdated?.Invoke(players);
                }
            }
        }

        public void BroadcastTransformSnapshot(PlayerTransformSnapshot snapshot)
        {
            for (int i = 0; i < _peers.Count; i++)
            {
                if (_peers[i].IsConnected)
                {
                    _peers[i].TransformSnapshotReceived?.Invoke(snapshot);
                }
            }
        }

        public void SendPrivateRolePacket(string targetUserId, PrivateRolePacket packet)
        {
            for (int i = 0; i < _peers.Count; i++)
            {
                SimulatedAuthoritativeTransport peer = _peers[i];
                if (peer.IsConnected && peer.LocalUserId == targetUserId)
                {
                    peer.PrivateRoleReceived?.Invoke(packet);
                    break;
                }
            }
        }
    }
}
