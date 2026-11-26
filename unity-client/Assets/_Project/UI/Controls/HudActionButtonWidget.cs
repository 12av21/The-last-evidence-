using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheLastEvidence.Gameplay.Input;

namespace TheLastEvidence.UI.Controls
{
    public enum HudActionType
    {
        RunHold = 0,
        CrouchToggle = 1,
        Jump = 2,
        Interact = 3,
        CollectEvidence = 4,
        PrimaryGadget = 5,
        SecondaryGadget = 6
    }

    public sealed class HudActionButtonWidget : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private string controlId = "action_btn";
        [SerializeField] private HudActionType actionType;
        [SerializeField] private MobileInputManager inputManager;
        [SerializeField] private Image targetGraphic;
        [SerializeField] private Color normalColor = new Color(0.12f, 0.14f, 0.19f, 0.78f);
        [SerializeField] private Color activeColor = new Color(0.86f, 0.65f, 0.22f, 0.92f);

        private bool _isHeldOrToggled;

        public string ControlId => controlId;

        public void Bind(string id, HudActionType type, MobileInputManager manager, Image graphic)
        {
            controlId = id;
            actionType = type;
            inputManager = manager;
            targetGraphic = graphic;
            RefreshVisual();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (inputManager == null)
            {
                return;
            }

            inputManager.TriggerLightHaptic();

            switch (actionType)
            {
                case HudActionType.RunHold:
                    _isHeldOrToggled = true;
                    inputManager.SetVirtualRunHeld(true);
                    break;
                case HudActionType.CrouchToggle:
                    _isHeldOrToggled = !_isHeldOrToggled;
                    inputManager.TriggerVirtualCrouch();
                    break;
                case HudActionType.Jump:
                    _isHeldOrToggled = true;
                    inputManager.TriggerVirtualJump();
                    break;
                case HudActionType.Interact:
                    _isHeldOrToggled = true;
                    inputManager.TriggerVirtualInteract();
                    break;
                case HudActionType.CollectEvidence:
                    _isHeldOrToggled = true;
                    inputManager.TriggerVirtualCollect();
                    break;
                case HudActionType.PrimaryGadget:
                    _isHeldOrToggled = true;
                    inputManager.TriggerVirtualPrimaryGadget();
                    break;
                case HudActionType.SecondaryGadget:
                    _isHeldOrToggled = true;
                    inputManager.TriggerVirtualSecondaryGadget();
                    break;
            }

            RefreshVisual();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (actionType == HudActionType.RunHold)
            {
                _isHeldOrToggled = false;
                if (inputManager != null)
                {
                    inputManager.SetVirtualRunHeld(false);
                }
            }
            else if (actionType != HudActionType.CrouchToggle)
            {
                _isHeldOrToggled = false;
            }

            RefreshVisual();
        }

        private void RefreshVisual()
        {
            if (targetGraphic != null)
            {
                targetGraphic.color = _isHeldOrToggled ? activeColor : normalColor;
            }
        }
    }
}
