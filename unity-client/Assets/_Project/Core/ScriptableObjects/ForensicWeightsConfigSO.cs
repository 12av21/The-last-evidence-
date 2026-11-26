using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Config
{
    [Serializable]
    public sealed class EvidenceCategoryWeight
    {
        public EvidenceCategory category;
        public float suspicionWeight = 15f;
    }

    [CreateAssetMenu(
        fileName = "ForensicWeightsConfig",
        menuName = "TheLastEvidence/Config/Forensic Weights Config")]
    public sealed class ForensicWeightsConfigSO : ScriptableObject
    {
        [Header("Weighted Evidence Scores")]
        public List<EvidenceCategoryWeight> categoryWeights = new List<EvidenceCategoryWeight>
        {
            new EvidenceCategoryWeight { category = EvidenceCategory.Fingerprints, suspicionWeight = 30f },
            new EvidenceCategoryWeight { category = EvidenceCategory.CctvRecordings, suspicionWeight = 25f },
            new EvidenceCategoryWeight { category = EvidenceCategory.TamperingIndicators, suspicionWeight = 20f },
            new EvidenceCategoryWeight { category = EvidenceCategory.BloodTraces, suspicionWeight = 22f },
            new EvidenceCategoryWeight { category = EvidenceCategory.Footprints, suspicionWeight = 15f },
            new EvidenceCategoryWeight { category = EvidenceCategory.AccessLogs, suspicionWeight = 16f },
            new EvidenceCategoryWeight { category = EvidenceCategory.ToolMarks, suspicionWeight = 14f },
            new EvidenceCategoryWeight { category = EvidenceCategory.BrokenObjects, suspicionWeight = 12f },
            new EvidenceCategoryWeight { category = EvidenceCategory.MissingValuables, suspicionWeight = 18f },
            new EvidenceCategoryWeight { category = EvidenceCategory.SuspiciousRoomActivity, suspicionWeight = 10f }
        };

        [Header("Integrity, Alibi & Tampering Modifiers")]
        public float confirmedTamperingBonus = 20f;
        public float verifiedInnocentAlibiReduction = 18f;
        [Range(0.1f, 1.0f)] public float contaminatedConfidenceMultiplier = 0.50f;
        [Range(0.05f, 1.0f)] public float minimumBaselineSuspicion = 1.0f;

        [Header("Final Team Accusation Rules")]
        [Min(1)] public int minimumSubmittedCluesToAccuse = 1;
        [Min(1)] public int maxTeamAccusationsClassic = 1;
        [Range(0.5f, 1.0f)] public float teamVoteConsensusRatio = 0.6f; // e.g. 3 of 5 detectives
        public int wrongAccusationScorePenalty = -10;
        public float wrongAccusationTimePenaltySec = 120f;

        public float GetWeight(EvidenceCategory category)
        {
            for (int i = 0; i < categoryWeights.Count; i++)
            {
                if (categoryWeights[i].category == category)
                {
                    return categoryWeights[i].suspicionWeight;
                }
            }
            return 10f;
        }
    }
}
