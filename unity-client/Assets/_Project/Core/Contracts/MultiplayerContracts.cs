using System;
using UnityEngine;

namespace TheLastEvidence.Core.Contracts
{
    public enum GameModeType
    {
        ClassicMultiplayer = 0,
        SoloPractice = 1,
        PrivateRoom = 2
    }

    public enum MatchPhase
    {
        Lobby = 0,
        Countdown = 1,
        Loading = 2,
        RoleReveal = 3,
        InProgress = 4,
        ExtractionActive = 5,
        Completed = 6,
        Aborted = 7
    }

    public enum PlayerConnectionStatus
    {
        Connected = 0,
        DisconnectedGrace = 1,
        TimedOut = 2,
        Reconnecting = 3
    }

    /// <summary>
    /// Public lobby slot replicated to clients. Intentionally contains ZERO role information
    /// to uphold the zero-role-leakage security guarantee.
    /// </summary>
    [Serializable]
    public struct LobbyPlayerInfo
    {
        public string UserId;
        public string DisplayName;
        public int SlotIndex;
        public string SelectedCharacterId;
        public bool IsReady;
        public bool IsHost;
        public PlayerConnectionStatus ConnectionStatus;
    }

    [Serializable]
    public struct MatchRoomConfig
    {
        public string MatchId;
        public string RoomCode;
        public GameModeType Mode;
        public MapId Map;
        public int MaxPlayers;
        public float MatchDurationSeconds;
        public bool AllowCustomRules;
    }

    [Serializable]
    public struct FriendInvitePayload
    {
        public string InviteId;
        public string FromUserId;
        public string FromDisplayName;
        public string ToUserId;
        public string RoomCode;
        public long ExpiresAtUnixMs;
    }

    [Serializable]
    public struct ReconnectTicket
    {
        public string MatchId;
        public string UserId;
        public string SessionName;
        public string Token;
        public long ExpiresAtUnixMs;
    }

    [Serializable]
    public struct PlayerTransformSnapshot
    {
        public int SlotIndex;
        public Vector3 Position;
        public float YawDegrees;
        public LocomotionStance Stance;
        public float NormalizedSpeed;
        public bool IsGrounded;
        public uint ServerTick;
    }
}
