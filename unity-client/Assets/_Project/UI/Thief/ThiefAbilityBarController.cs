using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.UI.Thief
{
    [Serializable]
    public sealed class ThiefAbilitySlotBinding
    {
        public ThiefAbilityType ability;
        public Button button;
        public TMP_Text chargeText;
        public TMP_Text cooldownText;
    }

    public sealed class ThiefAbilityBarController : MonoBehaviour
    {
        [SerializeField] private List<ThiefAbilitySlotBinding> slots = new List<ThiefAbilitySlotBinding>();

        public event Action<ThiefAbilityType> AbilityRequested;

        private void Awake()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                ThiefAbilityType captured = slots[i].ability;
                if (slots[i].button != null)
                {
                    slots[i].button.onClick.AddListener(() => AbilityRequested?.Invoke(captured));
                }
            }
        }

        public void ApplyStates(IReadOnlyList<ThiefAbilityRuntimeState> states)
        {
            if (states == null)
            {
                return;
            }

            for (int i = 0; i < states.Count; i++)
            {
                ThiefAbilityRuntimeState st = states[i];
                ThiefAbilitySlotBinding binding = slots.Find(s => s.ability == st.Ability);
                if (binding == null) continue;

                if (binding.chargeText != null)
                {
                    binding.chargeText.text = $"{st.RemainingCharges}/{st.MaxCharges}";
                }

                if (binding.cooldownText != null)
                {
                    binding.cooldownText.text = st.CooldownRemainingSec > 0.1f
                        ? $"{Mathf.CeilToInt(st.CooldownRemainingSec)}s"
                        : "READY";
                }

                if (binding.button != null)
                {
                    binding.button.interactable = st.RemainingCharges > 0 && st.CooldownRemainingSec <= 0f;
                }
            }
        }
    }
}
