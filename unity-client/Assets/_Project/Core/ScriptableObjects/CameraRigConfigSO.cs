using UnityEngine;

namespace TheLastEvidence.Core.Config
{
    [CreateAssetMenu(
        fileName = "CameraRigConfig",
        menuName = "TheLastEvidence/Config/Camera Rig Config")]
    public sealed class CameraRigConfigSO : ScriptableObject
    {
        [Header("Orbit & Pitch Limits")]
        [Range(-60f, 0f)] public float minPitchAngle = -35f;
        [Range(10f, 85f)] public float maxPitchAngle = 65f;
        [Min(0.1f)] public float baseLookSensitivity = 0.22f;
        [Min(1f)] public float gamepadLookDegreesPerSec = 140f;

        [Header("Third-Person Shoulder Offsets")]
        public Vector3 standingPivotOffset = new Vector3(0f, 1.52f, 0f);
        public Vector3 crouchPivotOffset = new Vector3(0f, 1.02f, 0f);
        public Vector3 shoulderOffset = new Vector3(0.48f, 0.12f, 0f);
        [Min(1.2f)] public float defaultDistance = 3.6f;
        [Min(1.0f)] public float crouchDistance = 3.1f;
        [Min(0.8f)] public float inspectDistance = 2.1f;

        [Header("FOV & Smoothing")]
        [Range(40f, 90f)] public float normalFov = 60f;
        [Range(40f, 90f)] public float runFov = 66f;
        [Range(30f, 75f)] public float inspectFov = 48f;
        [Min(1f)] public float transitionSmoothSpeed = 10f;
        [Min(0.05f)] public float collisionProbeRadius = 0.2f;
    }
}
