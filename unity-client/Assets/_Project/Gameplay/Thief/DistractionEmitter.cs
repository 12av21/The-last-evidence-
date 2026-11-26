using System;
using UnityEngine;

namespace TheLastEvidence.Gameplay.Thief
{
    public sealed class DistractionEmitter : MonoBehaviour
    {
        [SerializeField] [Min(2f)] private float alertLifetimeSeconds = 6f;

        private float _remainingSeconds;

        public bool IsActive => _remainingSeconds > 0f;

        public event Action<Vector3> DecoyPulseStarted;
        public event Action DecoyPulseEnded;

        public void TriggerAt(Vector3 worldPos, float durationSeconds = -1f)
        {
            transform.position = worldPos;
            _remainingSeconds = durationSeconds > 0f ? durationSeconds : alertLifetimeSeconds;
            DecoyPulseStarted?.Invoke(worldPos);
        }

        private void Update()
        {
            if (_remainingSeconds > 0f)
            {
                _remainingSeconds -= Time.deltaTime;
                if (_remainingSeconds <= 0f)
                {
                    DecoyPulseEnded?.Invoke();
                }
            }
        }
    }
}
