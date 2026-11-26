using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Config
{
    [Serializable]
    public sealed class ThiefAbilitySpec
    {
        public ThiefAbilityType ability;
        public string displayName;
        [Min(1f)] public float cooldownSeconds = 25f;
        [Min(1)] public int maxCharges = 3;
        [Min(0f)] public float activeDurationSeconds = 8f;
        [Min(0.5f)] public float actionRangeMeters = 3.2f;
        public string audioCueId = "sfx_thief_action";
    }

    [CreateAssetMenu(
        fileName = "ThiefAbilityConfig",
        menuName = "TheLastEvidence/Config/Thief Ability Config")]
    public sealed class ThiefAbilityConfigSO : ScriptableObject
    {
        [Header("Contamination & Gadget Multipliers")]
        [Range(0.1f, 0.8f)] public float contaminationReliabilityPenalty = 0.45f;
        [Range(1.0f, 1.5f)] public float escapeGadgetSpeedMultiplier = 1.28f;

        [Header("All 6 Configurable Abilities")]
        public List<ThiefAbilitySpec> abilities = new List<ThiefAbilitySpec>
        {
            new ThiefAbilitySpec { ability = ThiefAbilityType.EvidenceDestruction, displayName = "Destroy Clue", cooldownSeconds = 30f, maxCharges = 3, activeDurationSeconds = 0f, actionRangeMeters = 3.0f, audioCueId = "sfx_destroy_clue" },
            new ThiefAbilitySpec { ability = ThiefAbilityType.CctvSabotage, displayName = "Sabotage CCTV", cooldownSeconds = 35f, maxCharges = 3, activeDurationSeconds = 25f, actionRangeMeters = 5.0f, audioCueId = "sfx_cctv_sabotage" },
            new ThiefAbilitySpec { ability = ThiefAbilityType.NoiseDistraction, displayName = "Noise Decoy", cooldownSeconds = 22f, maxCharges = 4, activeDurationSeconds = 6f, actionRangeMeters = 18.0f, audioCueId = "sfx_noise_decoy" },
            new ThiefAbilitySpec { ability = ThiefAbilityType.EvidenceContamination, displayName = "Contaminate", cooldownSeconds = 25f, maxCharges = 3, activeDurationSeconds = 0f, actionRangeMeters = 3.0f, audioCueId = "sfx_contaminate" },
            new ThiefAbilitySpec { ability = ThiefAbilityType.SilentMovement, displayName = "Silent Step", cooldownSeconds = 24f, maxCharges = 4, activeDurationSeconds = 10f, actionRangeMeters = 0f, audioCueId = "sfx_silent_step" },
            new ThiefAbilitySpec { ability = ThiefAbilityType.EmergencyEscapeGadget, displayName = "Escape Surge", cooldownSeconds = 45f, maxCharges = 2, activeDurationSeconds = 4.5f, actionRangeMeters = 0f, audioCueId = "sfx_escape_gadget" }
        };

        public ThiefAbilitySpec GetSpec(ThiefAbilityType type)
        {
            for (int i = 0; i < abilities.Count; i++)
            {
                if (abilities[i].ability == type)
                {
                    return abilities[i];
                }
            }
            return new ThiefAbilitySpec { ability = type, displayName = type.ToString(), cooldownSeconds = 30f, maxCharges = 2 };
        }
    }
}
