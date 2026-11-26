using System;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Gameplay.Player
{
    public enum CharacterActionAnimation
    {
        Investigate = 0,
        PickUpEvidence = 1,
        UseGadget = 2,
        DestroyEvidence = 3,
        InteractMachinery = 4,
        OpenDoor = 5,
        BoardHelicopter = 6,
        Victory = 7,
        Defeat = 8
    }

    public sealed class CharacterAnimatorDriver : MonoBehaviour
    {
        public static class Params
        {
            public const string MoveSpeed = "MoveSpeed";
            public const string VerticalVelocity = "VerticalVelocity";
            public const string IsGrounded = "IsGrounded";
            public const string IsRunning = "IsRunning";
            public const string IsCrouching = "IsCrouching";
            public const string Jump = "Jump";
            public const string Investigate = "Investigate";
            public const string PickUpEvidence = "PickUpEvidence";
            public const string UseGadget = "UseGadget";
            public const string DestroyEvidence = "DestroyEvidence";
            public const string InteractMachinery = "InteractMachinery";
            public const string OpenDoor = "OpenDoor";
            public const string BoardHelicopter = "BoardHelicopter";
            public const string Victory = "Victory";
            public const string Defeat = "Defeat";
            public const string EmoteId = "EmoteId";
            public const string EmoteTrigger = "EmoteTrigger";
        }

        private static readonly int HashMoveSpeed = Animator.StringToHash(Params.MoveSpeed);
        private static readonly int HashVerticalVelocity = Animator.StringToHash(Params.VerticalVelocity);
        private static readonly int HashIsGrounded = Animator.StringToHash(Params.IsGrounded);
        private static readonly int HashIsRunning = Animator.StringToHash(Params.IsRunning);
        private static readonly int HashIsCrouching = Animator.StringToHash(Params.IsCrouching);
        private static readonly int HashJump = Animator.StringToHash(Params.Jump);
        private static readonly int HashEmoteId = Animator.StringToHash(Params.EmoteId);
        private static readonly int HashEmoteTrigger = Animator.StringToHash(Params.EmoteTrigger);

        [SerializeField] private Animator animator;
        [SerializeField] private ThirdPersonCharacterController characterController;
        [SerializeField] [Range(0.01f, 0.3f)] private float speedDampTime = 0.08f;

        public event Action<bool> FootstepTriggered;

        private void Awake()
        {
            if (characterController == null)
            {
                characterController = GetComponent<ThirdPersonCharacterController>();
            }
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        private void OnEnable()
        {
            if (characterController != null)
            {
                characterController.Jumped += HandleJumped;
            }
        }

        private void OnDisable()
        {
            if (characterController != null)
            {
                characterController.Jumped -= HandleJumped;
            }
        }

        private void Update()
        {
            if (animator == null || characterController == null)
            {
                return;
            }

            LocomotionStateSnapshot state = characterController.CurrentState;
            animator.SetFloat(HashMoveSpeed, state.NormalizedSpeed, speedDampTime, Time.deltaTime);
            animator.SetFloat(HashVerticalVelocity, state.VerticalVelocity);
            animator.SetBool(HashIsGrounded, state.IsGrounded);
            animator.SetBool(HashIsRunning, state.IsRunning);
            animator.SetBool(HashIsCrouching, state.IsCrouching);
        }

        public void TriggerAction(CharacterActionAnimation action)
        {
            if (animator == null)
            {
                return;
            }

            string paramName = action switch
            {
                CharacterActionAnimation.Investigate => Params.Investigate,
                CharacterActionAnimation.PickUpEvidence => Params.PickUpEvidence,
                CharacterActionAnimation.UseGadget => Params.UseGadget,
                CharacterActionAnimation.DestroyEvidence => Params.DestroyEvidence,
                CharacterActionAnimation.InteractMachinery => Params.InteractMachinery,
                CharacterActionAnimation.OpenDoor => Params.OpenDoor,
                CharacterActionAnimation.BoardHelicopter => Params.BoardHelicopter,
                CharacterActionAnimation.Victory => Params.Victory,
                CharacterActionAnimation.Defeat => Params.Defeat,
                _ => Params.Investigate
            };

            animator.SetTrigger(paramName);
        }

        public void TriggerEmote(int emoteId)
        {
            if (animator == null)
            {
                return;
            }

            animator.SetInteger(HashEmoteId, emoteId);
            animator.SetTrigger(HashEmoteTrigger);
        }

        /// <summary>
        /// Called by Unity AnimationEvents on walk/run/crouch clips to drive footsteps & silent-step suppression.
        /// </summary>
        public void OnFootstepAnimationEvent()
        {
            bool isCrouching = characterController != null && characterController.IsCrouching;
            FootstepTriggered?.Invoke(isCrouching);
        }

        private void HandleJumped()
        {
            if (animator != null)
            {
                animator.SetTrigger(HashJump);
            }
        }
    }
}
