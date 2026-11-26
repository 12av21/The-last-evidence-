using System;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Gameplay.Environment
{
    /// <summary>
    /// Scans nearby IInteractable objects and dispatches prompt updates for HUD display,
    /// executing interactions when triggered by MobileInputManager.
    /// </summary>
    public sealed class InteractionDetector : MonoBehaviour
    {
        [SerializeField] [Min(0.5f)] private float detectionRadius = 2.4f;
        [SerializeField] private LayerMask interactableMask = ~0;
        [SerializeField] private MonoBehaviour inputSourceComponent;

        private readonly Collider[] _overlapBuffer = new Collider[24];
        private ICharacterInputSource _inputSource;
        private IInteractable _currentTarget;

        public IInteractable CurrentTarget => _currentTarget;
        public InteractionPromptData CurrentPrompt { get; private set; }
        public bool HasTarget => _currentTarget != null;

        public event Action<InteractionPromptData?> TargetPromptChanged;

        private void Awake()
        {
            _inputSource = inputSourceComponent as ICharacterInputSource;
        }

        public void BindInputSource(ICharacterInputSource source)
        {
            _inputSource = source;
        }

        private void Update()
        {
            RefreshNearestInteractable();

            if (_inputSource != null && _currentTarget != null)
            {
                CharacterInputFrame frame = _inputSource.SampleInput();
                if (frame.InteractPressed && _currentTarget.CanInteract(gameObject))
                {
                    _currentTarget.Interact(gameObject);
                    RefreshNearestInteractable();
                }
            }
        }

        public void RefreshNearestInteractable()
        {
            int hitCount = Physics.OverlapSphereNonAlloc(
                transform.position + Vector3.up * 0.9f,
                detectionRadius,
                _overlapBuffer,
                interactableMask,
                QueryTriggerInteraction.Collide);

            IInteractable best = null;
            float bestDistSqr = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _overlapBuffer[i];
                if (col == null) continue;

                IInteractable candidate = col.GetComponentInParent<IInteractable>();
                if (candidate == null) continue;

                float distSqr = (candidate.InteractionTransform.position - transform.position).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    best = candidate;
                }
            }

            if (!ReferenceEquals(best, _currentTarget))
            {
                _currentTarget = best;
                if (_currentTarget != null)
                {
                    CurrentPrompt = _currentTarget.GetPrompt(gameObject);
                    TargetPromptChanged?.Invoke(CurrentPrompt);
                }
                else
                {
                    CurrentPrompt = default;
                    TargetPromptChanged?.Invoke(null);
                }
            }
            else if (_currentTarget != null)
            {
                CurrentPrompt = _currentTarget.GetPrompt(gameObject);
            }
        }
    }
}
