using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Contracts
{
    public enum EvidenceDiscoveryStatus
    {
        Undiscovered = 0,
        Discovered = 1,
        Collected = 2
    }

    public enum EvidenceIntegrityStatus
    {
        Intact = 0,
        Contaminated = 1,
        Destroyed = 2
    }

    public enum EvidenceSubmissionStatus
    {
        Unsubmitted = 0,
        SubmittedToForensicMachine = 1
    }

    /// <summary>
    /// Full server-side authoritative evidence record.
    /// LinkedSuspectUserId stays strictly server-only until Forensic Analysis / Match End.
    /// </summary>
    [Serializable]
    public sealed class ServerEvidenceRecord
    {
        public string UniqueId;
        public EvidenceCategory Category;
        public MansionZoneId LocationZone;
        public Vector3 WorldPosition;
        public string SpawnPointId;
        public bool RequiresContainerSearch;
        public bool ContainerSearched;

        public EvidenceDiscoveryStatus DiscoveryStatus;
        public EvidenceIntegrityStatus IntegrityStatus;
        public float ReliabilityValue; // 0..1
        public float DiscoveryTimestampSec;
        public string AssociatedEventId;
        public EvidenceSubmissionStatus SubmissionStatus;

        // Server-only forensic linkage (never serialized in EvidenceClientView)
        public string LinkedSuspectUserId;
        public bool TamperingDetectedByDetectives;
        public HashSet<string> CollectedByUsers = new HashSet<string>();
        public string FirstDiscovererUserId;
        public string SubmittedByUserId;
    }

    /// <summary>
    /// Safe client-facing snapshot of evidence. Never contains LinkedSuspectUserId.
    /// </summary>
    [Serializable]
    public struct EvidenceClientView
    {
        public string UniqueId;
        public EvidenceCategory Category;
        public MansionZoneId LocationZone;
        public EvidenceDiscoveryStatus DiscoveryStatus;
        public EvidenceIntegrityStatus IntegrityStatus;
        public float ReliabilityValue;
        public float DiscoveryTimestampSec;
        public string AssociatedEventSummary;
        public EvidenceSubmissionStatus SubmissionStatus;
        public bool TamperingSignVisible;
    }

    public enum EvidenceActionResult
    {
        Success = 0,
        NotFound = 1,
        OutOfRange = 2,
        ContainerNotSearched = 3,
        AlreadyCollectedByPlayer = 4,
        EvidenceDestroyed = 5,
        AlreadySubmitted = 6,
        NotCollected = 7,
        Unauthorized = 8
    }
}
