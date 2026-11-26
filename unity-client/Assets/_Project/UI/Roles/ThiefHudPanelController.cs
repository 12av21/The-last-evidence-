using TMPro;
using UnityEngine;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Networking.Roles;

namespace TheLastEvidence.UI.Roles
{
    /// <summary>
    /// Secret Thief HUD strip exposing ability slots (Destroy Evidence, Sabotage CCTV,
    /// Noise Distraction, Contaminate Clue, Silent Movement, Escape Gadget).
    /// Strictly disabled on all Detective clients.
    /// </summary>
    public sealed class ThiefHudPanelController : MonoBehaviour
    {
        [SerializeField] private GameObject thiefPanelRoot;
        [SerializeField] private TMP_Text extractionReadinessText;

        private LocalPrivateRoleStore _roleStore;

        public bool IsPanelActive => thiefPanelRoot != null && thiefPanelRoot.activeSelf;

        public void Bind(LocalPrivateRoleStore store)
        {
            if (_roleStore != null)
            {
                _roleStore.RoleRevealed -= OnRoleRevealed;
            }

            _roleStore = store;
            if (_roleStore != null)
            {
                _roleStore.RoleRevealed += OnRoleRevealed;
                if (_roleStore.HasAssignedRole)
                {
                    ApplyVisibility(_roleStore.LocalRole);
                }
            }
        }

        private void OnDestroy()
        {
            if (_roleStore != null)
            {
                _roleStore.RoleRevealed -= OnRoleRevealed;
            }
        }

        public void SetExtractionStatus(string statusText)
        {
            if (extractionReadinessText != null)
            {
                extractionReadinessText.text = statusText;
            }
        }

        private void OnRoleRevealed(PlayerRole role, System.Collections.Generic.IReadOnlyList<ObjectiveItemState> _)
        {
            ApplyVisibility(role);
        }

        private void ApplyVisibility(PlayerRole role)
        {
            if (thiefPanelRoot != null)
            {
                thiefPanelRoot.SetActive(role == PlayerRole.Thief);
            }
        }
    }
}
