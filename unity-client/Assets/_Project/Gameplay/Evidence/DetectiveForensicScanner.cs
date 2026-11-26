using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Config;

namespace TheLastEvidence.Gameplay.Evidence
{
    /// <summary>
    /// Handheld forensic scanner gadget used by detectives to highlight nearby evidence
    /// and detect tampering traces within configurable range.
    /// </summary>
    public sealed class DetectiveForensicScanner : MonoBehaviour
    {
        [SerializeField] private EvidenceSpawnConfigSO config;
        [SerializeField] private LayerMask evidenceLayerMask = ~0;
        [SerializeField] [Min(0.5f)] private float scanPulseCooldown = 2.0f;

        private readonly Collider[] _hitBuffer = new Collider[32];
        private readonly List<EvidenceWorldItem> _highlightedItems = new List<EvidenceWorldItem>();
        private float _cooldownTimer;

        public bool IsOnCooldown => _cooldownTimer > 0f;
        public float CooldownRemaining => Mathf.Max(0f, _cooldownTimer);

        public event Action<IReadOnlyList<EvidenceWorldItem>> ScanCompleted;

        private void Update()
        {
            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= Time.deltaTime;
            }
        }

        public IReadOnlyList<EvidenceWorldItem> TriggerScanPulse()
        {
            if (_cooldownTimer > 0f)
            {
                return _highlightedItems;
            }

            ClearHighlights();
            _cooldownTimer = scanPulseCooldown;

            float radius = config != null ? config.forensicScannerRangeMeters : 8.0f;
            int hits = Physics.OverlapSphereNonAlloc(
                transform.position,
                radius,
                _hitBuffer,
                evidenceLayerMask,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < hits; i++)
            {
                if (_hitBuffer[i] == null) continue;
                var item = _hitBuffer[i].GetComponentInParent<EvidenceWorldItem>();
                if (item != null && !_highlightedItems.Contains(item))
                {
                    item.SetScannerHighlight(true);
                    _highlightedItems.Add(item);
                }
            }

            ScanCompleted?.Invoke(_highlightedItems);
            return _highlightedItems;
        }

        public void ClearHighlights()
        {
            for (int i = 0; i < _highlightedItems.Count; i++)
            {
                if (_highlightedItems[i] != null)
                {
                    _highlightedItems[i].SetScannerHighlight(false);
                }
            }
            _highlightedItems.Clear();
        }
    }
}
