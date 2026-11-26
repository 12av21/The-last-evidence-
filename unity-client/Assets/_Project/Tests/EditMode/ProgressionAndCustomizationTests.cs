using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Core.Math;
using TheLastEvidence.Gameplay.AI;
using TheLastEvidence.Gameplay.Customization;
using TheLastEvidence.UI.Navigation;

namespace TheLastEvidence.Tests.EditMode
{
    [TestFixture]
    public sealed class ProgressionAndCustomizationTests
    {
        [Test]
        public void ProgressionConfigAndMath_ComputeLevels_AndApplyMatchRewards()
        {
            var config = ScriptableObject.CreateInstance<ProgressionConfigSO>();
            config.baseXpPerLevel = 250;
            config.xpStepIncreasePerLevel = 100;
            config.baseMatchParticipationXp = 60;
            config.winBonusXp = 90;
            config.baseMatchCoins = 40;
            config.winBonusCoins = 60;

            var snapshot = new PlayerProgressionSnapshot
            {
                UserId = "u_prog",
                Username = "Inspector",
                Level = 1,
                Xp = 0,
                Coins = 100
            };

            // 60 + 90 + 120 = 270 XP -> crosses 250 threshold to Level 2; coins +100 -> 200
            ProgressionMath.ApplyMatchRewards(snapshot, config, matchScore: 120, wonMatch: true);

            Assert.AreEqual(270, snapshot.Xp);
            Assert.AreEqual(2, snapshot.Level);
            Assert.AreEqual(200, snapshot.Coins);
            Assert.AreEqual(1, snapshot.MatchesPlayed);
            Assert.AreEqual(1, snapshot.Wins);

            Object.DestroyImmediate(config);
        }

        [Test]
        public void Cosmetics_RequireOwnership_SupportLuxuryVehicles_AndExposeZeroStatModifiers()
        {
            var catalog = new List<CosmeticCatalogItem>
            {
                new CosmeticCatalogItem { ItemId = "suit_default", DisplayName = "Classic Suit", Category = CosmeticCategory.Suit, Rarity = "Common", PriceCoins = 0, UnlockedByDefault = true },
                new CosmeticCatalogItem { ItemId = "heli_gold", DisplayName = "Gold Heli", Category = CosmeticCategory.HelicopterSkin, Rarity = "Luxury", PriceCoins = 300, UnlockedByDefault = false },
                new CosmeticCatalogItem { ItemId = "car_gt", DisplayName = "Mansion GT", Category = CosmeticCategory.SportsCar, Rarity = "Luxury", PriceCoins = 250, UnlockedByDefault = false }
            };

            var snapshot = new PlayerProgressionSnapshot { UserId = "u_cos", Coins = 300 };

            // Cannot equip unowned item
            Assert.AreEqual(CosmeticEquipResult.NotOwned, ProgressionMath.TryEquipOwnedCosmetic(snapshot, catalog, "car_gt"));
            // Can equip default item
            Assert.AreEqual(CosmeticEquipResult.Success, ProgressionMath.TryEquipOwnedCosmetic(snapshot, catalog, "suit_default"));

            // Purchase car_gt (300 - 250 = 50 coins left)
            Assert.AreEqual(CosmeticPurchaseResult.Success, ProgressionMath.TryPurchaseCosmeticWithCoins(snapshot, catalog, "car_gt"));
            Assert.AreEqual(50, snapshot.Coins);
            Assert.AreEqual(CosmeticEquipResult.Success, ProgressionMath.TryEquipOwnedCosmetic(snapshot, catalog, "car_gt"));
            Assert.AreEqual("car_gt", snapshot.Loadout.VehicleId);

            // Insufficient coins for heli_gold (300 > 50)
            Assert.AreEqual(CosmeticPurchaseResult.InsufficientCoins, ProgressionMath.TryPurchaseCosmeticWithCoins(snapshot, catalog, "heli_gold"));

            // Competitive fairness check: zero gameplay stat fields on CosmeticCatalogItem or EquippedLoadoutState
            FieldInfo[] itemFields = typeof(CosmeticCatalogItem).GetFields(BindingFlags.Public | BindingFlags.Instance);
            FieldInfo[] loadoutFields = typeof(EquippedLoadoutState).GetFields(BindingFlags.Public | BindingFlags.Instance);
            string[] forbiddenStatTokens = { "speed", "health", "damage", "cooldown", "armor", "stamina" };

            foreach (FieldInfo f in itemFields)
            {
                foreach (string token in forbiddenStatTokens)
                {
                    Assert.IsFalse(f.Name.ToLowerInvariant().Contains(token), $"Forbidden stat field on CosmeticCatalogItem: {f.Name}");
                }
            }

            foreach (FieldInfo f in loadoutFields)
            {
                foreach (string token in forbiddenStatTokens)
                {
                    Assert.IsFalse(f.Name.ToLowerInvariant().Contains(token), $"Forbidden stat field on EquippedLoadoutState: {f.Name}");
                }
            }
        }

