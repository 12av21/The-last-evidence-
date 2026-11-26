#if PHOTON_FUSION_2
using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Networking.Fusion
{
    public struct FusionNetworkInputData : INetworkInput
    {
        public Vector2 Move;
        public Vector2 LookDelta;
        public NetworkBool RunHeld;
        public NetworkButtons Buttons;
    }

    /// <summary>
    /// Photon Fusion 2 Dedicated Server (GameMode.Server) & Client NetworkRunner adapter.
    /// Compiles automatically when Photon Fusion 2 SDK is imported and PHOTON_FUSION_2 define is active.
    /// </summary>
    public sealed class FusionDedicatedNetworkAdapter : MonoBehaviour, INetworkRunnerCallbacks, IMultiplayerTransport
    {
        [SerializeField] private NetworkPrefabRef playerAvatarPrefab;
        [SerializeField] private AuthoritativeMatchCoordinator coordinator;

        private NetworkRunner _runner;
        private readonly Dictionary<PlayerRef, NetworkObject> _spawnedPlayers = new Dictionary<PlayerRef, NetworkObject>();
        private ICharacterInputSource _localInputSource;

        public bool IsServer => _runner != null && _runner.IsServer;
        public bool IsConnected => _runner != null && _runner.IsRunning;
        public string LocalUserId { get; private set; }

        public event Action<IReadOnlyList<LobbyPlayerInfo>> LobbyStateUpdated;
        public event Action<MatchPhase, float> MatchPhaseChanged;
        public event Action<PlayerTransformSnapshot> TransformSnapshotReceived;
        public event Action<string> Disconnected;

        public void BindLocalInputSource(ICharacterInputSource source)
        {
            _localInputSource = source;
        }

        public async void StartDedicatedServer(MatchRoomConfig roomConfig)
        {
            _runner = gameObject.AddComponent<NetworkRunner>();
            _runner.ProvideInput = false;

            var args = new StartGameArgs
            {
                GameMode = GameMode.Server,
                SessionName = roomConfig.RoomCode,
                PlayerCount = roomConfig.MaxPlayers,
                SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>()
            };

            StartGameResult result = await _runner.StartGame(args);
            if (!result.Ok)
            {
                Disconnected?.Invoke($"Dedicated Server start failed: {result.ShutdownReason}");
            }
        }

        public async void ConnectClient(string sessionName, string userId, string displayName, string authToken)
        {
            LocalUserId = userId;
            _runner = gameObject.AddComponent<NetworkRunner>();
            _runner.ProvideInput = true;

            var args = new StartGameArgs
            {
                GameMode = GameMode.Client,
                SessionName = sessionName,
                SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>()
            };

            StartGameResult result = await _runner.StartGame(args);
            if (!result.Ok)
            {
                Disconnected?.Invoke($"Client join failed: {result.ShutdownReason}");
            }
        }

        public void ReconnectClient(ReconnectTicket ticket)
        {
            ConnectClient(ticket.SessionName, ticket.UserId, ticket.UserId, ticket.Token);
        }

        public async void Disconnect()
        {
            if (_runner != null)
            {
                await _runner.Shutdown();
            }
        }

        public void SendReadyState(bool isReady) { }
        public void SendCharacterSelection(string characterId) { }
        public void SendInput(CharacterInputFrame input) { }
        public void BroadcastLobbyState(IReadOnlyList<LobbyPlayerInfo> players) => LobbyStateUpdated?.Invoke(players);
        public void BroadcastTransformSnapshot(PlayerTransformSnapshot snapshot) => TransformSnapshotReceived?.Invoke(snapshot);

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            if (!runner.IsServer || !playerAvatarPrefab.IsValid)
            {
                return;
            }

            Vector3 spawnPos = new Vector3((player.RawEncoded % 6) * 1.5f - 3.5f, 0.2f, -12.5f);
            NetworkObject avatar = runner.Spawn(playerAvatarPrefab, spawnPos, Quaternion.identity, player);
            _spawnedPlayers[player] = avatar;
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (runner.IsServer && _spawnedPlayers.TryGetValue(player, out NetworkObject obj))
            {
                runner.Despawn(obj);
                _spawnedPlayers.Remove(player);
            }
        }

        public void OnInput(NetworkRunner runner, NetworkInput input)
        {
            if (_localInputSource == null)
            {
                return;
            }

            CharacterInputFrame frame = _localInputSource.SampleInput();
            var data = new FusionNetworkInputData
            {
                Move = frame.Move,
                LookDelta = frame.LookDelta,
                RunHeld = frame.RunHeld
            };
            data.Buttons.Set(0, frame.JumpPressed);
            data.Buttons.Set(1, frame.CrouchPressed);
            data.Buttons.Set(2, frame.InteractPressed);
            input.Set(data);
            _localInputSource.ConsumeOneShotActions();
        }

        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) => Disconnected?.Invoke(reason.ToString());
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) => Disconnected?.Invoke(shutdownReason.ToString());
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) => Disconnected?.Invoke(reason.ToString());
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    }
}
#endif
