using System;
using System.Collections.Generic;

namespace TheLastEvidence.Core.Contracts
{
    public enum CharacterGenderModel
    {
        Male = 0,
        Female = 1
    }

    public enum CosmeticCategory
    {
        Hairstyle = 0,
        Suit = 1,
        CasualOutfit = 2,
        LuxuryClothing = 3,
        Shoes = 4,
        Watch = 5,
        Glasses = 6,
        Chain = 7,
        Backpack = 8,
        Hat = 9,
        Emote = 10,
        CharacterSkin = 11,
        HelicopterSkin = 12,
        SportsCar = 13,
        Suv = 14,
        Motorcycle = 15,
        SpecialAnimation = 16
    }

    public enum SoloAiDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2
    }

    /// <summary>
    /// Purely cosmetic character loadout synchronized across multiplayer clients.
    /// Contains zero gameplay stat modifiers to uphold competitive fairness.
    /// </summary>
    [Serializable]
    public sealed class EquippedLoadoutState
    {
        public string CharacterId = "det_male_01";
        public CharacterGenderModel Gender = CharacterGenderModel.Male;
        public string HairstyleId;
        public string OutfitId;
        public string ShoesId;
        public string WatchId;
        public string GlassesId;
        public string ChainId;
        public string BackpackId;
        public string HatId;
        public string SkinId;
        public string HelicopterSkinId;
        public string VehicleId;
        public string SelectedEmoteId;
        public string SpecialAnimationId;

        public void Equip(CosmeticCategory category, string itemId)
        {
            switch (category)
            {
                case CosmeticCategory.Hairstyle: HairstyleId = itemId; break;
                case CosmeticCategory.Suit:
                case CosmeticCategory.CasualOutfit:
                case CosmeticCategory.LuxuryClothing: OutfitId = itemId; break;
                case CosmeticCategory.Shoes: ShoesId = itemId; break;
                case CosmeticCategory.Watch: WatchId = itemId; break;
                case CosmeticCategory.Glasses: GlassesId = itemId; break;
                case CosmeticCategory.Chain: ChainId = itemId; break;
                case CosmeticCategory.Backpack: BackpackId = itemId; break;
                case CosmeticCategory.Hat: HatId = itemId; break;
                case CosmeticCategory.CharacterSkin: SkinId = itemId; break;
                case CosmeticCategory.HelicopterSkin: HelicopterSkinId = itemId; break;
                case CosmeticCategory.SportsCar:
                case CosmeticCategory.Suv:
                case CosmeticCategory.Motorcycle: VehicleId = itemId; break;
                case CosmeticCategory.Emote: SelectedEmoteId = itemId; break;
                case CosmeticCategory.SpecialAnimation: SpecialAnimationId = itemId; break;
            }
        }
    }

    [Serializable]
    public sealed class CosmeticCatalogItem
    {
        public string ItemId;
        public string DisplayName;
        public CosmeticCategory Category;
        public string Rarity;
        public int PriceCoins;
        public string AddressableKey;
        public bool UnlockedByDefault;
    }

    [Serializable]
    public sealed class PlayerProgressionSnapshot
    {
        public string UserId;
        public string Username;
        public int Level = 1;
        public int Xp;
        public int Coins;
        public int TotalScore;
        public int MatchesPlayed;
        public int Wins;
        public List<string> OwnedCosmeticIds = new List<string>();
        public EquippedLoadoutState Loadout = new EquippedLoadoutState();
    }

    [Serializable]
    public struct LeaderboardRow
    {
        public int Rank;
        public string UserId;
        public string DisplayName;
        public int TotalScore;
        public int Wins;
    }

    [Serializable]
    public struct AchievementProgressRow
    {
        public string AchievementId;
        public string Title;
        public string Description;
        public int Progress;
        public int Target;
        public bool Unlocked;
    }
}
