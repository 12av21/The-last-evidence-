using UnityEngine;

namespace TheLastEvidence.Core.Config
{
    [CreateAssetMenu(
        fileName = "ProgressionConfig",
        menuName = "TheLastEvidence/Config/Progression Config")]
    public sealed class ProgressionConfigSO : ScriptableObject
    {
        [Header("XP & Level Curve")]
        [Min(50)] public int baseXpPerLevel = 250;
        [Min(10)] public int xpStepIncreasePerLevel = 100;

        [Header("Match Rewards")]
        [Min(0)] public int baseMatchParticipationXp = 60;
        [Min(0)] public int winBonusXp = 90;
        [Min(0)] public int baseMatchCoins = 40;
        [Min(0)] public int winBonusCoins = 60;

        public int ComputeLevelForXp(int totalXp)
        {
            int remaining = Mathf.Max(0, totalXp);
            int level = 1;

            while (true)
            {
                int threshold = baseXpPerLevel + ((level - 1) * xpStepIncreasePerLevel);
                if (remaining < threshold)
                {
                    break;
                }
                remaining -= threshold;
                level++;
            }

            return level;
        }
    }
}
