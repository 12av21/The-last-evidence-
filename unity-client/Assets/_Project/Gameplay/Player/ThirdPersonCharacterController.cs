using System;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Core.Math;

namespace TheLastEvidence.Gameplay.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonCharacterController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private CharacterMovementConfigSO config;
        [SerializeField] private Transform cameraReference;
        [SerializeField] private MonoBehaviour inputSourceComponent;

        [Header("Runtime Tuning")]
        [SerializeField] private bool autoSimulateInUpdate = true;

        private CharacterController _controller;
        private ICharacterInputSource _inputSource;

        private Vector3 _planarVelocity;
        private float _verticalVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _jumpCooldownTimer;
        private bool _isCrouching;
        private bool _isGrounded;
        private bool _wasGrounded;
        private float _currentCapsuleHeight;

        public LocomotionStateSnapshot CurrentState { get; private set; }
        public bool IsCrouching => _isCrouching;
        public bool IsGrounded => _isGrounded;

        public event Action Jumped;
        public event Action Landed;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _inputSource = inputSourceComponent as ICharacterInputSource;

            if (config != null)
            {
                _currentCapsuleHeight = config.standingHeight;
                ApplyCapsuleDimensions(config.standingHeight);
            }
        }

        public void BindDependencies(
            CharacterMovementConfigSO movementConfig,
            Transform cameraTransform,
            ICharacterInputSource inputSource)
        {
            config = movementConfig;
            cameraReference = cameraTransform;
            _inputSource = inputSource;

            if (config != null)
            {
                _currentCapsuleHeight = config.standingHeight;
                ApplyCapsuleDimensions(config.standingHeight);
            }
        }

        public void SetAutoSimulate(bool enabled)
        {
            autoSimulateInUpdate = enabled;
        }

        private void Update()
        {
            if (!autoSimulateInUpdate || config == null || _inputSource == null)
            {
                return;
            }

            CharacterInputFrame frame = _inputSource.SampleInput();
            StepSimulation(frame, cameraReference, Time.deltaTime);
            _inputSource.ConsumeOneShotActions();
        }

        /// <summary>
        /// Deterministic simulation step shared by local Phase 1 Update and Phase 3 networked FixedUpdateNetwork.
        /// </summary>
        public void StepSimulation(CharacterInputFrame input, Transform viewTransform, float deltaTime)
        {
            if (config == null || _controller == null || deltaTime <= 0f)
            {
                return;
            }

            UpdateGroundedState();
            UpdateTimers(input, deltaTime);
            UpdateCrouchState(input, deltaTime);
            UpdatePlanarMovement(input, viewTransform, deltaTime);
            UpdateVerticalMovement(deltaTime);

            Vector3 totalDisplacement = (_planarVelocity + Vector3.up * _verticalVelocity) * deltaTime;
            _controller.Move(totalDisplacement);

            PublishSnapshot(input);
        }

        private void UpdateGroundedState()
        {
            _wasGrounded = _isGrounded;
            Vector3 sphereOrigin = transform.position + Vector3.up * (config.groundCheckRadius - config.groundCheckOffset);
            bool sphereHit = Physics.CheckSphere(
                sphereOrigin,
                config.groundCheckRadius,
                config.groundMask,
                QueryTriggerInteraction.Ignore);

            _isGrounded = sphereHit || _controller.isGrounded;

            if (_isGrounded && !_wasGrounded && _verticalVelocity <= 0f)
            {
                Landed?.Invoke();
            }
        }

        private void UpdateTimers(CharacterInputFrame input, float deltaTime)
        {
            _coyoteTimer = _isGrounded ? config.coyoteTime : Mathf.Max(0f, _coyoteTimer - deltaTime);
            _jumpCooldownTimer = Mathf.Max(0f, _jumpCooldownTimer - deltaTime);

            if (input.JumpPressed)
            {
                _jumpBufferTimer = config.jumpBufferTime;
            }
            else
            {
                _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - deltaTime);
            }
        }

        private void UpdateCrouchState(CharacterInputFrame input, float deltaTime)
        {
            if (input.CrouchPressed)
            {
                if (_isCrouching)
                {
                    if (CanStandUp())
                    {
                        _isCrouching = false;
                    }
                }
                else
                {
                    _isCrouching = true;
                }
            }

            float targetHeight = _isCrouching ? config.crouchHeight : config.standingHeight;
            _currentCapsuleHeight = Mathf.Lerp(
                _currentCapsuleHeight,
                targetHeight,
                1f - Mathf.Exp(-config.crouchTransitionSpeed * deltaTime));

            ApplyCapsuleDimensions(_currentCapsuleHeight);
        }

        private bool CanStandUp()
        {
            float clearanceDelta = config.standingHeight - config.crouchHeight;
            if (clearanceDelta <= 0.02f)
            {
                return true;
            }

            Vector3 castStart = transform.position + Vector3.up * (config.crouchHeight - config.capsuleRadius);
            return !Physics.SphereCast(
                castStart,
                config.capsuleRadius * 0.9f,
                Vector3.up,
                out _,
                clearanceDelta,
                config.ceilingObstructionMask,
                QueryTriggerInteraction.Ignore);
        }

        private void ApplyCapsuleDimensions(float height)
        {
            _controller.height = height;
            _controller.radius = config.capsuleRadius;
            _controller.center = new Vector3(0f, height * 0.5f, 0f);
        }

        private void UpdatePlanarMovement(CharacterInputFrame input, Transform viewTransform, float deltaTime)
        {
            Vector3 camForward = viewTransform != null ? viewTransform.forward : transform.forward;
            Vector3 camRight = viewTransform != null ? viewTransform.right : transform.right;

            Vector3 desiredDirection = LocomotionMath.ComputeCameraRelativePlanarDirection(
                input.Move,
                camForward,
                camRight);

            bool canRun = input.RunHeld && !_isCrouching && input.Move.magnitude > 0.1f;
            float targetSpeed = LocomotionMath.ResolveTargetSpeed(
                input.Move.magnitude,
                canRun,
                _isCrouching,
                config.walkSpeed,
                config.runSpeed,
                config.crouchSpeed);

            targetSpeed = Mathf.Min(targetSpeed, config.maxAllowedHorizontalSpeed);
            Vector3 targetPlanarVelocity = desiredDirection * targetSpeed;

            float accelRate = targetSpeed > _planarVelocity.magnitude
                ? config.groundAcceleration
                : config.groundDeceleration;

            if (!_isGrounded)
            {
                accelRate *= config.airControlMultiplier;
            }

            _planarVelocity = Vector3.MoveTowards(_planarVelocity, targetPlanarVelocity, accelRate * deltaTime);

            if (desiredDirection.sqrMagnitude > 0.0025f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(desiredDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    1f - Mathf.Exp(-config.turnSmoothSpeed * deltaTime));
            }
        }

        private void UpdateVerticalMovement(float deltaTime)
        {
            if (_isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2.5f;
            }

            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f && _jumpCooldownTimer <= 0f)
            {
                if (_isCrouching && CanStandUp())
                {
                    _isCrouching = false;
                }

                _verticalVelocity = LocomotionMath.ComputeJumpVelocity(config.jumpHeight, config.gravity);
                _isGrounded = false;
                _coyoteTimer = 0f;
                _jumpBufferTimer = 0f;
                _jumpCooldownTimer = config.jumpCooldown;
                Jumped?.Invoke();
            }

            _verticalVelocity += config.gravity * deltaTime;
        }

        private void PublishSnapshot(CharacterInputFrame input)
        {
            float planarSpeed = _planarVelocity.magnitude;
            bool isRunning = input.RunHeld && !_isCrouching && planarSpeed > config.walkSpeed * 1.05f;

            LocomotionStance stance = !_isGrounded
                ? LocomotionStance.Airborne
                : _isCrouching
                    ? LocomotionStance.Crouching
                    : isRunning
                        ? LocomotionStance.Running
                        : LocomotionStance.Standing;

            CurrentState = new LocomotionStateSnapshot
            {
                PlanarSpeed = planarSpeed,
                NormalizedSpeed = config.runSpeed > 0.01f ? Mathf.Clamp01(planarSpeed / config.runSpeed) : 0f,
                VerticalVelocity = _verticalVelocity,
                IsGrounded = _isGrounded,
                IsRunning = isRunning,
                IsCrouching = _isCrouching,
                Stance = stance
            };
        }
    }
}
