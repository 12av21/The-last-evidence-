using NUnit.Framework;
using UnityEngine;
using TheLastEvidence.Core.Math;

namespace TheLastEvidence.Tests.EditMode
{
    [TestFixture]
    public sealed class CharacterLocomotionTests
    {
        [Test]
        public void NormalizeJoystickVector_InsideDeadzone_ReturnsZero()
        {
            Vector2 result = LocomotionMath.NormalizeJoystickVector(
                new Vector2(8f, 6f),
                maxRadiusPx: 100f,
                deadzone: 0.15f);

            Assert.AreEqual(Vector2.zero, result);
        }

        [Test]
        public void NormalizeJoystickVector_BeyondMaxRadius_ClampsToUnitMagnitude()
        {
            Vector2 result = LocomotionMath.NormalizeJoystickVector(
                new Vector2(300f, 0f),
                maxRadiusPx: 100f,
                deadzone: 0.1f);

            Assert.AreEqual(1f, result.magnitude, 0.0001f);
            Assert.AreEqual(1f, result.x, 0.0001f);
        }

        [Test]
        public void ComputeCameraRelativePlanarDirection_ProjectsOntoHorizontalPlane()
        {
            Vector3 camForward = new Vector3(0f, -0.6f, 0.8f).normalized;
            Vector3 camRight = new Vector3(1f, 0f, 0f);

            Vector3 moveDir = LocomotionMath.ComputeCameraRelativePlanarDirection(
                new Vector2(0f, 1f),
                camForward,
                camRight);

            Assert.AreEqual(0f, moveDir.y, 0.0001f);
            Assert.AreEqual(1f, moveDir.z, 0.0001f);
        }

        [Test]
        public void ClampPitch_EnforcesConfiguredMinMax()
        {
            Assert.AreEqual(-35f, LocomotionMath.ClampPitch(-72f, -35f, 65f), 0.001f);
            Assert.AreEqual(65f, LocomotionMath.ClampPitch(88f, -35f, 65f), 0.001f);
            Assert.AreEqual(18f, LocomotionMath.ClampPitch(18f, -35f, 65f), 0.001f);
        }

        [Test]
        public void ResolveTargetSpeed_CrouchOverridesRun()
        {
            float speed = LocomotionMath.ResolveTargetSpeed(
                inputMagnitude: 1f,
                isRunning: true,
                isCrouching: true,
                walkSpeed: 3.4f,
                runSpeed: 6.2f,
                crouchSpeed: 1.95f);

            Assert.AreEqual(1.95f, speed, 0.001f);
        }

        [Test]
        public void ComputeJumpVelocity_MatchesKinematicFormula()
        {
            float velocity = LocomotionMath.ComputeJumpVelocity(jumpHeight: 1.25f, gravity: -20f);
            Assert.AreEqual(Mathf.Sqrt(50f), velocity, 0.001f);
        }
    }
}
