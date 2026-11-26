using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Config
{
    [CreateAssetMenu(
        fileName = "MansionZone",
        menuName = "TheLastEvidence/Environment/Mansion Zone")]
    public sealed class MansionZoneSO : ScriptableObject
    {
        public MansionZoneId zoneId;
        public string displayName;
        public bool isIndoor = true;
        public bool isRestrictedAccess;
        public bool supportsCctvCoverage = true;

        [Header("Lighting & Audio Mood")]
        public Color ambientTint = new Color(0.95f, 0.88f, 0.78f);
        [Range(0.2f, 2.0f)] public float ambientIntensity = 1.0f;
        public string ambientAudioCueId = "amb_mansion_interior";

        [Header("Evidence Spawn Configuration")]
        [Min(0)] public int minEvidenceSpawns = 1;
        [Min(1)] public int maxEvidenceSpawns = 4;
        public List<EvidenceCategory> allowedEvidenceCategories = new List<EvidenceCategory>();
    }
}
