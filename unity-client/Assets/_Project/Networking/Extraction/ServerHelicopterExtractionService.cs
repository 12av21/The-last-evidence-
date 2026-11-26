using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Networking.Roles;
using TheLastEvidence.Networking.Thief;

namespace TheLastEvidence.Networking.Extraction
{
    /// <summary>
    /// Server-authoritative helicopter extraction state machine.
    /// Validates Thief authorization, escape objective prerequisites, arrival countdown,
    /// boarding distance/channel duration, and Detective interruption.
    /// </summary>
    public sealed class ServerHelicopterExtractionService
    {
        private readonly ExtractionConfigSO _config;
        private readonly ServerRoleAssignmentService _roleService;
        private readonly ServerThiefAbilityService _thiefService;
        private readonly Vector3 _helipadWorldPos;

        private float _boardingElapsedSec;
        private float _interruptCooldownRemaining;
        private bool _matchEnded;

        public ExtractionPhase Phase { get; private set; } = ExtractionPhase.Locked;
        public float CountdownRemainingSec { get; private set; }
        public float BoardingProgressNormalized { get; private set; }

        public event Action<ExtractionPublicState> StateBroadcast;
        public event Action<string> ExtractionAlertBroadcast;
        public event Action<string> BoardingInterruptedBroadcast;
        public event Action<MatchOutcome, string> ThiefEscapedVictory;

        public ServerHelicopterExtractionService(
            ExtractionConfigSO config,
            ServerRoleAssignmentService roleService,
            ServerThiefAbilityService thiefService,
            Vector3 helipadWorldPos)
        {
            _config = config;
            _roleService = roleService;
            _thiefService = thiefService;
            _helipadWorldPos = helipadWorldPos;
        }

        public void MarkMatchEndedExternally()
        {
            _matchEnded = true;
        }

        public ExtractionActionResult TryActivateExtraction(string callerUserId, bool callerConnected = true)
        {
            if (_matchEnded) return ExtractionActionResult.MatchAlreadyEnded;
            if (!callerConnected) return ExtractionActionResult.PlayerDisconnected;
            if (_roleService == null || !_roleService.IsThief(callerUserId)) return ExtractionActionResult.Unauthorized;
            if (Phase != ExtractionPhase.Locked) return ExtractionActionResult.WrongPhase;

            int requiredActions = _config != null ? _config.requiredThiefObjectiveActions : 2;
            int completedActions = _thiefService != null ? _thiefService.AuditEvents.Count : 0;
            if (completedActions < requiredActions)
            {
                return ExtractionActionResult.ObjectivesIncomplete;
            }

            Phase = ExtractionPhase.InboundCountdown;
            CountdownRemainingSec = _config != null ? _config.helicopterArrivalCountdownSeconds : 45f;
            BoardingProgressNormalized = 0f;

            ExtractionAlertBroadcast?.Invoke("EXTRACTION ALERT: Helicopter inbound to Mansion Helipad!");
            EmitPublicState();
            return ExtractionActionResult.Success;
        }

        public ExtractionActionResult TryBeginBoarding(string callerUserId, Vector3 thiefWorldPos, bool callerConnected = true)
        {
            if (_matchEnded) return ExtractionActionResult.MatchAlreadyEnded;
            if (!callerConnected) return ExtractionActionResult.PlayerDisconnected;
            if (_roleService == null || !_roleService.IsThief(callerUserId)) return ExtractionActionResult.Unauthorized;
            if (Phase != ExtractionPhase.ReadyForBoarding) return ExtractionActionResult.WrongPhase;
            if (_interruptCooldownRemaining > 0f) return ExtractionActionResult.InterruptedByDetective;

            float maxDist = _config != null ? _config.boardingRadiusMeters : 4.0f;
            if (Vector3.Distance(thiefWorldPos, _helipadWorldPos) > maxDist)
            {
                return ExtractionActionResult.OutOfRange;
            }

            Phase = ExtractionPhase.BoardingInProgress;
            _boardingElapsedSec = 0f;
            BoardingProgressNormalized = 0f;
            EmitPublicState();
            return ExtractionActionResult.Success;
        }

