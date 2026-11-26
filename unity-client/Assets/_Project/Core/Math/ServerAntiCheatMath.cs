using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Math
{
    public static class ServerAntiCheatMath
    {
        /// <summary>
        /// Public classic matches MUST have all 6 players connected and ready.
        /// </summary>
        public static bool CanStartLobbyCountdown(
            GameModeType mode,
            IReadOnlyList<LobbyPlayerInfo> players,
            int classicRequiredPlayers = 6,
            int privateMinPlayers = 2)
        {
            if (players == null)
            {
                return false;
            }

            int requiredCount = mode == GameModeType.ClassicMultiplayer
                ? classicRequiredPlayers
                : mode == GameModeType.SoloPractice
                    ? 1
                    : privateMinPlayers;

            if (players.Count < requiredCount)
            {
                return false;
            }

            if (mode == GameModeType.ClassicMultiplayer && players.Count != classicRequiredPlayers)
            {
                return false;
            }

            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].ConnectionStatus != PlayerConnectionStatus.Connected || !players[i].IsReady)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Validates horizontal movement delta on the authoritative server against configured max speed.
        /// </summary>
        public static Vector3 ClampServerPlanarStep(
            Vector3 previousPos,
            Vector3 candidatePos,
            float maxSpeedMetersPerSec,
            float deltaTime,
            float toleranceMeters,
            out bool flaggedViolation)
        {
            Vector3 delta = candidatePos - previousPos;
            Vector2 planarDelta = new Vector2(delta.x, delta.z);
            float maxAllowed = Mathf.Max(0.1f, (maxSpeedMetersPerSec * Mathf.Max(0.001f, deltaTime)) + toleranceMeters);

            if (planarDelta.magnitude > maxAllowed)
            {
                flaggedViolation = true;
                Vector2 clampedPlanar = planarDelta.normalized * maxAllowed;
                return new Vector3(previousPos.x + clampedPlanar.x, candidatePos.y, previousPos.z + clampedPlanar.y);
            }

            flaggedViolation = false;
            return candidatePos;
        }

        public static bool IsValidRoomCode(string code)
        {
            if (string.IsNullOrEmpty(code) || code.Length != 6)
            {
                return false;
            }

            for (int i = 0; i < code.Length; i++)
            {
                char c = code[i];
                bool isValidChar = (c >= 'A' && c <= 'Z') || (c >= '2' && c <= '9');
                if (!isValidChar)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
