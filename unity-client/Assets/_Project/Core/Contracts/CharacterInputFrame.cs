using UnityEngine;

namespace TheLastEvidence.Core.Contracts
{
    /// <summary>
    /// Normalized per-frame or per-tick player input snapshot shared between
    /// MobileInputManager (Phase 1) and Photon Fusion NetworkInput (Phase 3).
    /// </summary>
    public struct CharacterInputFrame
    {
        public Vector2 Move;
        public Vector2 LookDelta;
        public bool RunHeld;
        public bool CrouchPressed;
        public bool JumpPressed;
        public bool InteractPressed;
        public bool CollectEvidencePressed;
        public bool PrimaryGadgetPressed;
        public bool SecondaryGadgetPressed;

        public void ClearOneShotTriggers()
        {
            CrouchPressed = false;
            JumpPressed = false;
            InteractPressed = false;
            CollectEvidencePressed = false;
            PrimaryGadgetPressed = false;
            SecondaryGadgetPressed = false;
            LookDelta = Vector2.zero;
        }
    }

    public interface ICharacterInputSource
    {
        CharacterInputFrame SampleInput();
        void ConsumeOneShotActions();
    }

    public enum LocomotionStance
    {
        Standing = 0,
        Running = 1,
        Crouching = 2,
        Airborne = 3
    }

    public struct LocomotionStateSnapshot
    {
        public float PlanarSpeed;
        public float NormalizedSpeed;
        public float VerticalVelocity;
        public bool IsGrounded;
        public bool IsRunning;
        public bool IsCrouching;
        public LocomotionStance Stance;
    }
}
