using UnityEngine;
using UnityEngine.EventSystems;
using TheLastEvidence.Core.Math;
using TheLastEvidence.Gameplay.Input;

namespace TheLastEvidence.UI.Controls
{
    public sealed class VirtualJoystickWidget : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private MobileInputManager inputManager;
        [SerializeField] private RectTransform joystickBase;
        [SerializeField] private RectTransform joystickHandle;

        private Vector2 _defaultBasePosition;
        private int _activePointerId = -1;
        private Canvas _rootCanvas;

        private void Awake()
        {
            _rootCanvas = GetComponentInParent<Canvas>();
            if (joystickBase != null)
            {
                _defaultBasePosition = joystickBase.anchoredPosition;
            }
        }

        public void Bind(MobileInputManager manager, RectTransform baseRect, RectTransform handleRect)
        {
            inputManager = manager;
            joystickBase = baseRect;
            joystickHandle = handleRect;
            if (joystickBase != null)
            {
                _defaultBasePosition = joystickBase.anchoredPosition;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1 || joystickBase == null)
            {
                return;
            }

            _activePointerId = eventData.pointerId;

            bool dynamicFloating = inputManager != null && inputManager.Config != null && inputManager.Config.dynamicFloatingJoystick;
            if (dynamicFloating && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    joystickBase.parent as RectTransform,
                    eventData.position,
                    GetEventCamera(),
                    out Vector2 localTouch))
            {
                joystickBase.anchoredPosition = localTouch;
            }

            UpdateStick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            UpdateStick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            _activePointerId = -1;
            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = Vector2.zero;
            }

            if (joystickBase != null)
            {
                joystickBase.anchoredPosition = _defaultBasePosition;
            }

            if (inputManager != null)
            {
                inputManager.SetVirtualJoystickMove(Vector2.zero);
            }
        }

        private void UpdateStick(PointerEventData eventData)
        {
            if (joystickBase == null || joystickHandle == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    joystickBase,
                    eventData.position,
                    GetEventCamera(),
                    out Vector2 localDelta))
            {
                return;
            }

            float maxRadius = inputManager != null && inputManager.Config != null
                ? inputManager.Config.joystickMaxRadiusPx
                : 110f;
            float deadzone = inputManager != null && inputManager.Config != null
                ? inputManager.Config.joystickDeadzone
                : 0.12f;

            Vector2 clampedDelta = Vector2.ClampMagnitude(localDelta, maxRadius);
            joystickHandle.anchoredPosition = clampedDelta;

            Vector2 normalized = LocomotionMath.NormalizeJoystickVector(localDelta, maxRadius, deadzone);
            if (inputManager != null)
            {
                inputManager.SetVirtualJoystickMove(normalized);
            }
        }

        private UnityEngine.Camera GetEventCamera()
        {
            return _rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _rootCanvas.worldCamera
                : null;
        }
    }
}
