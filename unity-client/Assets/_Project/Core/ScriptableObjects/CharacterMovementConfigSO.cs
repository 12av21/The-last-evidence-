using UnityEngine;

namespace TheLastEvidence.Core.Config
{
    [CreateAssetMenu(
        fileName = "CharacterMovementConfig",
        menuName = "TheLastEvidence/Config/Character Movement Config")]
    public sealed class CharacterMovementConfigSO : ScriptableObject
    {
        [Header("Speeds (m/s)")]
        [Min(0.5f)] public float walkSpeed = 3.4f;
        [Min(1.0f)] public float runSpeed = 6.2f;
        [Min(0.5f)] public float crouchSpeed = 1.95f;
        [Range(0.1f, 1.0f)] public float airControlMultiplier = 0.45f;

        [Header("Acceleration & Turning")]
        [Min(1f)] public float groundAcceleration = 18f;
        [Min(1f)] public float groundDeceleration = 22f;
        [Min(1f)] public float turnSmoothSpeed = 14f;

        [Header("Jump & Gravity")]
        [Min(0.2f)] public float jumpHeight = 1.15f;
        [MaxValue(-1f)] public float gravity = -20f;
        [Range(0f, 0.25f)] public float coyoteTime = 0.12f;
        [Range(0f, 0.25f)] public float jumpBufferTime = 0.12f;
        [Min(0f)] public float jumpCooldown = 0.25f;

        [Header("Capsule & Crouch Dimensions")]
        [Min(1.0f)] public float standingHeight = 1.82f;
        [Min(0.6f)] public float crouchHeight = 1.15f;
        [Min(0.15f)] public float capsuleRadius = 0.34f;
        [Min(1f)] public float crouchTransitionSpeed = 12f;
        public LayerMask ceilingObstructionMask = ~0;

        [Header("Ground Check")]
        [Min(0.02f)] public float groundCheckOffset = 0.08f;
        [Min(0.05f)] public float groundCheckRadius = 0.28f;
        public LayerMask groundMask = ~0;

        [Header("Server Anti-Cheat Sanity Bounds")]
        [Min(1f)] public float maxAllowedHorizontalSpeed = 8.5f;
    }

    public sealed class MaxValueAttribute : PropertyAttribute
    {
        public readonly float Max;
        public MaxValueAttribute(float max) => Max = max;
    }
}
