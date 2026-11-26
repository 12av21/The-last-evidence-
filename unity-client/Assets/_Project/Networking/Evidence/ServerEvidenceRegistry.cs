using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Networking.Evidence
{
    public struct SpawnAnchorDescriptor
    {
        public string SpawnPointId;
        public MansionZoneId ZoneId;
        public Vector3 Position;
        public bool RequiresContainerSearch;
        public IReadOnlyList<EvidenceCategory> SupportedCategories;
    }

    /// <summary>
    /// Server-authoritative evidence registry managing spawning, proximity-checked collection,
    /// duplicate prevention, tampering discovery, and forensic machine submission.
    /// </summary>
    public sealed class ServerEvidenceRegistry
    {
        private readonly EvidenceSpawnConfigSO _config;
        private readonly Dictionary<string, ServerEvidenceRecord> _recordsById = new Dictionary<string, ServerEvidenceRecord>();
        private readonly Dictionary<string, string> _recordIdBySpawnPoint = new Dictionary<string, string>();
        private int _sequenceCounter;

        public IReadOnlyDictionary<string, ServerEvidenceRecord> ServerRecords => _recordsById;

        public event Action<ServerEvidenceRecord> EvidenceSpawned;
        public event Action<ServerEvidenceRecord, string> EvidenceCollected;
        public event Action<ServerEvidenceRecord, string> EvidenceSubmitted;
        public event Action<ServerEvidenceRecord, string> TamperingDiscovered;

        public ServerEvidenceRegistry(EvidenceSpawnConfigSO config)
        {
            _config = config;
        }

        public ServerEvidenceRecord SpawnEvidence(
            SpawnAnchorDescriptor anchor,
            EvidenceCategory category,
            string linkedSuspectUserId,
            string associatedEventId = null)
        {
            _sequenceCounter++;
            EvidenceCategoryRule rule = _config != null
                ? _config.GetRule(category)
                : new EvidenceCategoryRule { category = category, baseReliability = 0.85f, defaultEventPrefix = "CLUE" };

            string uniqueId = $"EV-{rule.defaultEventPrefix}-{_sequenceCounter:000}";
            string eventId = string.IsNullOrEmpty(associatedEventId)
                ? $"{rule.defaultEventPrefix}_{anchor.ZoneId}_{_sequenceCounter:000}"
                : associatedEventId;

            var record = new ServerEvidenceRecord
            {
                UniqueId = uniqueId,
                Category = category,
                LocationZone = anchor.ZoneId,
                WorldPosition = anchor.Position,
                SpawnPointId = anchor.SpawnPointId,
                RequiresContainerSearch = anchor.RequiresContainerSearch,
                ContainerSearched = !anchor.RequiresContainerSearch,
                DiscoveryStatus = EvidenceDiscoveryStatus.Undiscovered,
                IntegrityStatus = EvidenceIntegrityStatus.Intact,
                ReliabilityValue = rule.baseReliability,
                DiscoveryTimestampSec = -1f,
                AssociatedEventId = eventId,
                SubmissionStatus = EvidenceSubmissionStatus.Unsubmitted,
                LinkedSuspectUserId = linkedSuspectUserId
            };

            _recordsById[uniqueId] = record;
            if (!string.IsNullOrEmpty(anchor.SpawnPointId))
            {
                _recordIdBySpawnPoint[anchor.SpawnPointId] = uniqueId;
            }

            EvidenceSpawned?.Invoke(record);
            return record;
        }

        public bool MarkContainerSearched(string spawnPointId)
        {
            if (string.IsNullOrEmpty(spawnPointId) || !_recordIdBySpawnPoint.TryGetValue(spawnPointId, out string evId))
            {
                return false;
            }

            if (_recordsById.TryGetValue(evId, out ServerEvidenceRecord record))
            {
                record.ContainerSearched = true;
                return true;
            }
            return false;
        }

        public EvidenceActionResult TryCollectEvidence(
            string userId,
            string evidenceId,
            Vector3 playerWorldPos,
            float matchElapsedSec,
            out EvidenceClientView clientView,
            out bool isFirstDiscovery)
        {
            clientView = default;
            isFirstDiscovery = false;

            if (string.IsNullOrEmpty(userId) || !_recordsById.TryGetValue(evidenceId, out ServerEvidenceRecord record))
            {
                return EvidenceActionResult.NotFound;
            }

            float maxDist = _config != null ? _config.maxCollectDistanceMeters : 3.0f;
            if (Vector3.Distance(playerWorldPos, record.WorldPosition) > maxDist)
            {
                return EvidenceActionResult.OutOfRange;
            }

            if (record.RequiresContainerSearch && !record.ContainerSearched)
            {
                return EvidenceActionResult.ContainerNotSearched;
            }

            if (record.IntegrityStatus == EvidenceIntegrityStatus.Destroyed)
            {
                return EvidenceActionResult.EvidenceDestroyed;
            }

            if (record.CollectedByUsers.Contains(userId))
            {
                return EvidenceActionResult.AlreadyCollectedByPlayer;
            }

            if (record.DiscoveryStatus == EvidenceDiscoveryStatus.Undiscovered)
            {
                record.DiscoveryStatus = EvidenceDiscoveryStatus.Collected;
                record.DiscoveryTimestampSec = matchElapsedSec;
                record.FirstDiscovererUserId = userId;
                isFirstDiscovery = true;
            }
            else
            {
                record.DiscoveryStatus = EvidenceDiscoveryStatus.Collected;
            }

            record.CollectedByUsers.Add(userId);
            clientView = ToClientView(record);
            EvidenceCollected?.Invoke(record, userId);
            return EvidenceActionResult.Success;
        }

        public EvidenceActionResult TryDiscoverTampering(
            string userId,
            string evidenceId,
            Vector3 playerWorldPos,
            out EvidenceClientView clientView,
            out bool firstTamperingDiscovery)
        {
            clientView = default;
            firstTamperingDiscovery = false;

            if (string.IsNullOrEmpty(userId) || !_recordsById.TryGetValue(evidenceId, out ServerEvidenceRecord record))
            {
                return EvidenceActionResult.NotFound;
            }

            float maxDist = _config != null ? _config.maxCollectDistanceMeters : 3.0f;
            if (Vector3.Distance(playerWorldPos, record.WorldPosition) > maxDist)
            {
                return EvidenceActionResult.OutOfRange;
            }

            if (record.IntegrityStatus == EvidenceIntegrityStatus.Intact)
            {
                return EvidenceActionResult.NotFound;
            }

            if (!record.TamperingDetectedByDetectives)
            {
                record.TamperingDetectedByDetectives = true;
                firstTamperingDiscovery = true;
                TamperingDiscovered?.Invoke(record, userId);
            }

            clientView = ToClientView(record);
            return EvidenceActionResult.Success;
        }

        public EvidenceActionResult TrySubmitToForensicMachine(
            string userId,
            string evidenceId,
            Vector3 playerWorldPos,
            Vector3 forensicMachineWorldPos,
            out bool isFirstSubmission)
        {
            isFirstSubmission = false;

            if (string.IsNullOrEmpty(userId) || !_recordsById.TryGetValue(evidenceId, out ServerEvidenceRecord record))
            {
                return EvidenceActionResult.NotFound;
            }

            float machineRange = _config != null ? _config.forensicMachineInteractRangeMeters : 3.5f;
            if (Vector3.Distance(playerWorldPos, forensicMachineWorldPos) > machineRange)
            {
                return EvidenceActionResult.OutOfRange;
            }

            if (!record.CollectedByUsers.Contains(userId))
            {
                return EvidenceActionResult.NotCollected;
            }

            if (record.SubmissionStatus == EvidenceSubmissionStatus.SubmittedToForensicMachine)
            {
                return EvidenceActionResult.AlreadySubmitted;
            }

            record.SubmissionStatus = EvidenceSubmissionStatus.SubmittedToForensicMachine;
            record.SubmittedByUserId = userId;
            isFirstSubmission = true;
            EvidenceSubmitted?.Invoke(record, userId);
            return EvidenceActionResult.Success;
        }

        public bool TryGetServerRecord(string evidenceId, out ServerEvidenceRecord record)
        {
            return _recordsById.TryGetValue(evidenceId, out record);
        }

        public static EvidenceClientView ToClientView(ServerEvidenceRecord record)
        {
            return new EvidenceClientView
            {
                UniqueId = record.UniqueId,
                Category = record.Category,
                LocationZone = record.LocationZone,
                DiscoveryStatus = record.DiscoveryStatus,
                IntegrityStatus = record.IntegrityStatus,
                ReliabilityValue = record.ReliabilityValue,
                DiscoveryTimestampSec = record.DiscoveryTimestampSec,
                AssociatedEventSummary = $"{record.Category} trace logged in {record.LocationZone}",
                SubmissionStatus = record.SubmissionStatus,
                TamperingSignVisible = record.IntegrityStatus != EvidenceIntegrityStatus.Intact
            };
        }
    }
}
