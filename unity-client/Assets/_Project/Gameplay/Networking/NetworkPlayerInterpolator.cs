using UnityEngine;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Gameplay.Player;

namespace TheLastEvidence.Gameplay.Networking
{
    /// <summary>
    /// Smoothly interpolates remote player avatars from authoritative server transform snapshots
    /// and updates their public Animator locomotion state (never exposing role data).
    /// </summary>
    public sealed class NetworkPlayerInterpolator : MonoBehaviour
    {
        [SerializeField] private Animator remoteAnimator;
        [SerializeField] [Min(1f)] private float positionLerpSpeed = 14f;
        [SerializeField] [Min(1f)] private float rotationLerpSpeed = 16f;

        private Vector3 _targetPosition;
        private float _targetYaw;
        private float _targetNormalizedSpeed;
        private bool _targetGrounded = true;
        private bool _targetRunning;
        private bool _targetCrouching;
        private bool _hasSnapshot;

        public void ApplySnapshot(PlayerTransformSnapshot snapshot, bool snapImmediately = false)
        {
            _targetPosition = snapshot.Position;
            _targetYaw = snapshot.YawDegrees;
            _targetNormalizedSpeed = snapshot.NormalizedSpeed;
            _targetGrounded = snapshot.IsGrounded;
            _targetRunning = snapshot.Stance == LocomotionStance.Running;
            _targetCrouching = snapshot.Stance == LocomotionStance.Crouching;
            _hasSnapshot = true;

            if (snapImmediately)
            {
                transform.position = _targetPosition;
                transform.rotation = Quaternion.Euler(0f, _targetYaw, 0f);
            }
        }

        private void Update()
        {
            if (!_hasSnapshot)
            {
                return;
            }

            float posT = 1f - Mathf.Exp(-positionLerpSpeed * Time.deltaTime);
            float rotT = 1f - Mathf.Exp(-rotationLerpSpeed * Time.deltaTime);

            transform.position = Vector3.Lerp(transform.position, _targetPosition, posT);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _targetYaw, 0f), rotT);

            if (remoteAnimator != null)
            {
                remoteAnimator.SetFloat(CharacterAnimatorDriver.Params.MoveSpeed, _targetNormalizedSpeed, 0.08f, Time.deltaTime);
                remoteAnimator.SetBool(CharacterAnimatorDriver.Params.IsGrounded, _targetGrounded);
                remoteAnimator.SetBool(CharacterAnimatorDriver.Params.IsRunning, _targetRunning);
                remoteAnimator.SetBool(CharacterAnimatorDriver.Params.IsCrouching, _targetCrouching);
            }
        }
    }
}
