using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Core.Math;

namespace TheLastEvidence.Networking
{
    /// <summary>
    /// Server-authoritative 6-player lobby, match initialization, spawning,
    /// disconnect grace window, reconnection, and movement sanity coordinator.
    /// Contains zero private role data in public lobby/match snapshots.
    /// </summary>
    public sealed class AuthoritativeMatchCoordinator
    {
        private readonly MatchConfigSO _config;
        private readonly GameModeType _mode;
        private readonly List<LobbyPlayerInfo> _players = new List<LobbyPlayerInfo>(6);
        private readonly Dictionary<string, float> _disconnectRemainingByUser = new Dictionary<string, float>();
        private readonly Dictionary<string, ReconnectTicket> _activeReconnectTickets = new Dictionary<string, ReconnectTicket>();
        private readonly Dictionary<int, Vector3> _lastAuthoritativePositions = new Dictionary<int, Vector3>();

        private static readonly Vector3[] DefaultMansionSpawnPoints =
        {
            new Vector3(-2.5f, 0.2f, -13.5f),
            new Vector3(0.0f, 0.2f, -13.5f),
            new Vector3(2.5f, 0.2f, -13.5f),
            new Vector3(-2.5f, 0.2f, -11.0f),
            new Vector3(0.0f, 0.2f, -11.0f),
            new Vector3(2.5f, 0.2f, -11.0f)
        };

        public string MatchId { get; }
        public string RoomCode { get; }
        public MatchPhase CurrentPhase { get; private set; } = MatchPhase.Lobby;
        public float CountdownRemaining { get; private set; }
        public IReadOnlyList<LobbyPlayerInfo> Players => _players;
        public int MovementViolationCount { get; private set; }

        public event Action<MatchPhase> PhaseChanged;
        public event Action<IReadOnlyList<LobbyPlayerInfo>> LobbyChanged;
        public event Action<int, Vector3> PlayerSpawnAssigned;

        public AuthoritativeMatchCoordinator(MatchConfigSO config, GameModeType mode, string matchId, string roomCode)
        {
            _config = config;
            _mode = mode;
            MatchId = matchId;
            RoomCode = roomCode;
        }

        public bool TryAddPlayer(string userId, string displayName, string characterId, out LobbyPlayerInfo assignedSlot)
        {
            assignedSlot = default;
            if (string.IsNullOrEmpty(userId))
            {
                return false;
            }

            // Reconnection path if player already holds a slot
            int existingIdx = FindPlayerIndex(userId);
            if (existingIdx >= 0)
            {
                LobbyPlayerInfo existing = _players[existingIdx];
                existing.ConnectionStatus = PlayerConnectionStatus.Connected;
                _players[existingIdx] = existing;
                _disconnectRemainingByUser.Remove(userId);
                assignedSlot = existing;
                LobbyChanged?.Invoke(_players);
                return true;
            }

            int maxPlayers = _config != null ? _config.maxPlayersPerMatch : 6;
            if (_players.Count >= maxPlayers || CurrentPhase != MatchPhase.Lobby)
            {
                return false;
            }

            assignedSlot = new LobbyPlayerInfo
            {
                UserId = userId,
                DisplayName = displayName,
                SlotIndex = _players.Count,
                SelectedCharacterId = string.IsNullOrEmpty(characterId) ? "detective_default_m" : characterId,
                IsReady = false,
                IsHost = _players.Count == 0 && _mode == GameModeType.PrivateRoom,
                ConnectionStatus = PlayerConnectionStatus.Connected
            };

            _players.Add(assignedSlot);
            CancelCountdownIfInvalid();
            LobbyChanged?.Invoke(_players);
            return true;
        }

        public bool SetPlayerReady(string userId, bool ready)
        {
            int idx = FindPlayerIndex(userId);
            if (idx < 0 || CurrentPhase is not (MatchPhase.Lobby or MatchPhase.Countdown))
            {
                return false;
            }

            LobbyPlayerInfo slot = _players[idx];
            slot.IsReady = ready;
            _players[idx] = slot;

            EvaluateStartConditions();
            LobbyChanged?.Invoke(_players);
            return true;
        }

        public bool SetPlayerCharacter(string userId, string characterId)
        {
            int idx = FindPlayerIndex(userId);
            if (idx < 0 || string.IsNullOrEmpty(characterId) || CurrentPhase != MatchPhase.Lobby)
            {
                return false;
            }

            LobbyPlayerInfo slot = _players[idx];
            slot.SelectedCharacterId = characterId;
            _players[idx] = slot;
            LobbyChanged?.Invoke(_players);
            return true;
        }

        public ReconnectTicket HandlePlayerDisconnected(string userId, long nowUnixMs)
        {
            int idx = FindPlayerIndex(userId);
            if (idx < 0)
            {
                return default;
            }

            if (CurrentPhase == MatchPhase.Lobby || CurrentPhase == MatchPhase.Countdown)
            {
                _players.RemoveAt(idx);
                ReindexSlots();
                CancelCountdownIfInvalid();
                LobbyChanged?.Invoke(_players);
                return default;
            }

            LobbyPlayerInfo slot = _players[idx];
            slot.ConnectionStatus = PlayerConnectionStatus.DisconnectedGrace;
            _players[idx] = slot;

            float graceSeconds = _config != null ? _config.disconnectGraceSeconds : 90f;
            _disconnectRemainingByUser[userId] = graceSeconds;

            var ticket = new ReconnectTicket
            {
                MatchId = MatchId,
                UserId = userId,
                SessionName = RoomCode,
                Token = Guid.NewGuid().ToString("N"),
                ExpiresAtUnixMs = nowUnixMs + (long)(graceSeconds * 1000f)
            };
            _activeReconnectTickets[userId] = ticket;

            LobbyChanged?.Invoke(_players);
            return ticket;
        }

