using System;
using UnityEngine;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Core.Math;

namespace TheLastEvidence.Gameplay.Environment
{
    public sealed class SecurityCameraNode : MonoBehaviour
    {
        [Header("Camera Configuration")]
        [SerializeField] private string cameraId = "cctv_01";
        [SerializeField] private MansionZoneId zoneId = MansionZoneId.SecurityRoom;
        [SerializeField] private Transform cameraHead;
        [SerializeField] [Min(2f)] private float rangeMeters = 14f;
        [SerializeField] [Range(15f, 80f)] private float halfFovDegrees = 40f;
        [SerializeField] [Range(0f, 75f)] private float sweepAngleDegrees = 35f;
        [SerializeField] [Min(0.05f)] private float sweepSpeed = 0.55f;
        [SerializeField] private LayerMask occlusionMask = ~0;

        [Header("Status")]
        [SerializeField] private Renderer statusIndicatorRenderer;

        private float _sweepPhase;
        private Quaternion _baseHeadRotation;

        public string CameraId => cameraId;
        public MansionZoneId ZoneId => zoneId;
        public bool IsSabotaged { get; private set; }
        public float SabotageRemainingSeconds { get; private set; }

        public event Action<SecurityCameraNode, bool> SabotageStateChanged;

        private void Awake()
        {
            if (cameraHead == null)
            {
                cameraHead = transform;
            }
            _baseHeadRotation = cameraHead.localRotation;
        }

        public void Configure(string id, MansionZoneId zone, float range = 14f)
        {
            cameraId = id;
            zoneId = zone;
            rangeMeters = Mathf.Max(2f, range);
        }

        private void Update()
        {
            if (IsSabotaged)
            {
                SabotageRemainingSeconds -= Time.deltaTime;
                if (SabotageRemainingSeconds <= 0f)
                {
                    RestoreCamera();
                }
                return;
            }

            if (cameraHead != null && sweepAngleDegrees > 0.1f)
            {
                _sweepPhase += Time.deltaTime * sweepSpeed;
                float yaw = Mathf.Sin(_sweepPhase) * sweepAngleDegrees;
                cameraHead.localRotation = _baseHeadRotation * Quaternion.Euler(0f, yaw, 0f);
            }
        }

        public void ApplySabotage(float durationSeconds)
        {
            IsSabotaged = true;
            SabotageRemainingSeconds = Mathf.Max(1f, durationSeconds);
            UpdateIndicatorColor(Color.red);
            SabotageStateChanged?.Invoke(this, true);
        }

        public void RestoreCamera()
        {
            IsSabotaged = false;
            SabotageRemainingSeconds = 0f;
            UpdateIndicatorColor(Color.green);
            SabotageStateChanged?.Invoke(this, false);
        }

        public bool CanObservePoint(Vector3 worldPoint)
        {
            if (IsSabotaged || cameraHead == null)
            {
                return false;
            }

            if (!EnvironmentMath.IsPointWithinViewCone(
                    cameraHead.position,
                    cameraHead.forward,
                    worldPoint,
                    rangeMeters,
                    halfFovDegrees))
            {
                return false;
            }

            Vector3 dir = worldPoint - cameraHead.position;
            float distance = dir.magnitude;
            if (Physics.Raycast(cameraHead.position, dir.normalized, out RaycastHit hit, distance, occlusionMask, QueryTriggerInteraction.Ignore))
            {
                return Vector3.Distance(hit.point, worldPoint) < 0.65f;
            }

            return true;
        }

        private void UpdateIndicatorColor(Color color)
        {
            if (statusIndicatorRenderer != null && statusIndicatorRenderer.material != null)
            {
                statusIndicatorRenderer.material.color = color;
            }
        }
    }
}
