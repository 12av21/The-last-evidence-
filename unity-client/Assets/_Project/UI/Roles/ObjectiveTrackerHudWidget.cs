using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Networking.Roles;

namespace TheLastEvidence.UI.Roles
{
    public sealed class ObjectiveTrackerHudWidget : MonoBehaviour
    {
        [SerializeField] private TMP_Text headerText;
        [SerializeField] private TMP_Text objectivesListText;

        private LocalPrivateRoleStore _roleStore;

        public void Bind(LocalPrivateRoleStore store)
        {
            if (_roleStore != null)
            {
                _roleStore.ObjectivesUpdated -= RefreshObjectives;
            }

            _roleStore = store;
            if (_roleStore != null)
            {
                _roleStore.ObjectivesUpdated += RefreshObjectives;
                if (_roleStore.HasAssignedRole)
                {
                    RefreshObjectives(_roleStore.Objectives);
                }
            }
        }

        private void OnDestroy()
        {
            if (_roleStore != null)
            {
                _roleStore.ObjectivesUpdated -= RefreshObjectives;
            }
        }

        private void RefreshObjectives(IReadOnlyList<ObjectiveItemState> items)
        {
            if (headerText != null && _roleStore != null)
            {
                headerText.text = _roleStore.LocalRole == PlayerRole.Thief
                    ? "SECRET OBJECTIVES"
                    : "INVESTIGATION OBJECTIVES";
            }

            if (objectivesListText == null)
            {
                return;
            }

            var sb = new StringBuilder();
            for (int i = 0; i < items.Count; i++)
            {
                ObjectiveItemState item = items[i];
                string statusMark = item.IsCompleted ? "[DONE]" : $"({item.CurrentProgress}/{item.TargetProgress})";
                sb.Append(statusMark).Append(' ').AppendLine(item.Title);
            }

            objectivesListText.text = sb.ToString();
        }
    }
}