        public ExtractionActionResult TryInterruptBoarding(string detectiveUserId, Vector3 detectiveWorldPos, Vector3 thiefWorldPos)
        {
            if (_matchEnded) return ExtractionActionResult.MatchAlreadyEnded;
            if (_roleService == null || !_roleService.TryGetServerRole(detectiveUserId, out PlayerRole role) || role != PlayerRole.Detective)
            {
                return ExtractionActionResult.Unauthorized;
            }

            if (Phase != ExtractionPhase.BoardingInProgress)
            {
                return ExtractionActionResult.WrongPhase;
            }

            float interruptDist = _config != null ? _config.detectiveInterruptRadiusMeters : 3.2f;
            if (Vector3.Distance(detectiveWorldPos, thiefWorldPos) > interruptDist &&
                Vector3.Distance(detectiveWorldPos, _helipadWorldPos) > interruptDist)
            {
                return ExtractionActionResult.OutOfRange;
            }

            CancelBoardingWithInterrupt(detectiveUserId);
            return ExtractionActionResult.Success;
        }

        public void Tick(float deltaTime, Vector3 currentThiefWorldPos, bool thiefConnected, string thiefUserId)
        {
            if (_matchEnded || deltaTime <= 0f)
            {
                return;
            }

            if (_interruptCooldownRemaining > 0f)
            {
                _interruptCooldownRemaining = Mathf.Max(0f, _interruptCooldownRemaining - deltaTime);
            }

            if (Phase == ExtractionPhase.InboundCountdown)
            {
                CountdownRemainingSec = Mathf.Max(0f, CountdownRemainingSec - deltaTime);
                if (CountdownRemainingSec <= 0f)
                {
                    Phase = ExtractionPhase.ReadyForBoarding;
                    ExtractionAlertBroadcast?.Invoke("Helicopter landed! Intercept the Thief at the Helipad!");
                }
                EmitPublicState();
                return;
            }

            if (Phase == ExtractionPhase.BoardingInProgress)
            {
                float maxDist = _config != null ? _config.boardingRadiusMeters : 4.0f;
                if (!thiefConnected || Vector3.Distance(currentThiefWorldPos, _helipadWorldPos) > maxDist)
                {
                    Phase = ExtractionPhase.ReadyForBoarding;
                    _boardingElapsedSec = 0f;
                    BoardingProgressNormalized = 0f;
                    EmitPublicState();
                    return;
                }

                float channelDuration = _config != null ? Mathf.Max(0.5f, _config.boardingChannelSeconds) : 4.5f;
                _boardingElapsedSec += deltaTime;
                BoardingProgressNormalized = Mathf.Clamp01(_boardingElapsedSec / channelDuration);

                if (_boardingElapsedSec >= channelDuration)
                {
                    Phase = ExtractionPhase.EscapedThiefVictory;
                    _matchEnded = true;
                    EmitPublicState();
                    ThiefEscapedVictory?.Invoke(MatchOutcome.ThiefWinEscape, thiefUserId);
                }
                else
                {
                    EmitPublicState();
                }
            }
        }

        public ExtractionPublicState GetPublicState()
        {
            return new ExtractionPublicState
            {
                Phase = Phase,
                CountdownRemainingSec = CountdownRemainingSec,
                BoardingProgressNormalized = BoardingProgressNormalized,
                AlertActive = Phase is ExtractionPhase.InboundCountdown or ExtractionPhase.ReadyForBoarding or ExtractionPhase.BoardingInProgress
            };
        }

        private void CancelBoardingWithInterrupt(string detectiveUserId)
        {
            Phase = ExtractionPhase.ReadyForBoarding;
            _boardingElapsedSec = 0f;
            BoardingProgressNormalized = 0f;
            _interruptCooldownRemaining = _config != null ? _config.interruptReattemptCooldownSeconds : 6.0f;
            BoardingInterruptedBroadcast?.Invoke($"Extraction interrupted by {detectiveUserId}!");
            EmitPublicState();
        }

        private void EmitPublicState()
        {
            StateBroadcast?.Invoke(GetPublicState());
        }
    }
}
