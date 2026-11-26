using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Core.Math;
using TheLastEvidence.Gameplay.Customization;

namespace TheLastEvidence.UI.Progression
{
    /// <summary>
    /// Controls Character Selection (Male/Female rigs), Modular Cosmetic Customization,
    /// and Inventory equipping (including Luxury Vehicles & Helicopter Skins).
    /// All items are purely cosmetic and validated against owned cosmetic IDs.
    /// </summary>
    public sealed class CustomizationAndInventoryController : MonoBehaviour
    {
        [Header("Scene Links")]
        [SerializeField] private ModularCharacterAppearance previewCharacter;

        [Header("UI References")]
        [SerializeField] private TMP_Text selectedCharacterLabel;
        [SerializeField] private TMP_Text activeCategoryLabel;
        [SerializeField] private TMP_Text catalogListText;
        [SerializeField] private TMP_Text statusFeedbackText;
        [SerializeField] private Button selectMaleButton;
        [SerializeField] private Button selectFemaleButton;

        private readonly List<CosmeticCatalogItem> _catalog = new List<CosmeticCatalogItem>();
        private PlayerProgressionSnapshot _snapshot;
        private CosmeticCategory _activeCategory = CosmeticCategory.Suit;

        public CosmeticCategory ActiveCategory => _activeCategory;

        public event Action<EquippedLoadoutState> LoadoutUpdated;
        public event Action<string> PurchaseRequested;

        private void Awake()
        {
            if (selectMaleButton != null)
            {
                selectMaleButton.onClick.AddListener(() => SelectGender(CharacterGenderModel.Male, "det_male_01"));
            }
            if (selectFemaleButton != null)
            {
                selectFemaleButton.onClick.AddListener(() => SelectGender(CharacterGenderModel.Female, "det_female_01"));
            }
        }

        public void BindState(PlayerProgressionSnapshot snapshot, IReadOnlyList<CosmeticCatalogItem> catalogItems)
        {
            _snapshot = snapshot;
            _catalog.Clear();
            if (catalogItems != null)
            {
                _catalog.AddRange(catalogItems);
            }

            if (_snapshot != null && previewCharacter != null)
            {
                previewCharacter.ApplyLoadout(_snapshot.Loadout);
            }

            RefreshView();
        }

        public void SelectCategory(CosmeticCategory category)
        {
            _activeCategory = category;
            RefreshView();
        }

        public void SelectGender(CharacterGenderModel gender, string characterId)
        {
            if (_snapshot == null || _snapshot.Loadout == null)
            {
                return;
            }

            _snapshot.Loadout.Gender = gender;
            _snapshot.Loadout.CharacterId = string.IsNullOrEmpty(characterId) ? _snapshot.Loadout.CharacterId : characterId;

            if (previewCharacter != null)
            {
                previewCharacter.ApplyLoadout(_snapshot.Loadout);
            }

            LoadoutUpdated?.Invoke(_snapshot.Loadout);
            SetStatus($"Selected {gender} detective model.");
            RefreshView();
        }

        public CosmeticEquipResult TryEquipItem(string itemId)
        {
            CosmeticEquipResult result = ProgressionMath.TryEquipOwnedCosmetic(_snapshot, _catalog, itemId);
            if (result == CosmeticEquipResult.Success)
            {
                if (previewCharacter != null)
                {
                    previewCharacter.ApplyLoadout(_snapshot.Loadout);
                }

                LoadoutUpdated?.Invoke(_snapshot.Loadout);
                SetStatus($"Equipped {itemId} (purely cosmetic).");
                RefreshView();
            }
            else
            {
                SetStatus(result == CosmeticEquipResult.NotOwned
                    ? "Item locked. Unlock in shop or inventory first."
                    : $"Equip failed: {result}");
            }

            return result;
        }

        public CosmeticPurchaseResult TryUnlockWithCoins(string itemId)
        {
            CosmeticPurchaseResult result = ProgressionMath.TryPurchaseCosmeticWithCoins(_snapshot, _catalog, itemId);
            if (result == CosmeticPurchaseResult.Success)
            {
                PurchaseRequested?.Invoke(itemId);
                SetStatus($"Unlocked {itemId}! Ready to equip.");
                RefreshView();
            }
            else
            {
                SetStatus($"Unlock failed: {result}");
            }

            return result;
        }

        public void RefreshView()
        {
            if (_snapshot == null)
            {
                return;
            }

            if (selectedCharacterLabel != null && _snapshot.Loadout != null)
            {
                selectedCharacterLabel.text = $"Model: {_snapshot.Loadout.Gender} ({_snapshot.Loadout.CharacterId}) | Coins: {_snapshot.Coins}";
            }

            if (activeCategoryLabel != null)
            {
                activeCategoryLabel.text = $"Category: {_activeCategory}";
            }

            if (catalogListText != null)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < _catalog.Count; i++)
                {
                    CosmeticCatalogItem item = _catalog[i];
                    if (item == null || item.Category != _activeCategory)
                    {
                        continue;
                    }

                    bool owned = item.UnlockedByDefault || _snapshot.OwnedCosmeticIds.Contains(item.ItemId);
                    sb.Append(item.DisplayName)
                      .Append(" [").Append(item.Rarity).Append("] — ")
                      .AppendLine(owned ? "OWNED" : $"{item.PriceCoins} Coins");
                }

                catalogListText.text = sb.Length > 0 ? sb.ToString() : "No items in this category.";
            }
        }

        private void SetStatus(string message)
        {
            if (statusFeedbackText != null)
            {
                statusFeedbackText.text = message;
            }
        }
    }
}
