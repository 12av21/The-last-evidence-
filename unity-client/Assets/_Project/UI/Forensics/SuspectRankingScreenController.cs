using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.UI.Forensics
{
    public sealed class SuspectRankingScreenController : MonoBehaviour
    {
        [SerializeField] private GameObject screenRoot;
        [SerializeField] private TMP_Text rankingBodyText;
        [SerializeField] private Button proceedToAccusationButton;
        [SerializeField] private Button backButton;

        public event Action ProceedToAccusationRequested;

        private void Awake()
        {
            if (proceedToAccusationButton != null)
            {
                proceedToAccusationButton.onClick.AddListener(() => ProceedToAccusationRequested?.Invoke());
            }
            if (backButton != null)
            {
                backButton.onClick.AddListener(() => SetVisible(false));
            }
        }

        public void SetVisible(bool visible)
        {
            if (screenRoot != null)
            {
                screenRoot.SetActive(visible);
            }
        }

        public void DisplayReport(ForensicAnalysisReport report)
        {
            if (rankingBodyText == null || report == null)
            {
                return;
            }

            if (report.RankedSuspects.Count == 0)
            {
                rankingBodyText.text = "No suspect data available. Submit evidence at the Forensic Laboratory.";
                return;
            }

            var sb = new StringBuilder();
            for (int i = 0; i < report.RankedSuspects.Count; i++)
            {
                SuspectRankingEntry entry = report.RankedSuspects[i];
                sb.Append('#').Append(i + 1).Append(' ').Append(entry.DisplayName)
                  .Append(" — ").Append(entry.NormalizedSuspicionPercent.ToString("0.0")).Append("% Suspicion")
                  .Append(" (Conf: ").Append(Mathf.RoundToInt(entry.ConfidenceScore * 100f)).AppendLine("%)");

                for (int c = 0; c < entry.SupportingClueSummaries.Count; c++)
                {
                    sb.Append("   • ").AppendLine(entry.SupportingClueSummaries[c]);
                }
            }

            rankingBodyText.text = sb.ToString();
        }
    }
}
