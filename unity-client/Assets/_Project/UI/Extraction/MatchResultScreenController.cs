using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.UI.Extraction
{
    public sealed class MatchResultScreenController : MonoBehaviour
    {
        [SerializeField] private GameObject screenRoot;
        [SerializeField] private TMP_Text outcomeHeadlineText;
        [SerializeField] private TMP_Text revealedThiefText;
        [SerializeField] private TMP_Text scoreboardText;
        [SerializeField] private Button returnToLobbyButton;

        public event Action ReturnToLobbyRequested;

        private void Awake()
        {
            if (returnToLobbyButton != null)
            {
                returnToLobbyButton.onClick.AddListener(() => ReturnToLobbyRequested?.Invoke());
            }
        }

        public void ShowResult(MatchResultSummary summary)
        {
            if (screenRoot != null)
            {
                screenRoot.SetActive(true);
            }

            if (summary == null)
            {
                return;
            }

            if (outcomeHeadlineText != null)
            {
                outcomeHeadlineText.text = summary.Outcome switch
                {
                    MatchOutcome.DetectivesWinAccusation => "DETECTIVES VICTORY",
                    MatchOutcome.ThiefWinEscape => "THIEF ESCAPED — THIEF VICTORY",
                    MatchOutcome.ThiefWinTimeout => "TIME EXPIRED — THIEF VICTORY",
                    _ => "MATCH ENDED"
                };
            }

            if (revealedThiefText != null)
            {
                revealedThiefText.text = $"True Thief Identity: {summary.TrueThiefUserId}";
            }

            if (scoreboardText != null)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < summary.PlayerScores.Count; i++)
                {
                    PlayerMatchScoreBreakdown row = summary.PlayerScores[i];
                    sb.Append(row.DisplayName)
                      .Append(" [").Append(row.RevealedRole).Append("]")
                      .Append(" — Total: ").Append(row.TotalScore)
                      .Append(" (Clues ").Append(row.ValidCluesPoints)
                      .Append(", Tamper ").Append(row.TamperingDiscoveryPoints)
                      .Append(", Destroy ").Append(row.EvidenceDestructionPoints)
                      .Append(", Time ").Append(row.TimePenaltyPoints)
                      .Append(", Bonus ").Append(row.OutcomeBonusPoints)
                      .AppendLine(")");
                }
                scoreboardText.text = sb.ToString();
            }
        }
    }
}