        public bool TryReconnectWithTicket(ReconnectTicket ticket, long nowUnixMs)
        {
            if (string.IsNullOrEmpty(ticket.UserId) || !_activeReconnectTickets.TryGetValue(ticket.UserId, out ReconnectTicket expected))
            {
                return false;
            }

            if (expected.Token != ticket.Token || nowUnixMs > expected.ExpiresAtUnixMs)
            {
                return false;
            }

            int idx = FindPlayerIndex(ticket.UserId);
            if (idx < 0)
            {
                return false;
            }

            LobbyPlayerInfo slot = _players[idx];
            slot.ConnectionStatus = PlayerConnectionStatus.Connected;
            _players[idx] = slot;

            _disconnectRemainingByUser.Remove(ticket.UserId);
            _activeReconnectTickets.Remove(ticket.UserId);
            LobbyChanged?.Invoke(_players);
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (CurrentPhase == MatchPhase.Countdown)
            {
                CountdownRemaining -= deltaTime;
                if (CountdownRemaining <= 0f)
                {
                    CountdownRemaining = 0f;
                    InitializeMatchSpawns();
                }
            }

            if (_disconnectRemainingByUser.Count > 0)
            {
                var keys = new List<string>(_disconnectRemainingByUser.Keys);
                bool anyChanged = false;
                for (int i = 0; i < keys.Count; i++)
                {
                    string userId = keys[i];
                    _disconnectRemainingByUser[userId] -= deltaTime;
                    if (_disconnectRemainingByUser[userId] <= 0f)
                    {
                        _disconnectRemainingByUser.Remove(userId);
                        _activeReconnectTickets.Remove(userId);
                        int idx = FindPlayerIndex(userId);
                        if (idx >= 0)
                        {
                            LobbyPlayerInfo slot = _players[idx];
                            slot.ConnectionStatus = PlayerConnectionStatus.TimedOut;
                            _players[idx] = slot;
                            anyChanged = true;
                        }
                    }
                }

                if (anyChanged)
                {
                    LobbyChanged?.Invoke(_players);
                }
            }
        }

        public Vector3 ValidateAuthoritativeMovementStep(
            int slotIndex,
            Vector3 candidatePosition,
            float maxSpeedMetersPerSec,
            float deltaTime)
        {
            if (!_lastAuthoritativePositions.TryGetValue(slotIndex, out Vector3 previousPos))
            {
                _lastAuthoritativePositions[slotIndex] = candidatePosition;
                return candidatePosition;
            }

            float tolerance = _config != null ? _config.movementSanityToleranceMeters : 1.25f;
            Vector3 validated = ServerAntiCheatMath.ClampServerPlanarStep(
                previousPos,
                candidatePosition,
                maxSpeedMetersPerSec,
                deltaTime,
                tolerance,
                out bool violation);

            if (violation)
            {
                MovementViolationCount++;
            }

            _lastAuthoritativePositions[slotIndex] = validated;
            return validated;
        }

        private void EvaluateStartConditions()
        {
            int requiredClassic = _config != null ? _config.classicRequiredPlayers : 6;
            int minPrivate = _config != null ? _config.privateRoomMinPlayers : 2;

            if (ServerAntiCheatMath.CanStartLobbyCountdown(_mode, _players, requiredClassic, minPrivate))
            {
                if (CurrentPhase == MatchPhase.Lobby)
                {
                    CurrentPhase = MatchPhase.Countdown;
                    CountdownRemaining = _config != null ? _config.lobbyCountdownSeconds : 5f;
                    PhaseChanged?.Invoke(CurrentPhase);
                }
            }
            else
            {
                CancelCountdownIfInvalid();
            }
        }

        private void CancelCountdownIfInvalid()
        {
            if (CurrentPhase == MatchPhase.Countdown)
            {
                CurrentPhase = MatchPhase.Lobby;
                CountdownRemaining = 0f;
                PhaseChanged?.Invoke(CurrentPhase);
            }
        }

        private void InitializeMatchSpawns()
        {
            CurrentPhase = MatchPhase.RoleReveal;
            PhaseChanged?.Invoke(CurrentPhase);

            for (int i = 0; i < _players.Count; i++)
            {
                Vector3 spawnPos = DefaultMansionSpawnPoints[i % DefaultMansionSpawnPoints.Length];
                _lastAuthoritativePositions[_players[i].SlotIndex] = spawnPos;
                PlayerSpawnAssigned?.Invoke(_players[i].SlotIndex, spawnPos);
            }
        }

        private int FindPlayerIndex(string userId)
        {
            for (int i = 0; i < _players.Count; i++)
            {
                if (_players[i].UserId == userId)
                {
                    return i;
                }
            }
            return -1;
        }

        private void ReindexSlots()
        {
            for (int i = 0; i < _players.Count; i++)
            {
                LobbyPlayerInfo slot = _players[i];
                slot.SlotIndex = i;
                _players[i] = slot;
            }
        }
    }
}
