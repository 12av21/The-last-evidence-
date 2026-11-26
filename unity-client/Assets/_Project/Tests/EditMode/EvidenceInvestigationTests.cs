using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Networking.Evidence;

namespace TheLastEvidence.Tests.EditMode
{
    [TestFixture]
    public sealed class EvidenceInvestigationTests
    {
        [Test]
        public void SpawnEvidence_AllTenCategories_SupportedWithValidMetadata()
        {
            var config = ScriptableObject.CreateInstance<EvidenceSpawnConfigSO>();
            var registry = new ServerEvidenceRegistry(config);

            EvidenceCategory[] allCategories = (EvidenceCategory[])Enum.GetValues(typeof(EvidenceCategory));
            Assert.AreEqual(10, allCategories.Length);

            for (int i = 0; i < allCategories.Length; i++)
            {
                var anchor = new SpawnAnchorDescriptor
                {
                    SpawnPointId = $"sp_{i}",
                    ZoneId = (MansionZoneId)(i % 14),
                    Position = new Vector3(i * 2f, 0f, 0f),
                    RequiresContainerSearch = false
                };

                ServerEvidenceRecord rec = registry.SpawnEvidence(anchor, allCategories[i], "thief_u1");
                Assert.IsFalse(string.IsNullOrEmpty(rec.UniqueId));
                Assert.AreEqual(EvidenceDiscoveryStatus.Undiscovered, rec.DiscoveryStatus);
                Assert.AreEqual(EvidenceIntegrityStatus.Intact, rec.IntegrityStatus);
                Assert.Greater(rec.ReliabilityValue, 0f);
            }

            Object.DestroyImmediate(config);
        }

        [Test]
        public void TryCollectEvidence_EnforcesProximity_ContainerSearch_AndPreventsDuplicates()
        {
            var config = ScriptableObject.CreateInstance<EvidenceSpawnConfigSO>();
            config.maxCollectDistanceMeters = 3.0f;
            var registry = new ServerEvidenceRegistry(config);

            var anchor = new SpawnAnchorDescriptor
            {
                SpawnPointId = "desk_office_ev",
                ZoneId = MansionZoneId.Office,
                Position = new Vector3(10f, 0f, 10f),
                RequiresContainerSearch = true
            };
            ServerEvidenceRecord rec = registry.SpawnEvidence(anchor, EvidenceCategory.AccessLogs, "thief_u1");

            // Too far
            Assert.AreEqual(
                EvidenceActionResult.OutOfRange,
                registry.TryCollectEvidence("det_1", rec.UniqueId, Vector3.zero, 45f, out _, out _));

            // Container not searched yet
            Assert.AreEqual(
                EvidenceActionResult.ContainerNotSearched,
                registry.TryCollectEvidence("det_1", rec.UniqueId, new Vector3(10f, 0f, 11f), 46f, out _, out _));

            // Search container -> now collectible
            Assert.IsTrue(registry.MarkContainerSearched("desk_office_ev"));
            Assert.AreEqual(
                EvidenceActionResult.Success,
                registry.TryCollectEvidence("det_1", rec.UniqueId, new Vector3(10f, 0f, 11f), 47f, out EvidenceClientView view, out bool firstDiscovery));
            Assert.IsTrue(firstDiscovery);
            Assert.AreEqual(EvidenceDiscoveryStatus.Collected, view.DiscoveryStatus);

            // Duplicate collection by same player rejected
            Assert.AreEqual(
                EvidenceActionResult.AlreadyCollectedByPlayer,
                registry.TryCollectEvidence("det_1", rec.UniqueId, new Vector3(10f, 0f, 11f), 50f, out _, out _));

            // Second player collecting same clue does NOT grant another firstDiscovery bonus
            Assert.AreEqual(
                EvidenceActionResult.Success,
                registry.TryCollectEvidence("det_2", rec.UniqueId, new Vector3(10f, 0f, 11f), 55f, out _, out bool secondFirst));
            Assert.IsFalse(secondFirst);

            Object.DestroyImmediate(config);
        }

        [Test]
        public void TrySubmitToForensicMachine_RequiresCollectionProximity_AndPreventsDuplicateSubmission()
        {
            var config = ScriptableObject.CreateInstance<EvidenceSpawnConfigSO>();
            config.forensicMachineInteractRangeMeters = 3.5f;
            var registry = new ServerEvidenceRegistry(config);

            var anchor = new SpawnAnchorDescriptor
            {
                SpawnPointId = "sp_fp",
                ZoneId = MansionZoneId.UndergroundVault,
                Position = new Vector3(0f, 0f, 0f),
                RequiresContainerSearch = false
            };
            ServerEvidenceRecord rec = registry.SpawnEvidence(anchor, EvidenceCategory.Fingerprints, "thief_u1");

            Vector3 labMachinePos = new Vector3(13f, 0f, 6f);

            // Cannot submit before collecting
            Assert.AreEqual(
                EvidenceActionResult.NotCollected,
                registry.TrySubmitToForensicMachine("det_1", rec.UniqueId, labMachinePos, labMachinePos, out _));

            // Collect at spawn
            Assert.AreEqual(
                EvidenceActionResult.Success,
                registry.TryCollectEvidence("det_1", rec.UniqueId, Vector3.zero, 20f, out _, out _));

            // Cannot submit while far from Lab machine
            Assert.AreEqual(
                EvidenceActionResult.OutOfRange,
                registry.TrySubmitToForensicMachine("det_1", rec.UniqueId, Vector3.zero, labMachinePos, out _));

            // Submit in Lab -> succeeds once
            Assert.AreEqual(
                EvidenceActionResult.Success,
                registry.TrySubmitToForensicMachine("det_1", rec.UniqueId, labMachinePos, labMachinePos, out bool firstSubmit));
            Assert.IsTrue(firstSubmit);

            // Duplicate submission rejected
            Assert.AreEqual(
                EvidenceActionResult.AlreadySubmitted,
                registry.TrySubmitToForensicMachine("det_1", rec.UniqueId, labMachinePos, labMachinePos, out _));

            Object.DestroyImmediate(config);
        }

        [Test]
        public void EvidenceClientView_NeverContainsLinkedSuspectUserId()
        {
            FieldInfo[] fields = typeof(EvidenceClientView).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (FieldInfo f in fields)
            {
                Assert.IsFalse(f.Name.ToLowerInvariant().Contains("suspect"), "Client EvidenceClientView must never expose LinkedSuspectUserId.");
            }
        }
    }
}
