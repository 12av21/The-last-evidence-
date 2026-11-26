using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Networking.Roles
{
    /// <summary>
    /// Dedicated-server-only role authority.
    /// Assigns exactly 1 random Thief and N-1 Detectives using cryptographic RNG,
    /// and dispatches strictly private per-player packets without ever exposing
    /// the Thief's identity to Detective clients.
    /// </summary>
    public sealed class ServerRoleAssignmentService
    {
        private readonly Dictionary<string, PlayerRole> _serverRolesByUserId = new Dictionary<string, PlayerRole>();
        private readonly RoleObjectivesConfigSO _objectivesConfig;

        public string MatchId { get; }
        public bool RolesAssigned { get; private set; }

        public ServerRoleAssignmentService(string matchId, RoleObjectivesConfigSO objectivesConfig = null)
        {
            MatchId = matchId;
            _objectivesConfig = objectivesConfig;
        }

        public Dictionary<string, PrivateRolePacket> AssignRolesAndBuildPrivatePackets(IReadOnlyList<LobbyPlayerInfo> players)
        {
            if (players == null || players.Count < 2)
            {
                throw new InvalidOperationException("At least 2 players are required to assign roles.");
            }

            _serverRolesByUserId.Clear();
            int thiefIndex = RandomNumberGenerator.GetInt32(0, players.Count);

            var packets = new Dictionary<string, PrivateRolePacket>(players.Count);
            for (int i = 0; i < players.Count; i++)
            {
                string userId = players[i].UserId;
                PlayerRole role = i == thiefIndex ? PlayerRole.Thief : PlayerRole.Detective;
                _serverRolesByUserId[userId] = role;

                packets[userId] = BuildPrivatePacket(userId, role);
            }

            RolesAssigned = true;
            return packets;
        }

        public void DispatchPrivateRoles(IReadOnlyList<LobbyPlayerInfo> players, IMultiplayerTransport serverTransport)
        {
            if (serverTransport == null || !serverTransport.IsServer)
            {
                throw new InvalidOperationException("Only an authoritative server transport may dispatch roles.");
            }

            Dictionary<string, PrivateRolePacket> packets = AssignRolesAndBuildPrivatePackets(players);
            foreach (KeyValuePair<string, PrivateRolePacket> kvp in packets)
            {
                serverTransport.SendPrivateRolePacket(kvp.Key, kvp.Value);
            }
        }

        public bool TryGetServerRole(string userId, out PlayerRole role)
        {
            return _serverRolesByUserId.TryGetValue(userId, out role);
        }

        public bool IsThief(string userId)
        {
            return _serverRolesByUserId.TryGetValue(userId, out PlayerRole role) && role == PlayerRole.Thief;
        }

        public bool TryBuildReconnectRolePacket(string userId, out PrivateRolePacket packet)
        {
            if (_serverRolesByUserId.TryGetValue(userId, out PlayerRole role))
            {
                packet = BuildPrivatePacket(userId, role);
                return true;
            }

            packet = null;
            return false;
        }

        private PrivateRolePacket BuildPrivatePacket(string userId, PlayerRole role)
        {
            List<ObjectiveItemState> objectives = _objectivesConfig != null
                ? _objectivesConfig.BuildInitialObjectives(role)
                : BuildFallbackObjectives(role);

            return new PrivateRolePacket
            {
                MatchId = MatchId,
                RecipientUserId = userId,
                AssignedRole = role,
                InitialObjectives = objectives
            };
        }

        private static List<ObjectiveItemState> BuildFallbackObjectives(PlayerRole role)
        {
            if (role == PlayerRole.Thief)
            {
                return new List<ObjectiveItemState>
                {
                    new ObjectiveItemState { ObjectiveId = "thief_destroy_evidence", Title = "Eliminate Evidence", Description = "Destroy or contaminate key clues.", TargetProgress = 3 },
                    new ObjectiveItemState { ObjectiveId = "thief_escape_heli", Title = "Helicopter Extraction", Description = "Unlock and board the helicopter.", TargetProgress = 1 }
                };
            }

            return new List<ObjectiveItemState>
            {
                new ObjectiveItemState { ObjectiveId = "det_search_rooms", Title = "Investigate Mansion", Description = "Search rooms and collect clues.", TargetProgress = 5 },
                new ObjectiveItemState { ObjectiveId = "det_accuse_thief", Title = "Accuse the Thief", Description = "Analyze forensics and identify the thief.", TargetProgress = 1 }
            };
        }
    }
}
