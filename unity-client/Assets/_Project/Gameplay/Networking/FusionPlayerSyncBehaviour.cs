#if PHOTON_FUSION_2
using Fusion;
using UnityEngine;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Gameplay.Player;
using TheLastEvidence.Networking.Fusion;

namespace TheLastEvidence.Gameplay.Networking
{
    /// <summary>
    /// Photon Fusion 2 NetworkBehaviour synchronizing public player transform & locomotion stance.
    /// Intentionally contains ZERO role properties so thief identity cannot leak via network buffers.
    /// </summary>
    [RequireComponent(typeof(ThirdPersonCharacterController))]
    public sealed class FusionPlayerSyncBehaviour : NetworkBehaviour
    {
        [Networked] public Vector3 NetPosition { get; set; }
        [Networked] public float NetYawDegrees { get; set; }
        [Networked] public float NetNormalizedSpeed { get; set; }
        [Networked] public NetworkBool NetIsGrounded { get; set; }
        [Networked] public NetworkBool NetIsRunning { get; set; }
        [Networked] public NetworkBool NetIsCrouching { get; set; }
        [Networked] public NetworkString<_32> CharacterId { get; set; }

        [SerializeField] private ThirdPersonCharacterController motor;
        [SerializeField] private NetworkPlayerInterpolator proxyInterpolator;

        public override void Spawned()
        {
            if (motor == null)
            {
                motor = GetComponent<ThirdPersonCharacterController>();
            }

            // Disable local Update loop when controlled via Fusion FixedUpdateNetwork
            motor.SetAutoSimulate(false);

            if (!HasStateAuthority && proxyInterpolator != null)
            {
                proxyInterpolator.enabled = true;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
            {
                return;
            }

            if (GetInput(out FusionNetworkInputData netInput))
            {
                var frame = new CharacterInputFrame
                {
                    Move = netInput.Move,
                    LookDelta = netInput.LookDelta,
                    RunHeld = netInput.RunHeld,
                    JumpPressed = netInput.Buttons.IsSet(0),
                    CrouchPressed = netInput.Buttons.IsSet(1),
                    InteractPressed = netInput.Buttons.IsSet(2)
                };

                motor.StepSimulation(frame, transform, Runner.DeltaTime);
            }

            LocomotionStateSnapshot state = motor.CurrentState;
            NetPosition = transform.position;
            NetYawDegrees = transform.eulerAngles.y;
            NetNormalizedSpeed = state.NormalizedSpeed;
            NetIsGrounded = state.IsGrounded;
            NetIsRunning = state.IsRunning;
            NetIsCrouching = state.IsCrouching;
        }

        public override void Render()
        {
            if (HasStateAuthority || proxyInterpolator == null)
            {
                return;
            }

            var snapshot = new PlayerTransformSnapshot
            {
                Position = NetPosition,
                YawDegrees = NetYawDegrees,
                NormalizedSpeed = NetNormalizedSpeed,
                IsGrounded = NetIsGrounded,
                Stance = NetIsCrouching
                    ? LocomotionStance.Crouching
                    : NetIsRunning
                        ? LocomotionStance.Running
                        : LocomotionStance.Standing
            };
            proxyInterpolator.ApplySnapshot(snapshot);
        }
    }
}
#endif
