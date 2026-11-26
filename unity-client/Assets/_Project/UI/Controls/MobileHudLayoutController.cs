using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Gameplay.Camera;
using TheLastEvidence.Gameplay.Input;

namespace TheLastEvidence.UI.Controls
{
    [Serializable]
    public sealed class HudControlPlacement
    {
        public string controlId;
        public Vector2 anchoredPosition;
        public float scale = 1f;
    }

    [Serializable]
    public sealed class HudLayoutProfile
    {
        public List<HudControlPlacement> placements = new List<HudControlPlacement>();
    }

    /// <summary>
    /// Applies Android display SafeArea insets, binds MobileInputManager preferences to CameraRig,
    /// and saves/restores customizable control positions & scales.
    /// </summary>
    public sealed class MobileHudLayoutController : MonoBehaviour
    {
        private const string LayoutPrefsKey = "TLE_HudLayout_v1";

        [SerializeField] private RectTransform safeAreaRoot;
        [SerializeField] private MobileInputManager inputManager;
        [SerializeField] private ThirdPersonCameraRig cameraRig;
        [SerializeField] private List<RectTransform> customizableControls = new List<RectTransform>();

        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;
        private readonly Dictionary<string, Vector2> _defaultPositions = new Dictionary<string, Vector2>();

        private void Awake()
        {
            CacheDefaultPositions();
            ApplySafeArea();
            LoadCustomLayout();
        }

        private void OnEnable()
        {
            if (inputManager != null)
            {
                inputManager.PreferencesChanged += ApplyControlPreferences;
                ApplyControlPreferences(inputManager.Preferences);
            }
        }

        private void OnDisable()
        {
            if (inputManager != null)
            {
                inputManager.PreferencesChanged -= ApplyControlPreferences;
            }
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea ||
                Screen.width != _lastScreenSize.x ||
                Screen.height != _lastScreenSize.y)
            {
                ApplySafeArea();
            }
        }

        public void Bind(
            RectTransform safeRoot,
            MobileInputManager manager,
            ThirdPersonCameraRig rig,
            List<RectTransform> controls)
        {
            safeAreaRoot = safeRoot;
            inputManager = manager;
            cameraRig = rig;
            customizableControls = controls ?? new List<RectTransform>();
            CacheDefaultPositions();
            ApplySafeArea();
            LoadCustomLayout();
            if (inputManager != null)
            {
                ApplyControlPreferences(inputManager.Preferences);
            }
        }

        public void ApplySafeArea()
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            Rect safeArea = Screen.safeArea;
            _lastSafeArea = safeArea;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            safeAreaRoot.anchorMin = anchorMin;
            safeAreaRoot.anchorMax = anchorMax;
            safeAreaRoot.offsetMin = Vector2.zero;
            safeAreaRoot.offsetMax = Vector2.zero;
        }

        public void SaveCustomLayout()
        {
            var profile = new HudLayoutProfile();
            foreach (RectTransform control in customizableControls)
            {
                if (control == null) continue;
                profile.placements.Add(new HudControlPlacement
                {
                    controlId = control.name,
                    anchoredPosition = control.anchoredPosition,
                    scale = control.localScale.x
                });
            }

            PlayerPrefs.SetString(LayoutPrefsKey, JsonUtility.ToJson(profile));
            PlayerPrefs.Save();
        }

        public void ResetToDefaultLayout()
        {
            PlayerPrefs.DeleteKey(LayoutPrefsKey);
            foreach (RectTransform control in customizableControls)
            {
                if (control == null) continue;
                if (_defaultPositions.TryGetValue(control.name, out Vector2 pos))
                {
                    control.anchoredPosition = pos;
                }
                control.localScale = Vector3.one;
            }
        }

        private void LoadCustomLayout()
        {
            if (!PlayerPrefs.HasKey(LayoutPrefsKey))
            {
                return;
            }

            HudLayoutProfile profile = JsonUtility.FromJson<HudLayoutProfile>(PlayerPrefs.GetString(LayoutPrefsKey));
            if (profile?.placements == null)
            {
                return;
            }

            foreach (HudControlPlacement placement in profile.placements)
            {
                RectTransform target = customizableControls.Find(c => c != null && c.name == placement.controlId);
                if (target != null)
                {
                    target.anchoredPosition = placement.anchoredPosition;
                    float clampedScale = Mathf.Clamp(placement.scale, 0.7f, 1.5f);
                    target.localScale = Vector3.one * clampedScale;
                }
            }
        }

        private void CacheDefaultPositions()
        {
            _defaultPositions.Clear();
            foreach (RectTransform control in customizableControls)
            {
                if (control != null && !_defaultPositions.ContainsKey(control.name))
                {
                    _defaultPositions[control.name] = control.anchoredPosition;
                }
            }
        }

        private void ApplyControlPreferences(MobileControlPreferences prefs)
        {
            if (cameraRig == null || prefs == null)
            {
                return;
            }

            cameraRig.SetSensitivity(prefs.lookSensitivity);
            cameraRig.SetInvertY(prefs.invertY);
        }
    }
}
