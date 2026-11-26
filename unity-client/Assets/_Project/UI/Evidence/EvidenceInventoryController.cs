using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.UI.Evidence
{
    public sealed class EvidenceInventoryController : MonoBehaviour
    {
        [SerializeField] private GameObject inventoryPanelRoot;
        [SerializeField] private TMP_Text listSummaryText;
        [SerializeField] private TMP_Text countBadgeText;

        private readonly List<EvidenceClientView> _collectedItems = new List<EvidenceClientView>();
        private readonly HashSet<string> _collectedIds = new HashSet<string>();

        public IReadOnlyList<EvidenceClientView> CollectedItems => _collectedItems;

        public event Action<string> SubmitEvidenceRequested;

        public void TogglePanel(bool visible)
        {
            if (inventoryPanelRoot != null)
            {
                inventoryPanelRoot.SetActive(visible);
            }
            if (visible)
            {
                RefreshView();
            }
        }

        public bool AddOrUpdateEvidence(EvidenceClientView view)
        {
            if (string.IsNullOrEmpty(view.UniqueId))
            {
                return false;
            }

            if (_collectedIds.Contains(view.UniqueId))
            {
                for (int i = 0; i < _collectedItems.Count; i++)
                {
                    if (_collectedItems[i].UniqueId == view.UniqueId)
                    {
                        _collectedItems[i] = view;
                        RefreshView();
                        return false;
                    }
                }
            }

            _collectedIds.Add(view.UniqueId);
            _collectedItems.Add(view);
            RefreshView();
            return true;
        }

        public void RequestSubmitAllUnsubmitted()
        {
            for (int i = 0; i < _collectedItems.Count; i++)
            {
                if (_collectedItems[i].SubmissionStatus == EvidenceSubmissionStatus.Unsubmitted)
                {
                    SubmitEvidenceRequested?.Invoke(_collectedItems[i].UniqueId);
                }
            }
        }

        public void MarkSubmitted(string evidenceId)
        {
            for (int i = 0; i < _collectedItems.Count; i++)
            {
                if (_collectedItems[i].UniqueId == evidenceId)
                {
                    EvidenceClientView updated = _collectedItems[i];
                    updated.SubmissionStatus = EvidenceSubmissionStatus.SubmittedToForensicMachine;
                    _collectedItems[i] = updated;
                    RefreshView();
                    return;
                }
            }
        }

        private void RefreshView()
        {
            if (countBadgeText != null)
            {
                countBadgeText.text = _collectedItems.Count.ToString();
            }

            if (listSummaryText == null)
            {
                return;
            }

            if (_collectedItems.Count == 0)
            {
                listSummaryText.text = "No evidence collected yet. Explore Billionaire Mansion rooms.";
                return;
            }

            var sb = new StringBuilder();
            for (int i = 0; i < _collectedItems.Count; i++)
            {
                EvidenceClientView ev = _collectedItems[i];
                sb.Append(ev.UniqueId)
                  .Append(" | ").Append(ev.Category)
                  .Append(" @ ").Append(ev.LocationZone)
                  .Append(" | Integrity: ").Append(ev.IntegrityStatus)
                  .Append(" (").Append(Mathf.RoundToInt(ev.ReliabilityValue * 100f)).Append("%)")
                  .Append(" | ").AppendLine(ev.SubmissionStatus.ToString());
            }

            listSummaryText.text = sb.ToString();
        }
    }
}
