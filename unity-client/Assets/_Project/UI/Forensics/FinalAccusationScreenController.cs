using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.UI.Forensics
{
    public sealed class FinalAccusationScreenController : MonoBehaviour
    {
        [SerializeField] private GameObject screenRoot;
        [SerializeField] private TMP_Dropdown suspectDropdown;
        [SerializeField] private TMP_Text voteProgressText;
        [SerializeField] private Button confirmAccusationButton;
        [SerializeField] private Button cancelButton;

        private readonly List<string> _suspectUserIds = new List<string>();

        public event Action<string> AccusationVoteSubmitted;

        private void Awake()
        {
            if (confirmAccusationButton != null)
            {
                confirmAccusationButton.onClick.AddListener(HandleConfirmClicked);
            }
            if (cancelButton != null)
            {
                cancelButton.onClick.AddListener(() => SetVisible(false));
            }
        }

        public void SetVisible(bool visible)
        {
            if (screenRoot != null)
            {
                screenRoot.SetActive(visible);
            }
        }

        public void PopulateSuspects(IReadOnlyList<SuspectRankingEntry> suspects, bool accusationUsed)
        {
            _suspectUserIds.Clear();
            if (suspectDropdown != null)
            {
                suspectDropdown.ClearOptions();
                var labels = new List<string>();
                for (int i = 0; i < suspects.Count; i++)
                {
                    _suspectUserIds.Add(suspects[i].UserId);
                    labels.Add($"#{i + 1} {suspects[i].DisplayName} ({suspects[i].NormalizedSuspicionPercent:0.0}%)");
                }
                suspectDropdown.AddOptions(labels);
            }

            if (confirmAccusationButton != null)
            {
                confirmAccusationButton.interactable = !accusationUsed && _suspectUserIds.Count > 0;
            }
        }

        public void UpdateVoteStatus(string suspectName, int currentVotes, int requiredVotes)
        {
            if (voteProgressText != null)
            {
                voteProgressText.text = $"Team Vote for {suspectName}: {currentVotes}/{requiredVotes}";
            }
        }

        public void MarkAccusationLocked(string message)
        {
            if (confirmAccusationButton != null)
            {
                confirmAccusationButton.interactable = false;
            }
            if (voteProgressText != null)
            {
                voteProgressText.text = message;
            }
        }

        private void HandleConfirmClicked()
        {
            if (suspectDropdown == null || _suspectUserIds.Count == 0)
            {
                return;
            }

            int idx = Mathf.Clamp(suspectDropdown.value, 0, _suspectUserIds.Count - 1);
            AccusationVoteSubmitted?.Invoke(_suspectUserIds[idx]);
        }
    }
}
