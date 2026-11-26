using System;
using System.Collections.Generic;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Networking
{
    public interface IMultiplayerTransport
    {
        bool IsServer { get; }
        bool IsConnected { get; }
        string LocalUserId { get; }

        event Action<IReadOnlyList<LobbyPlayerInfo>> LobbyStateUpdated;
        event Action<MatchPhase, float> MatchPhaseChanged;
        event Action<PlayerTransformSnapshot> TransformSnapshotReceived;
        event Action<PrivateRolePacket> PrivateRoleReceived;
        event Action<string> Disconnected;

        void StartDedicatedServer(MatchRoomConfig roomConfig);
        void ConnectClient(string sessionName, string userId, string displayName, string authToken);
        void ReconnectClient(ReconnectTicket ticket);
        void Disconnect();

        void SendReadyState(bool isReady);
        void SendCharacterSelection(string characterId);
        void SendInput(CharacterInputFrame input);
        void BroadcastLobbyState(IReadOnlyList<LobbyPlayerInfo> players);
        void BroadcastTransformSnapshot(PlayerTransformSnapshot snapshot);
        void SendPrivateRolePacket(string targetUserId, PrivateRolePacket packet);
    }
}
