using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Gameplay.Input
{
    [Serializable]
    public sealed class MobileControlPreferences
    {
        public float lookSensitivity = 1.0f;
        public bool invertY;
        public bool vibrationEnabled = true;
    }

    /// <summary>
    /// Combines Unity Input System (Keyboard/Gamepad) with mobile HUD virtual joystick,
    /// touch look zone, and touchscreen action buttons into a unified CharacterInputFrame.
    /// </summary>
    public sealed class MobileInputManager : MonoBehaviour, ICharacterInputSource
    {
        [SerializeField] private MobileInputConfigSO config;

        private InputActionMap _actionMap;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _runAction;
        private InputAction _crouchAction;
        private InputAction _jumpAction;
        private InputAction _interactAction;
        private InputAction _collectAction;
        private InputAction _primaryGadgetAction;
        private InputAction _secondaryGadgetAction;

        private Vector2 _virtualJoystickMove;
        private Vector2 _virtualLookDelta;
        private bool _virtualRunActive;
        private bool _pendingCrouch;
        private bool _pendingJump;
        private bool _pendingInteract;
        private bool _pendingCollect;
        private bool _pendingPrimaryGadget;
        private bool _pendingSecondaryGadget;

        public MobileControlPreferences Preferences { get; private set; } = new MobileControlPreferences();
        public MobileInputConfigSO Config => config;

        public event Action<MobileControlPreferences> PreferencesChanged;

        private void Awake()
        {
            InitializeInputSystemActions();
            LoadPreferences();
        }

        private void OnEnable()
        {
            _actionMap?.Enable();
        }

        private void OnDisable()
        {
            _actionMap?.Disable();
        }

        private void OnDestroy()
        {
            _actionMap?.Dispose();
        }

        public void SetConfig(MobileInputConfigSO mobileConfig)
        {
            config = mobileConfig;
            LoadPreferences();
        }

        private void InitializeInputSystemActions()
        {
            _actionMap = new InputActionMap("Player");

            _moveAction = _actionMap.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddBinding("<Gamepad>/leftStick");

            _lookAction = _actionMap.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2");
            _lookAction.AddBinding("<Gamepad>/rightStick");
            _lookAction.AddBinding("<Mouse>/delta");

            _runAction = _actionMap.AddAction("Run", InputActionType.Button, "<Keyboard>/leftShift");
            _runAction.AddBinding("<Gamepad>/leftStickPress");

            _crouchAction = _actionMap.AddAction("Crouch", InputActionType.Button, "<Keyboard>/c");
            _crouchAction.AddBinding("<Gamepad>/buttonEast");

            _jumpAction = _actionMap.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            _jumpAction.AddBinding("<Gamepad>/buttonSouth");

            _interactAction = _actionMap.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _interactAction.AddBinding("<Gamepad>/buttonWest");

            _collectAction = _actionMap.AddAction("CollectEvidence", InputActionType.Button, "<Keyboard>/f");
            _collectAction.AddBinding("<Gamepad>/buttonNorth");

            _primaryGadgetAction = _actionMap.AddAction("PrimaryGadget", InputActionType.Button, "<Keyboard>/1");
            _secondaryGadgetAction = _actionMap.AddAction("SecondaryGadget", InputActionType.Button, "<Keyboard>/2");
        }

        public void SetVirtualJoystickMove(Vector2 move)
        {
            _virtualJoystickMove = Vector2.ClampMagnitude(move, 1f);
        }

        public void AddVirtualLookDelta(Vector2 deltaPx)
        {
            _virtualLookDelta += deltaPx;
        }

        public void SetVirtualRunHeld(bool held)
        {
            _virtualRunActive = held;
        }

        public void TriggerVirtualCrouch() => _pendingCrouch = true;
        public void TriggerVirtualJump() => _pendingJump = true;
        public void TriggerVirtualInteract() => _pendingInteract = true;
        public void TriggerVirtualCollect() => _pendingCollect = true;
        public void TriggerVirtualPrimaryGadget() => _pendingPrimaryGadget = true;
        public void TriggerVirtualSecondaryGadget() => _pendingSecondaryGadget = true;

        public CharacterInputFrame SampleInput()
        {
            Vector2 hardwareMove = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            Vector2 combinedMove = _virtualJoystickMove.sqrMagnitude > hardwareMove.sqrMagnitude
                ? _virtualJoystickMove
                : hardwareMove;

            Vector2 hardwareLook = _lookAction != null ? _lookAction.ReadValue<Vector2>() : Vector2.zero;
            // Only apply mouse delta in Editor when right mouse button is held so UI clicks remain clean
            if (Mouse.current != null && !Mouse.current.rightButton.isPressed && Gamepad.current == null)
            {
                hardwareLook = Vector2.zero;
            }

            Vector2 combinedLook = _virtualLookDelta + hardwareLook;

            float runThreshold = config != null ? config.runThresholdOnJoystick : 0.88f;
            bool autoRunFromJoystick = _virtualJoystickMove.magnitude >= runThreshold;
            bool hardwareRun = _runAction != null && _runAction.IsPressed();

            return new CharacterInputFrame
            {
                Move = Vector2.ClampMagnitude(combinedMove, 1f),
                LookDelta = combinedLook,
                RunHeld = _virtualRunActive || hardwareRun || autoRunFromJoystick,
                CrouchPressed = _pendingCrouch || (_crouchAction != null && _crouchAction.WasPressedThisFrame()),
                JumpPressed = _pendingJump || (_jumpAction != null && _jumpAction.WasPressedThisFrame()),
                InteractPressed = _pendingInteract || (_interactAction != null && _interactAction.WasPressedThisFrame()),
                CollectEvidencePressed = _pendingCollect || (_collectAction != null && _collectAction.WasPressedThisFrame()),
                PrimaryGadgetPressed = _pendingPrimaryGadget || (_primaryGadgetAction != null && _primaryGadgetAction.WasPressedThisFrame()),
                SecondaryGadgetPressed = _pendingSecondaryGadget || (_secondaryGadgetAction != null && _secondaryGadgetAction.WasPressedThisFrame())
            };
        }

        public void ConsumeOneShotActions()
        {
            _virtualLookDelta = Vector2.zero;
            _pendingCrouch = false;
            _pendingJump = false;
            _pendingInteract = false;
            _pendingCollect = false;
            _pendingPrimaryGadget = false;
            _pendingSecondaryGadget = false;
        }

        public void UpdatePreferences(float sensitivity, bool invertY, bool vibrationEnabled)
        {
            float minSens = config != null ? config.minTouchSensitivity : 0.3f;
            float maxSens = config != null ? config.maxTouchSensitivity : 2.5f;

            Preferences.lookSensitivity = Mathf.Clamp(sensitivity, minSens, maxSens);
            Preferences.invertY = invertY;
            Preferences.vibrationEnabled = vibrationEnabled;

            SavePreferences();
            PreferencesChanged?.Invoke(Preferences);
        }

        public void TriggerLightHaptic()
        {
            if (!Preferences.vibrationEnabled)
            {
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        private void LoadPreferences()
        {
            string key = config != null ? config.controlPreferencesKey : "TLE_MobileControlPrefs_v1";
            if (PlayerPrefs.HasKey(key))
            {
                string json = PlayerPrefs.GetString(key);
                MobileControlPreferences loaded = JsonUtility.FromJson<MobileControlPreferences>(json);
                if (loaded != null)
                {
                    Preferences = loaded;
                    PreferencesChanged?.Invoke(Preferences);
                    return;
                }
            }

            Preferences = new MobileControlPreferences
            {
                lookSensitivity = config != null ? config.defaultTouchSensitivity : 1.0f,
                invertY = config != null && config.defaultInvertY,
                vibrationEnabled = config == null || config.defaultVibrationEnabled
            };
            PreferencesChanged?.Invoke(Preferences);
        }

        private void SavePreferences()
        {
            string key = config != null ? config.controlPreferencesKey : "TLE_MobileControlPrefs_v1";
            PlayerPrefs.SetString(key, JsonUtility.ToJson(Preferences));
            PlayerPrefs.Save();
        }
    }
}
