using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Gameplay.Player;

namespace TheLastEvidence.Gameplay.AI
{
    public enum SoloAiBehaviorState
    {
        Patrolling = 0,
        InvestigatingEvidence = 1,
        ThiefSabotaging = 2,
        MovingToExtraction = 3
    }

    /// <summary>
    /// NavMesh-driven AI character controller for Solo Practice mode (AI Detectives & AI Thief).
    /// Drives locomotion animations and suspicion/investigation behaviors according to difficulty.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class SoloPracticeAiController : MonoBehaviour
    {
        [SerializeField] private string aiUserId = "bot_1";
        [SerializeField] private PlayerRole assignedRole = PlayerRole.Detective;
        [SerializeField] private SoloAiDifficulty difficulty = SoloAiDifficulty.Normal;
        [SerializeField] private Animator animator;
        [SerializeField] private List<Transform> patrolWaypoints = new List<Transform>();

        private NavMeshAgent _agent;
        private int _currentWaypointIndex;
        private float _actionPauseTimer;

        public string AiUserId => aiUserId;
        public PlayerRole AssignedRole => assignedRole;
        public SoloAiBehaviorState CurrentState { get; private set; } = SoloAiBehaviorState.Patrolling;

        public event Action<string, Vector3> AiActionRequestedAtPosition;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        public void Configure(string botId, PlayerRole role, SoloAiDifficulty aiDifficulty, List<Transform> waypoints)
        {
            aiUserId = botId;
            assignedRole = role;
            difficulty = aiDifficulty;
            patrolWaypoints = waypoints ?? new List<Transform>();

            if (_agent != null)
            {
                _agent.speed = difficulty switch
                {
                    SoloAiDifficulty.Easy => 2.9f,
                    SoloAiDifficulty.Hard => 4.2f,
                    _ => 3.5f
                };
            }
        }

        public void CommandMoveToObjective(Vector3 targetPosition, SoloAiBehaviorState targetState)
        {
            CurrentState = targetState;
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.SetDestination(targetPosition);
            }
        }

        private void Update()
        {
            if (_agent == null)
            {
                return;
            }

            if (animator != null)
            {
                float normSpeed = _agent.speed > 0.1f ? Mathf.Clamp01(_agent.velocity.magnitude / _agent.speed) : 0f;
                animator.SetFloat(CharacterAnimatorDriver.Params.MoveSpeed, normSpeed);
                animator.SetBool(CharacterAnimatorDriver.Params.IsGrounded, true);
            }

            if (_actionPauseTimer > 0f)
            {
                _actionPauseTimer -= Time.deltaTime;
                return;
            }

            if (!_agent.pathPending && _agent.remainingDistance <= Mathf.Max(0.8f, _agent.stoppingDistance))
            {
                if (CurrentState != SoloAiBehaviorState.Patrolling)
                {
                    AiActionRequestedAtPosition?.Invoke(aiUserId, transform.position);
                    CurrentState = SoloAiBehaviorState.Patrolling;
                }

                AdvancePatrol();
            }
        }

        private void AdvancePatrol()
        {
            if (patrolWaypoints == null || patrolWaypoints.Count == 0 || !_agent.isOnNavMesh)
            {
                return;
            }

            _actionPauseTimer = difficulty == SoloAiDifficulty.Hard ? 1.0f : 2.2f;
            _currentWaypointIndex = (_currentWaypointIndex + 1) % patrolWaypoints.Count;
            if (patrolWaypoints[_currentWaypointIndex] != null)
            {
                _agent.SetDestination(patrolWaypoints[_currentWaypointIndex].position);
            }
        }
    }
}
