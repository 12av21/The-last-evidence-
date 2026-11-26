using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Config
{
    /// <summary>
    /// Scalable map descriptor supporting Billionaire Mansion and future maps
    /// (Luxury Hotel, Private Island, Art Museum, Casino).
    /// </summary>
    [CreateAssetMenu(
        fileName = "MapDefinition",
        menuName = "TheLastEvidence/Environment/Map Definition")]
    public sealed class MapDefinitionSO : ScriptableObject
    {
        public MapId mapId = MapId.BillionaireMansion;
        public string displayName = "Billionaire Mansion";
        public string sceneAddressKey = "Scenes/BillionaireMansion";
        [Min(6)] public int maxPlayers = 6;
        [Min(5f)] public float defaultMatchDurationMinutes = 25f;

        [Header("Zones")]
        public List<MansionZoneSO> zones = new List<MansionZoneSO>();

        [Header("Mini-Map Bounds")]
        public Vector2 worldBoundsMin = new Vector2(-45f, -45f);
        public Vector2 worldBoundsMax = new Vector2(45f, 45f);

        public bool ContainsZone(MansionZoneId zoneId)
        {
            for (int i = 0; i < zones.Count; i++)
            {
                if (zones[i] != null && zones[i].zoneId == zoneId)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
