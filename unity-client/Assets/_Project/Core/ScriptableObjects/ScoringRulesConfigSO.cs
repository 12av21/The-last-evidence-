using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Config
{
    [Serializable]
    public sealed class ModeScoringProfile
    {
        public GameModeType mode = GameModeType.ClassicMultiplayer;
        public int validClueDiscoveredPoints = 4;
        public int pointsPerTenMinutesElapsed = -1;
        public int correctAccusationPoints = 20;
        public int successfulThiefEscapePoints = 30;
        public int successfulEvidenceDestructionPoints = 3;
        public int detectTamperingPoints = 5;
        public int duplicateCluePoints = 0;
        public bool applyTimePenalty = true;
    }

    [CreateAssetMenu(
        fileName = "ScoringRulesConfig",
        menuName = "TheLastEvidence/Config/Scoring Rules Config")]
    public sealed class ScoringRulesConfigSO : ScriptableObject
    {
        public List<ModeScoringProfile> modeProfiles = new List<ModeScoringProfile>
        {
            new ModeScoringProfile { mode = GameModeType.ClassicMultiplayer, applyTimePenalty = true },
            new ModeScoringProfile { mode = GameModeType.SoloPractice, applyTimePenalty = true },
            new ModeScoringProfile { mode = GameModeType.PrivateRoom, applyTimePenalty = true }
        };

        public ModeScoringProfile GetProfile(GameModeType mode)
        {
            for (int i = 0; i < modeProfiles.Count; i++)
            {
                if (modeProfiles[i].mode == mode)
                {
                    return modeProfiles[i];
                }
            }
            return new ModeScoringProfile { mode = mode };
        }
    }
}
