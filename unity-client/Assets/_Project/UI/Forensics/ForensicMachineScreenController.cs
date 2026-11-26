using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.UI.Forensics
{
    public sealed class ForensicMachineScreenController : MonoBehaviour
    {
        [SerializeField] private GameObject screenRoot;
        [SerializeField] private TMP_Text statusSummaryText;
        [SerializeField] private Button analyzeButton;
        [SerializeField] private Button openRankingButton;
        [SerializeField] private Button closeButton;

        public event Action AnalyzeRequested;
        public event Action OpenSuspectRankingRequested;

        private void Awake()
        {
            if (analyzeButton != null)
            {
                analyzeButton.onClick.AddListener(() => AnalyzeRequested?.Invoke());
            }
            if (openRankingButton != null)
            {
                openRankingButton.onClick.AddListener(() => OpenSuspectRankingRequested?.Invoke());
            }
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(() => SetVisible(false));
            }
        }

        public void SetVisible(bool visible)
        {
            if (screenRoot != null)
            {
                screenRoot.SetActive(visible);
            }
        }

        public void ApplyReportSummary(ForensicAnalysisReport report)
        {
            if (statusSummaryText == null || report == null)
            {
                return;
            }

            statusSummaryText.text =
                $"Submitted Clues: {report.SubmittedClueCount}\n" +
                $"Compromised / Tampered: {report.CompromisedClueCount}\n" +
                $"Analysis Confidence: {Mathf.RoundToInt(report.OverallConfidence * 100f)}%";
        }
    }
}
