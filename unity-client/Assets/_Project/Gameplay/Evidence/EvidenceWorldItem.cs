using System;
using UnityEngine;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Gameplay.Player;

namespace TheLastEvidence.Gameplay.Evidence
{
    public sealed class EvidenceWorldItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private string evidenceId;
        [SerializeField] private EvidenceCategory category;
        [SerializeField] private MansionZoneId zoneId;
        [SerializeField] private Renderer highlightRenderer;
        [SerializeField] private GameObject tamperingResidualVisual;
        [SerializeField] private Color intactColor = new Color(0.25f, 0.85f, 1.0f, 1f);
        [SerializeField] private Color tamperedColor = new Color(1.0f, 0.35f, 0.15f, 1f);

        private EvidenceIntegrityStatus _integrity = EvidenceIntegrityStatus.Intact;
        private bool _collectedLocally;
        private bool _scannerHighlighted;

        public string InteractableId => evidenceId;
        public InteractableKind Kind => InteractableKind.EvidenceItem;
        public Transform InteractionTransform => transform;
        public EvidenceCategory Category => category;
        public MansionZoneId ZoneId => zoneId;
        public EvidenceIntegrityStatus Integrity => _integrity;

        public event Action<EvidenceWorldItem, GameObject> InteractionRequested;

        public void Initialize(string id, EvidenceCategory cat, MansionZoneId zone)
        {
            evidenceId = id;
            category = cat;
            zoneId = zone;
            _integrity = EvidenceIntegrityStatus.Intact;
            RefreshVisualState();
        }

        public void ApplyIntegrityState(EvidenceIntegrityStatus integrity)
        {
            _integrity = integrity;
            RefreshVisualState();
        }

        public void MarkCollectedLocally()
        {
            _collectedLocally = true;
            RefreshVisualState();
        }

        public void SetScannerHighlight(bool highlighted)
        {
            _scannerHighlighted = highlighted;
            RefreshVisualState();
        }

        public bool CanInteract(GameObject interactor)
        {
            if (_integrity == EvidenceIntegrityStatus.Destroyed)
            {
                // Detectives can still inspect destroyed residue to discover tampering
                return true;
            }
            return !_collectedLocally;
        }

        public InteractionPromptData GetPrompt(GameObject interactor)
        {
            string verb = _integrity == EvidenceIntegrityStatus.Destroyed
                ? "Inspect Tampering"
                : (_collectedLocally ? "Collected" : "Collect Clue");

            return new InteractionPromptData
            {
                InteractableId = evidenceId,
                DisplayTitle = $"{category} ({zoneId})",
                ActionVerb = verb,
                Kind = Kind,
                IsAvailable = CanInteract(interactor)
            };
        }

        public void Interact(GameObject interactor)
        {
            if (interactor != null)
            {
                var anim = interactor.GetComponent<CharacterAnimatorDriver>();
                if (anim != null)
                {
                    anim.TriggerAction(_integrity == EvidenceIntegrityStatus.Destroyed
                        ? CharacterActionAnimation.Investigate
                        : CharacterActionAnimation.PickUpEvidence);
                }
            }

            InteractionRequested?.Invoke(this, interactor);
        }

        private void RefreshVisualState()
        {
            if (tamperingResidualVisual != null)
            {
                tamperingResidualVisual.SetActive(_integrity != EvidenceIntegrityStatus.Intact);
            }

            if (highlightRenderer != null && highlightRenderer.material != null)
            {
                if (_integrity == EvidenceIntegrityStatus.Destroyed)
                {
                    highlightRenderer.material.color = tamperedColor;
                }
                else
                {
                    Color baseCol = _integrity == EvidenceIntegrityStatus.Contaminated ? tamperedColor : intactColor;
                    highlightRenderer.material.color = _scannerHighlighted ? baseCol * 1.4f : baseCol;
                }
            }
        }
    }
}
