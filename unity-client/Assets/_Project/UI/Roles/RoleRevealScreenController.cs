using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Networking.Roles;

namespace TheLastEvidence.UI.Roles
{
    /// <summary>
    /// Displays the private Role Reveal screen to the local player only.
    /// Never displays or stores any other player's role.
    /// </summary>
    public sealed class RoleRevealScreenController : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text roleTitleText;
        [SerializeField] private TMP_Text roleSubtitleText;
        [SerializeField] private TMP_Text objectivesPreviewText;
        [SerializeField] private Image accentBanner;
        [SerializeField] private Color detectiveAccent = new Color(0.18f, 0.55f, 0.88f, 1f);
        [SerializeField] private Color thiefAccent = new Color(0.78f, 0.16f, 0.22f, 1f);

        private LocalPrivateRoleStore _roleStore;
        private float _autoHideTimer;

        public bool IsVisible => panelRoot != null && panelRoot.activeSelf;

        public void Bind(LocalPrivateRoleStore store, float displaySeconds = 6f)
        {
            if (_roleStore != null)
            {
                _roleStore.RoleRevealed -= HandleRoleRevealed;
            }

            _roleStore = store;
            _autoHideTimer = displaySeconds;

            if (_roleStore != null)
            {
                _roleStore.RoleRevealed += HandleRoleRevealed;
                if (_roleStore.HasAssignedRole)
                {
                    HandleRoleRevealed(_roleStore.LocalRole, _roleStore.Objectives);
                }
            }
        }

        private void OnDestroy()
        {
            if (_roleStore != null)
            {
                _roleStore.RoleRevealed -= HandleRoleRevealed;
            }
        }

        private void Update()
        {
            if (IsVisible && _autoHideTimer > 0f)
            {
                _autoHideTimer -= Time.deltaTime;
                if (_autoHideTimer <= 0f)
                {
                    Hide();
                }
            }
        }

        public void Hide()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void HandleRoleRevealed(PlayerRole role, IReadOnlyList<ObjectiveItemState> objectives)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            bool isThief = role == PlayerRole.Thief;

            if (roleTitleText != null)
            {
                roleTitleText.text = isThief ? "SECRET THIEF" : "DETECTIVE";
            }

            if (roleSubtitleText != null)
            {
                roleSubtitleText.text = isThief
                    ? "Blend in with the detectives. Destroy evidence, sabotage CCTV, and escape by helicopter."
                    : "Investigate Billionaire Mansion, analyze clues in the lab, and expose the hidden thief.";
            }

            if (accentBanner != null)
            {
                accentBanner.color = isThief ? thiefAccent : detectiveAccent;
            }

            if (objectivesPreviewText != null)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < objectives.Count; i++)
                {
                    sb.Append("• ").AppendLine(objectives[i].Title);
                }
                objectivesPreviewText.text = sb.ToString();
            }
        }
    }
}
