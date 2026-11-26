using System;
using System.Collections.Generic;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Math
{
    public enum CosmeticEquipResult
    {
        Success = 0,
        ItemNotFound = 1,
        NotOwned = 2,
        InvalidSnapshot = 3
    }

    public enum CosmeticPurchaseResult
    {
        Success = 0,
        ItemNotFound = 1,
        AlreadyOwned = 2,
        InsufficientCoins = 3,
        InvalidSnapshot = 4
    }

    /// <summary>
    /// Pure deterministic progression, currency, and ownership-gated cosmetic validation math.
    /// Zero gameplay stat modifiers exist in cosmetic equip or unlock paths.
    /// </summary>
    public static class ProgressionMath
    {
        public static void ApplyMatchRewards(
            PlayerProgressionSnapshot snapshot,
            ProgressionConfigSO config,
            int matchScore,
            bool wonMatch)
        {
            if (snapshot == null || config == null)
            {
                return;
            }

            int xpGain = config.baseMatchParticipationXp
                         + (wonMatch ? config.winBonusXp : 0)
                         + System.Math.Max(0, matchScore);
            int coinGain = config.baseMatchCoins + (wonMatch ? config.winBonusCoins : 0);

            snapshot.MatchesPlayed += 1;
            if (wonMatch)
            {
                snapshot.Wins += 1;
            }

            snapshot.TotalScore += System.Math.Max(0, matchScore);
            snapshot.Xp += System.Math.Max(0, xpGain);
            snapshot.Coins += System.Math.Max(0, coinGain);
            snapshot.Level = config.ComputeLevelForXp(snapshot.Xp);
        }

        public static CosmeticEquipResult TryEquipOwnedCosmetic(
            PlayerProgressionSnapshot snapshot,
            IReadOnlyList<CosmeticCatalogItem> catalog,
            string itemId)
        {
            if (snapshot == null || snapshot.Loadout == null)
            {
                return CosmeticEquipResult.InvalidSnapshot;
            }

            CosmeticCatalogItem item = FindCatalogItem(catalog, itemId);
            if (item == null)
            {
                return CosmeticEquipResult.ItemNotFound;
            }

            bool owned = item.UnlockedByDefault ||
                         (snapshot.OwnedCosmeticIds != null && snapshot.OwnedCosmeticIds.Contains(item.ItemId));
            if (!owned)
            {
                return CosmeticEquipResult.NotOwned;
            }

            snapshot.Loadout.Equip(item.Category, item.ItemId);
            return CosmeticEquipResult.Success;
        }

        public static CosmeticPurchaseResult TryPurchaseCosmeticWithCoins(
            PlayerProgressionSnapshot snapshot,
            IReadOnlyList<CosmeticCatalogItem> catalog,
            string itemId)
        {
            if (snapshot == null)
            {
                return CosmeticPurchaseResult.InvalidSnapshot;
            }

            CosmeticCatalogItem item = FindCatalogItem(catalog, itemId);
            if (item == null)
            {
                return CosmeticPurchaseResult.ItemNotFound;
            }

            if (snapshot.OwnedCosmeticIds == null)
            {
                snapshot.OwnedCosmeticIds = new List<string>();
            }

            if (item.UnlockedByDefault || snapshot.OwnedCosmeticIds.Contains(item.ItemId))
            {
                return CosmeticPurchaseResult.AlreadyOwned;
            }

            if (snapshot.Coins < item.PriceCoins)
            {
                return CosmeticPurchaseResult.InsufficientCoins;
            }

            snapshot.Coins -= item.PriceCoins;
            snapshot.OwnedCosmeticIds.Add(item.ItemId);
            return CosmeticPurchaseResult.Success;
        }

        public static float ComputeLevelProgressNormalized(PlayerProgressionSnapshot snapshot, ProgressionConfigSO config)
        {
            if (snapshot == null || config == null)
            {
                return 0f;
            }

            int remaining = System.Math.Max(0, snapshot.Xp);
            int level = 1;
            while (true)
            {
                int threshold = config.baseXpPerLevel + ((level - 1) * config.xpStepIncreasePerLevel);
                if (remaining < threshold)
                {
                    return threshold > 0 ? (float)remaining / threshold : 0f;
                }
                remaining -= threshold;
                level++;
            }
        }

        private static CosmeticCatalogItem FindCatalogItem(IReadOnlyList<CosmeticCatalogItem> catalog, string itemId)
        {
            if (catalog == null || string.IsNullOrEmpty(itemId))
            {
                return null;
            }

            for (int i = 0; i < catalog.Count; i++)
            {
                if (catalog[i] != null && string.Equals(catalog[i].ItemId, itemId, StringComparison.Ordinal))
                {
                    return catalog[i];
                }
            }

            return null;
        }
    }
}
