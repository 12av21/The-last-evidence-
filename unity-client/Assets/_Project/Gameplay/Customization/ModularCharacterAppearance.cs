using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Gameplay.Customization
{
    [Serializable]
    public sealed class ModularSlotAnchor
    {
        public CosmeticCategory category;
        public Transform socketTransform;
        public List<GameObject> variantObjects = new List<GameObject>();
    }

    /// <summary>
    /// Applies modular cosmetic loadouts consistently across local and remote multiplayer avatars.
    /// Enforces purely visual changes (zero hitbox, speed, or gameplay stat modifiers).
    /// </summary>
    public sealed class ModularCharacterAppearance : MonoBehaviour
    {
        [SerializeField] private GameObject maleBaseRig;
        [SerializeField] private GameObject femaleBaseRig;
        [SerializeField] private List<ModularSlotAnchor> slotAnchors = new List<ModularSlotAnchor>();

        public EquippedLoadoutState ActiveLoadout { get; private set; } = new EquippedLoadoutState();

        public event Action<EquippedLoadoutState> AppearanceApplied;

        public void ApplyLoadout(EquippedLoadoutState loadout)
        {
            if (loadout == null)
            {
                return;
            }

            ActiveLoadout = loadout;

            if (maleBaseRig != null)
            {
                maleBaseRig.SetActive(loadout.Gender == CharacterGenderModel.Male);
            }
            if (femaleBaseRig != null)
            {
                femaleBaseRig.SetActive(loadout.Gender == CharacterGenderModel.Female);
            }

            ApplySlotSelection(CosmeticCategory.Hairstyle, loadout.HairstyleId);
            ApplySlotSelection(CosmeticCategory.Suit, loadout.OutfitId);
            ApplySlotSelection(CosmeticCategory.Shoes, loadout.ShoesId);
            ApplySlotSelection(CosmeticCategory.Watch, loadout.WatchId);
            ApplySlotSelection(CosmeticCategory.Glasses, loadout.GlassesId);
            ApplySlotSelection(CosmeticCategory.Chain, loadout.ChainId);
            ApplySlotSelection(CosmeticCategory.Backpack, loadout.BackpackId);
            ApplySlotSelection(CosmeticCategory.Hat, loadout.HatId);

            AppearanceApplied?.Invoke(ActiveLoadout);
        }

        private void ApplySlotSelection(CosmeticCategory category, string selectedItemId)
        {
            ModularSlotAnchor anchor = slotAnchors.Find(a => a.category == category);
            if (anchor == null || anchor.variantObjects == null)
            {
                return;
            }

            for (int i = 0; i < anchor.variantObjects.Count; i++)
            {
                GameObject variant = anchor.variantObjects[i];
                if (variant != null)
                {
                    variant.SetActive(!string.IsNullOrEmpty(selectedItemId) && variant.name == selectedItemId);
                }
            }
        }
    }
}
