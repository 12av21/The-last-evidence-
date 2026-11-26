using System;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Gameplay.Environment
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class MansionZoneVolume : MonoBehaviour
    {
        [SerializeField] private MansionZoneId zoneId;
        [SerializeField] private MansionZoneSO zoneConfig;
        [SerializeField] private string displayName;

        public MansionZoneId ZoneId => zoneConfig != null ? zoneConfig.zoneId : zoneId;
        public string DisplayName => zoneConfig != null && !string.IsNullOrEmpty(zoneConfig.displayName)
            ? zoneConfig.displayName
            : (string.IsNullOrEmpty(displayName) ? ZoneId.ToString() : displayName);
        public MansionZoneSO ZoneConfig => zoneConfig;

        public static event Action<GameObject, MansionZoneVolume> ActorEnteredZone;

        public void Configure(MansionZoneId id, string title, MansionZoneSO config = null)
        {
            zoneId = id;
            displayName = title;
            zoneConfig = config;
        }

        private void Reset()
        {
            var box = GetComponent<BoxCollider>();
            box.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other != null && other.CompareTag("Player"))
            {
                ActorEnteredZone?.Invoke(other.gameObject, this);
            }
        }
    }
}
