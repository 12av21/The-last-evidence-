using TMPro;
using UnityEngine;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Networking.Roles;

namespace TheLastEvidence.UI.Roles
{
    /// <summary>
    /// Detective-exclusive HUD action strip (Forensic Scanner, Evidence Inventory, Team Accusation).
    /// Remains disabled on Thief clients.
    /// </summary>
    public sealed class DetectiveHudPanelController : MonoBehaviour
    {
        [SerializeField] private GameObject detectivePanelRoot;
        [SerializeField] private TMP_Text collectedCluesCountText;

        private LocalPrivateRoleStore _roleStore;

        public bool IsPanelActive => detectivePanelRoot != null && detectivePanelRoot.activeSelf;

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

        public void SetCollectedCluesCount(int count)
        {
            if (collectedCluesCountText != null)
            {
                collectedCluesCountText.text = $"Clues: {count}";
            }
        }

        private void OnRoleRevealed(PlayerRole role, System.Collections.Generic.IReadOnlyList<ObjectiveItemState> _)
        {
            ApplyVisibility(role);
        }

        private void ApplyVisibility(PlayerRole role)
        {
            if (detectivePanelRoot != null)
            {
                detectivePanelRoot.SetActive(role == PlayerRole.Detective);
            }
        }
    }
}
