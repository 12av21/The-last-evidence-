using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Config
{
    [Serializable]
    public sealed class EvidenceCategoryRule
    {
        public EvidenceCategory category;
        [Range(0.1f, 1.0f)] public float baseReliability = 0.85f;
        public string defaultEventPrefix = "EVT";
        public bool destroyableByThief = true;
    }

    [CreateAssetMenu(
        fileName = "EvidenceSpawnConfig",
        menuName = "TheLastEvidence/Config/Evidence Spawn Config")]
    public sealed class EvidenceSpawnConfigSO : ScriptableObject
    {
        [Header("Match Spawn Budgets")]
        [Min(5)] public int targetEvidenceCountPerMatch = 18;
        [Min(1f)] public float maxCollectDistanceMeters = 3.0f;
        [Min(1f)] public float forensicScannerRangeMeters = 8.0f;
        [Min(1f)] public float forensicMachineInteractRangeMeters = 3.5f;

        [Header("Category Rules (All 10 Types)")]
        public List<EvidenceCategoryRule> categoryRules = new List<EvidenceCategoryRule>
        {
            new EvidenceCategoryRule { category = EvidenceCategory.Fingerprints, baseReliability = 0.92f, defaultEventPrefix = "FP", destroyableByThief = true },
            new EvidenceCategoryRule { category = EvidenceCategory.Footprints, baseReliability = 0.78f, defaultEventPrefix = "FT", destroyableByThief = true },
            new EvidenceCategoryRule { category = EvidenceCategory.CctvRecordings, baseReliability = 0.90f, defaultEventPrefix = "CCTV", destroyableByThief = true },
            new EvidenceCategoryRule { category = EvidenceCategory.BrokenObjects, baseReliability = 0.80f, defaultEventPrefix = "BRK", destroyableByThief = true },
            new EvidenceCategoryRule { category = EvidenceCategory.BloodTraces, baseReliability = 0.94f, defaultEventPrefix = "BLD", destroyableByThief = true },
            new EvidenceCategoryRule { category = EvidenceCategory.MissingValuables, baseReliability = 0.86f, defaultEventPrefix = "VAL", destroyableByThief = false },
            new EvidenceCategoryRule { category = EvidenceCategory.AccessLogs, baseReliability = 0.88f, defaultEventPrefix = "LOG", destroyableByThief = true },
            new EvidenceCategoryRule { category = EvidenceCategory.ToolMarks, baseReliability = 0.82f, defaultEventPrefix = "TL", destroyableByThief = true },
            new EvidenceCategoryRule { category = EvidenceCategory.SuspiciousRoomActivity, baseReliability = 0.75f, defaultEventPrefix = "ACT", destroyableByThief = false },
            new EvidenceCategoryRule { category = EvidenceCategory.TamperingIndicators, baseReliability = 0.90f, defaultEventPrefix = "TMP", destroyableByThief = false }
        };

        public EvidenceCategoryRule GetRule(EvidenceCategory category)
        {
            for (int i = 0; i < categoryRules.Count; i++)
            {
                if (categoryRules[i].category == category)
                {
                    return categoryRules[i];
                }
            }
            return new EvidenceCategoryRule { category = category, baseReliability = 0.80f, defaultEventPrefix = "CLUE", destroyableByThief = true };
        }
    }
}
