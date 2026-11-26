using System;
using UnityEngine;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Gameplay.Player;

namespace TheLastEvidence.Gameplay.Extraction
{
    public sealed class HelicopterController : MonoBehaviour, IInteractable
    {
        [Header("3D Helicopter Rig")]
        [SerializeField] private Transform helicopterRoot;
        [SerializeField] private Transform mainRotor;
        [SerializeField] private Transform tailRotor;
        [SerializeField] private Vector3 hoverSpawnOffset = new Vector3(0f, 18f, -15f);
        [SerializeField] private Vector3 escapeTakeoffOffset = new Vector3(25f, 30f, 45f);
        [SerializeField] private float rotorRpmDegreesPerSec = 1440f;
        [SerializeField] private float flightSmoothSpeed = 1.8f;

        private Vector3 _landingWorldPosition;
        private ExtractionPhase _currentPhase = ExtractionPhase.Locked;
        private bool _isLocalPlayerThief;

        public string InteractableId => "helicopter_extraction_pad";
        public InteractableKind Kind => InteractableKind.HelicopterBoarding;
        public Transform InteractionTransform => transform;

        public event Action<GameObject> BoardingRequested;
        public event Action<GameObject> InterruptRequested;
        public event Action<string> HelicopterAudioCue;

        private void Awake()
        {
            _landingWorldPosition = transform.position;
            if (helicopterRoot != null)
            {
                helicopterRoot.position = _landingWorldPosition + hoverSpawnOffset;
                helicopterRoot.gameObject.SetActive(false);
            }
        }

        public void SetLocalPlayerRoleContext(bool isThief)
        {
            _isLocalPlayerThief = isThief;
        }

        public void ApplyExtractionState(ExtractionPublicState state)
        {
            if (state.Phase == _currentPhase)
            {
                return;
            }

            _currentPhase = state.Phase;
            if (helicopterRoot != null)
            {
                helicopterRoot.gameObject.SetActive(_currentPhase != ExtractionPhase.Locked);
            }

            if (_currentPhase == ExtractionPhase.InboundCountdown)
            {
                HelicopterAudioCue?.Invoke("sfx_helicopter_approach_alarm");
            }
            else if (_currentPhase == ExtractionPhase.EscapedThiefVictory)
            {
                HelicopterAudioCue?.Invoke("sfx_helicopter_takeoff");
            }
        }

        private void Update()
        {
            if (helicopterRoot == null || !helicopterRoot.gameObject.activeSelf)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (mainRotor != null)
            {
                mainRotor.Rotate(Vector3.up, rotorRpmDegreesPerSec * dt, Space.Self);
            }
            if (tailRotor != null)
            {
                tailRotor.Rotate(Vector3.right, rotorRpmDegreesPerSec * 1.4f * dt, Space.Self);
            }

            Vector3 targetPos = _currentPhase switch
            {
                ExtractionPhase.InboundCountdown => Vector3.Lerp(_landingWorldPosition + hoverSpawnOffset, _landingWorldPosition, 0.5f),
                ExtractionPhase.ReadyForBoarding => _landingWorldPosition,
                ExtractionPhase.BoardingInProgress => _landingWorldPosition,
                ExtractionPhase.EscapedThiefVictory => _landingWorldPosition + escapeTakeoffOffset,
                _ => _landingWorldPosition + hoverSpawnOffset
            };

            helicopterRoot.position = Vector3.Lerp(helicopterRoot.position, targetPos, 1f - Mathf.Exp(-flightSmoothSpeed * dt));
        }

        public bool CanInteract(GameObject interactor)
        {
            if (_isLocalPlayerThief)
            {
                return _currentPhase == ExtractionPhase.ReadyForBoarding;
            }
            return _currentPhase == ExtractionPhase.BoardingInProgress;
        }

        public InteractionPromptData GetPrompt(GameObject interactor)
        {
            string verb = _isLocalPlayerThief ? "Board Helicopter" : "Interrupt Extraction";
            return new InteractionPromptData
            {
                InteractableId = InteractableId,
                DisplayTitle = "Extraction Helicopter",
                ActionVerb = verb,
                Kind = Kind,
                IsAvailable = CanInteract(interactor)
            };
        }

        public void Interact(GameObject interactor)
        {
            if (_isLocalPlayerThief)
            {
                if (interactor != null)
                {
                    interactor.GetComponent<CharacterAnimatorDriver>()?.TriggerAction(CharacterActionAnimation.BoardHelicopter);
                }
                BoardingRequested?.Invoke(interactor);
            }
            else
            {
                InterruptRequested?.Invoke(interactor);
            }
        }
    }
}
