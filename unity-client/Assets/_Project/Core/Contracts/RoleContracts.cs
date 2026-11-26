using System;
using System.Collections.Generic;

namespace TheLastEvidence.Core.Contracts
{
    public enum PlayerRole
    {
        Detective = 0,
        Thief = 1
    }

    [Serializable]
    public struct ObjectiveItemState
    {
        public string ObjectiveId;
        public string Title;
        public string Description;
        public int CurrentProgress;
        public int TargetProgress;
        public bool IsCompleted;
    }

    /// <summary>
    /// Sent privately by the authoritative server ONLY to the owning client.
    /// Never stored in shared LobbyPlayerInfo or public [Networked] structs.
    /// </summary>
    [Serializable]
    public sealed class PrivateRolePacket
    {
        public string MatchId;
        public string RecipientUserId;
        public PlayerRole AssignedRole;
        public List<ObjectiveItemState> InitialObjectives = new List<ObjectiveItemState>();
    }
}
