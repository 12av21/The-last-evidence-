using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Config
{
    [CreateAssetMenu(
        fileName = "MatchConfig",
        menuName = "TheLastEvidence/Config/Match Config")]
    public sealed class MatchConfigSO : ScriptableObject
    {
        [Header("Player Capacity Rules")]
        [Min(6)] public int classicRequiredPlayers = 6;
        [Min(2)] public int privateRoomMinPlayers = 2;
        [Min(6)] public int maxPlayersPerMatch = 6;

        [Header("Timers (Seconds)")]
        [Min(300f)] public float defaultMatchDurationSeconds = 1500f; // 25 minutes
        [Min(3f)] public float lobbyCountdownSeconds = 5f;
        [Min(5f)] public float roleRevealDurationSeconds = 6f;
        [Min(15f)] public float disconnectGraceSeconds = 90f;

        [Header("Networking & Anti-Cheat")]
        [Range(20, 60)] public int serverTickRateHz = 30;
        [Min(0.5f)] public float movementSanityToleranceMeters = 1.25f;
        public string defaultRegion = "asia";
        public MapId defaultMap = MapId.BillionaireMansion;
    }
}
