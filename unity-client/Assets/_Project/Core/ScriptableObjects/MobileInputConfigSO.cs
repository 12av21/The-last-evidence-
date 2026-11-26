using UnityEngine;

namespace TheLastEvidence.Core.Config
{
    [CreateAssetMenu(
        fileName = "MobileInputConfig",
        menuName = "TheLastEvidence/Config/Mobile Input Config")]
    public sealed class MobileInputConfigSO : ScriptableObject
    {
        [Header("Virtual Joystick")]
        [Range(0.02f, 0.35f)] public float joystickDeadzone = 0.12f;
        [Min(40f)] public float joystickMaxRadiusPx = 110f;
        public bool dynamicFloatingJoystick = true;
        [Range(0.4f, 1.0f)] public float runThresholdOnJoystick = 0.88f;

        [Header("Sensitivity & Touch Preferences")]
        [Range(0.2f, 3.0f)] public float defaultTouchSensitivity = 1.0f;
        [Range(0.2f, 3.0f)] public float minTouchSensitivity = 0.3f;
        [Range(0.2f, 3.0f)] public float maxTouchSensitivity = 2.5f;
        public bool defaultInvertY = false;
        public bool defaultVibrationEnabled = true;

        [Header("Persistence")]
        public string controlPreferencesKey = "TLE_MobileControlPrefs_v1";
    }
}
