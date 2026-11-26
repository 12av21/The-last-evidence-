using UnityEngine;

namespace TheLastEvidence.Core.Math
{
    /// <summary>
    /// Pure, deterministic math helpers for character locomotion, camera orbit, and touch joystick normalization.
    /// Isolated in Core so EditMode tests can verify behavior without scene runtime dependencies.
    /// </summary>
    public static class LocomotionMath
    {
        public static Vector2 NormalizeJoystickVector(Vector2 rawDeltaPx, float maxRadiusPx, float deadzone)
        {
            if (maxRadiusPx <= 0.0001f)
            {
                return Vector2.zero;
            }

            Vector2 clamped = Vector2.ClampMagnitude(rawDeltaPx, maxRadiusPx) / maxRadiusPx;
            float magnitude = clamped.magnitude;

            if (magnitude <= deadzone)
            {
                return Vector2.zero;
            }

            float rescaledMagnitude = Mathf.Clamp01((magnitude - deadzone) / Mathf.Max(0.0001f, 1f - deadzone));
            return clamped.normalized * rescaledMagnitude;
        }

        public static Vector3 ComputeCameraRelativePlanarDirection(
            Vector2 moveInput,
            Vector3 cameraForward,
            Vector3 cameraRight)
        {
            Vector3 forwardFlat = new Vector3(cameraForward.x, 0f, cameraForward.z);
            Vector3 rightFlat = new Vector3(cameraRight.x, 0f, cameraRight.z);

            if (forwardFlat.sqrMagnitude < 0.0001f)
            {
                forwardFlat = Vector3.forward;
            }
            if (rightFlat.sqrMagnitude < 0.0001f)
            {
                rightFlat = Vector3.right;
            }

            forwardFlat.Normalize();
            rightFlat.Normalize();

            Vector3 desired = (forwardFlat * moveInput.y) + (rightFlat * moveInput.x);
            return desired.sqrMagnitude > 1f ? desired.normalized : desired;
        }

        public static float ClampPitch(float pitchDegrees, float minPitch, float maxPitch)
        {
            return Mathf.Clamp(pitchDegrees, minPitch, maxPitch);
        }

        public static float WrapAngle360(float angleDegrees)
        {
            float wrapped = angleDegrees % 360f;
            return wrapped < 0f ? wrapped + 360f : wrapped;
        }

        public static float ComputeJumpVelocity(float jumpHeight, float gravity)
        {
            float absGravity = Mathf.Abs(gravity);
            if (jumpHeight <= 0f || absGravity <= 0.0001f)
            {
                return 0f;
            }

            return Mathf.Sqrt(2f * jumpHeight * absGravity);
        }

        public static float ResolveTargetSpeed(
            float inputMagnitude,
            bool isRunning,
            bool isCrouching,
            float walkSpeed,
            float runSpeed,
            float crouchSpeed)
        {
            float clampedInput = Mathf.Clamp01(inputMagnitude);
            if (clampedInput <= 0.001f)
            {
                return 0f;
            }

            if (isCrouching)
            {
                return crouchSpeed * clampedInput;
            }

            float baseSpeed = isRunning ? runSpeed : walkSpeed;
            return baseSpeed * clampedInput;
        }
    }
}
