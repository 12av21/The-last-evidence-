using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.UI.Extraction
{
    public sealed class ExtractionAlertHudController : MonoBehaviour
    {
        [SerializeField] private GameObject alertBannerRoot;
        [SerializeField] private TMP_Text alertTitleText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private Slider boardingProgressBar;

        public void ApplyExtractionState(ExtractionPublicState state)
        {
            if (alertBannerRoot != null)
            {
                alertBannerRoot.SetActive(state.AlertActive);
            }

            if (!state.AlertActive)
            {
                return;
            }

            if (alertTitleText != null)
            {
                alertTitleText.text = state.Phase switch
                {
                    ExtractionPhase.InboundCountdown => "EXTRACTION ALERT — HELICOPTER INBOUND",
                    ExtractionPhase.ReadyForBoarding => "HELICOPTER LANDED — INTERCEPT AT HELIPAD!",
                    ExtractionPhase.BoardingInProgress => "THIEF BOARDING HELICOPTER!",
                    _ => "EXTRACTION ACTIVE"
                };
            }

            if (timerText != null)
            {
                timerText.text = state.Phase == ExtractionPhase.InboundCountdown
                    ? $"ETA: {Mathf.CeilToInt(state.CountdownRemainingSec)}s"
                    : state.Phase == ExtractionPhase.BoardingInProgress
                        ? $"Boarding: {Mathf.RoundToInt(state.BoardingProgressNormalized * 100f)}%"
                        : "AT LANDING ZONE";
            }

            if (boardingProgressBar != null)
            {
                boardingProgressBar.gameObject.SetActive(state.Phase == ExtractionPhase.BoardingInProgress);
                boardingProgressBar.value = state.BoardingProgressNormalized;
            }
        }
    }
}
