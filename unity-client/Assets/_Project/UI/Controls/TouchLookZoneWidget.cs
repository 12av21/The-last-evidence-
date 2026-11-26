using UnityEngine;
using UnityEngine.EventSystems;
using TheLastEvidence.Gameplay.Input;

namespace TheLastEvidence.UI.Controls
{
    public sealed class TouchLookZoneWidget : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private MobileInputManager inputManager;
        [SerializeField] private float referenceDpi = 320f;

        private int _activePointerId = -1;
        private Vector2 _lastPointerPos;

        public void Bind(MobileInputManager manager)
        {
            inputManager = manager;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1)
            {
                return;
            }

            _activePointerId = eventData.pointerId;
            _lastPointerPos = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId || inputManager == null)
            {
                return;
            }

            Vector2 rawDelta = eventData.position - _lastPointerPos;
            _lastPointerPos = eventData.position;

            float dpiScale = Screen.dpi > 10f ? referenceDpi / Screen.dpi : 1f;
            inputManager.AddVirtualLookDelta(rawDelta * dpiScale);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId)
            {
                _activePointerId = -1;
            }
        }
    }
}
