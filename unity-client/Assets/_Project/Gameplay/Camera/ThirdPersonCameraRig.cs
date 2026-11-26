using Unity.Cinemachine;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Core.Math;
using TheLastEvidence.Gameplay.Player;

namespace TheLastEvidence.Gameplay.Camera
{
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private CameraRigConfigSO config;
        [SerializeField] private Transform followTarget;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private CinemachineCamera cinemachineCamera;
        [SerializeField] private ThirdPersonCharacterController characterController;
        [SerializeField] private MonoBehaviour inputSourceComponent;

        [Header("Runtime Controls")]
        [SerializeField] private float userSensitivityMultiplier = 1.0f;
        [SerializeField] private bool invertY;

        private CinemachineThirdPersonFollow _thirdPersonFollow;
        private ICharacterInputSource _inputSource;

        private float _yaw;
        private float _pitch = 12f;
        private bool _isInspecting;
        private Vector3 _currentPivotOffset;

        private void Awake()
        {
            _inputSource = inputSourceComponent as ICharacterInputSource;
            if (cinemachineCamera != null)
            {
                _thirdPersonFollow = cinemachineCamera.GetComponent<CinemachineThirdPersonFollow>();
            }

            if (config != null)
            {
                _currentPivotOffset = config.standingPivotOffset;
            }
        }

        public void BindDependencies(
            CameraRigConfigSO cameraConfig,
            Transform target,
            Transform pivot,
            CinemachineCamera cmCamera,
            ThirdPersonCharacterController controller,
            ICharacterInputSource inputSource)
        {
            config = cameraConfig;
            followTarget = target;
            cameraPivot = pivot;
            cinemachineCamera = cmCamera;
            characterController = controller;
            _inputSource = inputSource;

            if (cinemachineCamera != null)
            {
                _thirdPersonFollow = cinemachineCamera.GetComponent<CinemachineThirdPersonFollow>();
                cinemachineCamera.Follow = cameraPivot;
            }

            if (config != null)
            {
                _currentPivotOffset = config.standingPivotOffset;
            }
        }

        public void SetSensitivity(float multiplier)
        {
            userSensitivityMultiplier = Mathf.Clamp(multiplier, 0.2f, 3.0f);
        }

        public void SetInvertY(bool inverted)
        {
            invertY = inverted;
        }

        public void SetInspectMode(bool inspecting)
        {
            _isInspecting = inspecting;
        }

        private void LateUpdate()
        {
            if (config == null || followTarget == null || cameraPivot == null)
            {
                return;
            }

            if (_inputSource != null)
            {
                CharacterInputFrame frame = _inputSource.SampleInput();
                ApplyLookDelta(frame.LookDelta);
            }

            UpdatePivotTransform(Time.deltaTime);
            UpdateCinemachineLensAndOffset(Time.deltaTime);
        }

        public void ApplyLookDelta(Vector2 lookDelta)
        {
            if (config == null)
            {
                return;
            }

            float sensitivity = config.baseLookSensitivity * userSensitivityMultiplier;
            _yaw = LocomotionMath.WrapAngle360(_yaw + (lookDelta.x * sensitivity));

            float ySign = invertY ? 1f : -1f;
            _pitch = LocomotionMath.ClampPitch(
                _pitch + (lookDelta.y * sensitivity * ySign),
                config.minPitchAngle,
                config.maxPitchAngle);
        }

        private void UpdatePivotTransform(float deltaTime)
        {
            bool crouching = characterController != null && characterController.IsCrouching;
            Vector3 desiredOffset = crouching ? config.crouchPivotOffset : config.standingPivotOffset;

            _currentPivotOffset = Vector3.Lerp(
                _currentPivotOffset,
                desiredOffset,
                1f - Mathf.Exp(-config.transitionSmoothSpeed * deltaTime));

            cameraPivot.position = followTarget.position + _currentPivotOffset;
            cameraPivot.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void UpdateCinemachineLensAndOffset(float deltaTime)
        {
            if (cinemachineCamera == null)
            {
                return;
            }

            bool isRunning = characterController != null && characterController.CurrentState.IsRunning;
            bool isCrouching = characterController != null && characterController.IsCrouching;

            float targetFov = _isInspecting
                ? config.inspectFov
                : isRunning
                    ? config.runFov
                    : config.normalFov;

            var lens = cinemachineCamera.Lens;
            lens.FieldOfView = Mathf.Lerp(
                lens.FieldOfView,
                targetFov,
                1f - Mathf.Exp(-config.transitionSmoothSpeed * deltaTime));
            cinemachineCamera.Lens = lens;

            if (_thirdPersonFollow != null)
            {
                float targetDistance = _isInspecting
                    ? config.inspectDistance
                    : isCrouching
                        ? config.crouchDistance
                        : config.defaultDistance;

                _thirdPersonFollow.CameraDistance = Mathf.Lerp(
                    _thirdPersonFollow.CameraDistance,
                    targetDistance,
                    1f - Mathf.Exp(-config.transitionSmoothSpeed * deltaTime));

                _thirdPersonFollow.ShoulderOffset = config.shoulderOffset;
            }
        }
    }
}
