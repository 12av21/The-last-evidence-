using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Networking.Evidence;
using TheLastEvidence.Networking.Roles;

namespace TheLastEvidence.Networking.Thief
{
    /// <summary>
    /// Dedicated-server authority for all 6 Secret Thief abilities.
    /// Enforces role authorization, cooldowns, limited charges, proximity, and
    /// immutable EvidenceAuditEvent preservation when evidence is destroyed or contaminated.
    /// </summary>
    public sealed class ServerThiefAbilityService
    {
        private readonly string _matchId;
        private readonly ThiefAbilityConfigSO _abilityConfig;
        private readonly EvidenceSpawnConfigSO _evidenceConfig;
        private readonly ServerRoleAssignmentService _roleService;
        private readonly ServerEvidenceRegistry _evidenceRegistry;

        private readonly Dictionary<ThiefAbilityType, ThiefAbilityRuntimeState> _states =
            new Dictionary<ThiefAbilityType, ThiefAbilityRuntimeState>();
        private readonly List<ServerEvidenceAuditEvent> _auditEvents = new List<ServerEvidenceAuditEvent>();
        private int _auditCounter;

        public IReadOnlyList<ServerEvidenceAuditEvent> AuditEvents => _auditEvents;
        public bool IsSilentMovementActive => _states.TryGetValue(ThiefAbilityType.SilentMovement, out var s) && s.ActiveRemainingSec > 0f;
        public bool IsEscapeGadgetActive => _states.TryGetValue(ThiefAbilityType.EmergencyEscapeGadget, out var s) && s.ActiveRemainingSec > 0f;

        public event Action<ServerEvidenceAuditEvent> AuditEventRecorded;
        public event Action<string, float> CctvSabotaged;
        public event Action<Vector3, string> NoiseDistractionTriggered;

        public ServerThiefAbilityService(
            string matchId,
            ThiefAbilityConfigSO abilityConfig,
            EvidenceSpawnConfigSO evidenceConfig,
            ServerRoleAssignmentService roleService,
            ServerEvidenceRegistry evidenceRegistry)
        {
            _matchId = matchId;
            _abilityConfig = abilityConfig;
            _evidenceConfig = evidenceConfig;
            _roleService = roleService;
            _evidenceRegistry = evidenceRegistry;

            InitializeAbilityStates();
        }

        private void InitializeAbilityStates()
        {
            ThiefAbilityType[] allTypes = (ThiefAbilityType[])Enum.GetValues(typeof(ThiefAbilityType));
            for (int i = 0; i < allTypes.Length; i++)
            {
                ThiefAbilityType type = allTypes[i];
                ThiefAbilitySpec spec = _abilityConfig != null
                    ? _abilityConfig.GetSpec(type)
                    : new ThiefAbilitySpec { ability = type, cooldownSeconds = 25f, maxCharges = 3, activeDurationSeconds = 6f, actionRangeMeters = 3f };

                _states[type] = new ThiefAbilityRuntimeState
                {
                    Ability = type,
                    RemainingCharges = spec.maxCharges,
                    MaxCharges = spec.maxCharges,
                    CooldownRemainingSec = 0f,
                    ActiveRemainingSec = 0f
                };
            }
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            var keys = new List<ThiefAbilityType>(_states.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                ThiefAbilityType key = keys[i];
                ThiefAbilityRuntimeState st = _states[key];
                if (st.CooldownRemainingSec > 0f)
                {
                    st.CooldownRemainingSec = Mathf.Max(0f, st.CooldownRemainingSec - deltaTime);
                }
                if (st.ActiveRemainingSec > 0f)
                {
                    st.ActiveRemainingSec = Mathf.Max(0f, st.ActiveRemainingSec - deltaTime);
                }
                _states[key] = st;
            }
        }

        public ThiefAbilityResult TryExecuteEvidenceTamper(
            string callerUserId,
            ThiefAbilityType abilityType,
            string evidenceId,
            Vector3 playerWorldPos,
            float matchElapsedSec)
        {
            if (abilityType != ThiefAbilityType.EvidenceDestruction && abilityType != ThiefAbilityType.EvidenceContamination)
            {
                return ThiefAbilityResult.TargetNotEligible;
            }

            ThiefAbilityResult gate = ValidateAbilityGate(callerUserId, abilityType, out ThiefAbilitySpec spec);
            if (gate != ThiefAbilityResult.Success)
            {
                return gate;
            }

            if (_evidenceRegistry == null || !_evidenceRegistry.TryGetServerRecord(evidenceId, out ServerEvidenceRecord record))
            {
                return ThiefAbilityResult.TargetNotFound;
            }

            if (Vector3.Distance(playerWorldPos, record.WorldPosition) > spec.actionRangeMeters)
            {
                return ThiefAbilityResult.OutOfRange;
            }

            if (record.IntegrityStatus == EvidenceIntegrityStatus.Destroyed)
            {
                return ThiefAbilityResult.TargetNotEligible;
            }

            if (abilityType == ThiefAbilityType.EvidenceDestruction && _evidenceConfig != null)
            {
                EvidenceCategoryRule rule = _evidenceConfig.GetRule(record.Category);
                if (!rule.destroyableByThief)
                {
                    return ThiefAbilityResult.TargetNotEligible;
                }
            }

            float integrityBefore = record.ReliabilityValue;
            if (abilityType == ThiefAbilityType.EvidenceDestruction)
            {
                record.IntegrityStatus = EvidenceIntegrityStatus.Destroyed;
                record.ReliabilityValue = 0f;
            }
            else
            {
                record.IntegrityStatus = EvidenceIntegrityStatus.Contaminated;
                float penalty = _abilityConfig != null ? _abilityConfig.contaminationReliabilityPenalty : 0.45f;
                record.ReliabilityValue = Mathf.Max(0.1f, record.ReliabilityValue - penalty);
            }

            ConsumeAbilityCharge(abilityType, spec);
            RecordAuditEvent(evidenceId, callerUserId, abilityType, record.LocationZone, integrityBefore, record.ReliabilityValue, matchElapsedSec);
            return ThiefAbilityResult.Success;
        }