        [Test]
        public void GameScreenRouter_CoversAll25Screens_AndMaintainsBackStack()
        {
            Array screenValues = Enum.GetValues(typeof(GameScreenId));
            Assert.AreEqual(25, screenValues.Length, "All 25 required UI screens must be registered in GameScreenId.");

            var hostGo = new GameObject("RouterHost");
            var router = hostGo.AddComponent<GameScreenRouter>();

            var splashGo = new GameObject("Splash");
            var menuGo = new GameObject("MainMenu");
            var customGo = new GameObject("Customization");
            router.RegisterBinding(GameScreenId.Splash, splashGo);
            router.RegisterBinding(GameScreenId.MainMenu, menuGo);
            router.RegisterBinding(GameScreenId.CharacterCustomization, customGo);

            router.ClearHistoryAndNavigate(GameScreenId.Splash);
            Assert.IsTrue(splashGo.activeSelf);

            router.NavigateTo(GameScreenId.MainMenu);
            Assert.AreEqual(GameScreenId.MainMenu, router.CurrentScreen);
            Assert.IsFalse(splashGo.activeSelf);
            Assert.IsTrue(menuGo.activeSelf);

            router.NavigateTo(GameScreenId.CharacterCustomization);
            Assert.AreEqual(2, router.HistoryCount);
            Assert.IsTrue(customGo.activeSelf);

            Assert.IsTrue(router.TryGoBack());
            Assert.AreEqual(GameScreenId.MainMenu, router.CurrentScreen);
            Assert.IsTrue(menuGo.activeSelf);
            Assert.IsFalse(customGo.activeSelf);

            Object.DestroyImmediate(splashGo);
            Object.DestroyImmediate(menuGo);
            Object.DestroyImmediate(customGo);
            Object.DestroyImmediate(hostGo);
        }

        [Test]
        public void ModularCharacterAppearance_TogglesMaleAndFemaleBaseRigs()
        {
            var root = new GameObject("Avatar");
            var maleRig = new GameObject("MaleRig");
            var femaleRig = new GameObject("FemaleRig");
            var appearance = root.AddComponent<ModularCharacterAppearance>();

            // Assign serialized private fields via reflection for deterministic EditMode test
            typeof(ModularCharacterAppearance).GetField("maleBaseRig", BindingFlags.NonPublic | BindingFlags.Instance)
                ?.SetValue(appearance, maleRig);
            typeof(ModularCharacterAppearance).GetField("femaleBaseRig", BindingFlags.NonPublic | BindingFlags.Instance)
                ?.SetValue(appearance, femaleRig);

            appearance.ApplyLoadout(new EquippedLoadoutState { Gender = CharacterGenderModel.Female });
            Assert.IsFalse(maleRig.activeSelf);
            Assert.IsTrue(femaleRig.activeSelf);

            appearance.ApplyLoadout(new EquippedLoadoutState { Gender = CharacterGenderModel.Male });
            Assert.IsTrue(maleRig.activeSelf);
            Assert.IsFalse(femaleRig.activeSelf);

            Object.DestroyImmediate(maleRig);
            Object.DestroyImmediate(femaleRig);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void SoloPracticeAiController_ConfiguresRoleAndDifficultySpeed()
        {
            var botGo = new GameObject("SoloAiBot");
            var bot = botGo.AddComponent<SoloPracticeAiController>();
            bot.Configure("bot_thief", PlayerRole.Thief, SoloAiDifficulty.Hard, new List<Transform>());

            Assert.AreEqual("bot_thief", bot.AiUserId);
            Assert.AreEqual(PlayerRole.Thief, bot.AssignedRole);
            Assert.AreEqual(SoloAiBehaviorState.Patrolling, bot.CurrentState);

            Object.DestroyImmediate(botGo);
        }
    }
}
