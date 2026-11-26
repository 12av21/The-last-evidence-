using System;
using UnityEngine;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Gameplay.Player;

namespace TheLastEvidence.Gameplay.ForensicMachine
{
    public sealed class ForensicAnalysisMachine : MonoBehaviour, IInteractable
    {
        [SerializeField] private string machineId = "forensic_machine_lab";
        [SerializeField] private string displayName = "Forensic Analysis Terminal";
        [SerializeField] private Renderer statusScreenRenderer;

        public string InteractableId => machineId;
        public InteractableKind Kind => InteractableKind.ForensicMachine;
        public Transform InteractionTransform => transform;

        public event Action<GameObject> TerminalOpened;

        public bool CanInteract(GameObject interactor)
        {
            return interactor != null;
        }

        public InteractionPromptData GetPrompt(GameObject interactor)
        {
            return new InteractionPromptData
            {
                InteractableId = machineId,
                DisplayTitle = displayName,
                ActionVerb = "Use Forensic Machine",
                Kind = Kind,
                IsAvailable = true
            };
        }

        public void Interact(GameObject interactor)
        {
            if (interactor != null)
            {
                var anim = interactor.GetComponent<CharacterAnimatorDriver>();
                if (anim != null)
                {
                    anim.TriggerAction(CharacterActionAnimation.InteractMachinery);
                }
            }

            TerminalOpened?.Invoke(interactor);
        }

        public void SetProcessingIndicator(bool active)
        {
            if (statusScreenRenderer != null && statusScreenRenderer.material != null)
            {
                statusScreenRenderer.material.color = active
                    ? new Color(0.2f, 0.95f, 0.65f, 1f)
                    : new Color(0.15f, 0.45f, 0.85f, 1f);
            }
        }
    }
}