        public ThiefAbilityResult TryExecuteCctvSabotage(
            string callerUserId,
            string cameraId,
            MansionZoneId zoneId,
            Vector3 playerWorldPos,
            Vector3 cameraWorldPos,
            float matchElapsedSec,
            out float sabotageDuration)
        {
            sabotageDuration = 0f;
            ThiefAbilityResult gate = ValidateAbilityGate(callerUserId, ThiefAbilityType.CctvSabotage, out ThiefAbilitySpec spec);
            if (gate != ThiefAbilityResult.Success)
            {
                return gate;
            }

            if (Vector3.Distance(playerWorldPos, cameraWorldPos) > spec.actionRangeMeters)
            {
                return ThiefAbilityResult.OutOfRange;
            }

            sabotageDuration = Mathf.Max(5f, spec.activeDurationSeconds);
            ConsumeAbilityCharge(ThiefAbilityType.CctvSabotage, spec);
            RecordAuditEvent(cameraId, callerUserId, ThiefAbilityType.CctvSabotage, zoneId, 1f, 0f, matchElapsedSec);
            CctvSabotaged?.Invoke(cameraId, sabotageDuration);
            return ThiefAbilityResult.Success;
        }

        public ThiefAbilityResult TryExecuteTacticalAbility(
            string callerUserId,
            ThiefAbilityType abilityType,
            Vector3 playerWorldPos,
            Vector3 targetWorldPos,
            MansionZoneId zoneId,
            float matchElapsedSec)
        {
            if (abilityType != ThiefAbilityType.NoiseDistraction &&
                abilityType != ThiefAbilityType.SilentMovement &&
                abilityType != ThiefAbilityType.EmergencyEscapeGadget)
            {
                return ThiefAbilityResult.TargetNotEligible;
            }

            ThiefAbilityResult gate = ValidateAbilityGate(callerUserId, abilityType, out ThiefAbilitySpec spec);
            if (gate != ThiefAbilityResult.Success)
            {
                return gate;
            }

            if (abilityType == ThiefAbilityType.NoiseDistraction &&
                Vector3.Distance(playerWorldPos, targetWorldPos) > spec.actionRangeMeters)
            {
                return ThiefAbilityResult.OutOfRange;
            }

            ConsumeAbilityCharge(abilityType, spec);

            if (abilityType == ThiefAbilityType.NoiseDistraction)
            {
                RecordAuditEvent("decoy_ping", callerUserId, abilityType, zoneId, 1f, 1f, matchElapsedSec);
                NoiseDistractionTriggered?.Invoke(targetWorldPos, spec.audioCueId);
            }

            return ThiefAbilityResult.Success;
        }

        public List<ThiefAbilityRuntimeState> GetPrivateAbilityStates()
        {
            return new List<ThiefAbilityRuntimeState>(_states.Values);
        }

        private ThiefAbilityResult ValidateAbilityGate(
            string callerUserId,
            ThiefAbilityType abilityType,
            out ThiefAbilitySpec spec)
        {
            spec = _abilityConfig != null
                ? _abilityConfig.GetSpec(abilityType)
                : new ThiefAbilitySpec { ability = abilityType, cooldownSeconds = 25f, maxCharges = 3, activeDurationSeconds = 8f, actionRangeMeters = 3.2f };

            if (_roleService == null || !_roleService.IsThief(callerUserId))
            {
                return ThiefAbilityResult.Unauthorized;
            }

            ThiefAbilityRuntimeState st = _states[abilityType];
            if (st.RemainingCharges <= 0)
            {
                return ThiefAbilityResult.NoChargesRemaining;
            }
            if (st.CooldownRemainingSec > 0f)
            {
                return ThiefAbilityResult.OnCooldown;
            }

            return ThiefAbilityResult.Success;
        }

        private void ConsumeAbilityCharge(ThiefAbilityType abilityType, ThiefAbilitySpec spec)
        {
            ThiefAbilityRuntimeState st = _states[abilityType];
            st.RemainingCharges = Mathf.Max(0, st.RemainingCharges - 1);
            st.CooldownRemainingSec = spec.cooldownSeconds;
            st.ActiveRemainingSec = spec.activeDurationSeconds;
            _states[abilityType] = st;
        }

        private void RecordAuditEvent(
            string evidenceId,
            string actorUserId,
            ThiefAbilityType actionType,
            MansionZoneId zoneId,
            float before,
            float after,
            float matchElapsedSec)
        {
            _auditCounter++;
            var evt = new ServerEvidenceAuditEvent
            {
                AuditId = $"AUD-{_auditCounter:0000}",
                MatchId = _matchId,
                EvidenceId = evidenceId,
                ActorUserId = actorUserId,
                ActionType = actionType,
                ZoneId = zoneId,
                IntegrityBefore = before,
                IntegrityAfter = after,
                OccurredAtMatchSec = matchElapsedSec
            };

            _auditEvents.Add(evt);
            AuditEventRecorded?.Invoke(evt);
        }
    }
}
