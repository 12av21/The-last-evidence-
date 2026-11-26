using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Gameplay.Environment
{
    public sealed class EvidenceSpawnPoint : MonoBehaviour
    {
        [SerializeField] private string spawnPointId = "spawn_01";
        [SerializeField] private MansionZoneId zoneId = MansionZoneId.MainEntrance;
        [SerializeField] private bool hiddenInsideContainer;
        [SerializeField] private List<EvidenceCategory> supportedCategories = new List<EvidenceCategory>();

        public string SpawnPointId => spawnPointId;
        public MansionZoneId ZoneId => zoneId;
        public bool HiddenInsideContainer => hiddenInsideContainer;
        public IReadOnlyList<EvidenceCategory> SupportedCategories => supportedCategories;
        public bool IsOccupied { get; private set; }
        public bool IsRevealed { get; private set; }

        public event Action<EvidenceSpawnPoint> EvidenceRevealed;

        public void Configure(string id, MansionZoneId zone, bool insideContainer, params EvidenceCategory[] categories)
        {
            spawnPointId = id;
            zoneId = zone;
            hiddenInsideContainer = insideContainer;
            supportedCategories.Clear();
            if (categories != null)
            {
                supportedCategories.AddRange(categories);
            }
            IsRevealed = !insideContainer;
        }

        public void MarkOccupied(bool occupied)
        {
            IsOccupied = occupied;
            IsRevealed = occupied && !hiddenInsideContainer;
        }

        public void RevealContainedEvidence()
        {
            if (IsOccupied && !IsRevealed)
            {
                IsRevealed = true;
                EvidenceRevealed?.Invoke(this);
            }
        }
    }
}
