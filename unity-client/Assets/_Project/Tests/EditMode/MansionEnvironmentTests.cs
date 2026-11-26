using System;
using NUnit.Framework;
using UnityEngine;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Core.Math;

namespace TheLastEvidence.Tests.EditMode
{
    [TestFixture]
    public sealed class MansionEnvironmentTests
    {
        [Test]
        public void HasAllRequiredMansionZones_All14Zones_ReturnsTrue()
        {
            MansionZoneId[] allZones = (MansionZoneId[])Enum.GetValues(typeof(MansionZoneId));
            Assert.AreEqual(14, allZones.Length);
            Assert.IsTrue(EnvironmentMath.HasAllRequiredMansionZones(allZones));
        }

        [Test]
        public void HasAllRequiredMansionZones_MissingVault_ReturnsFalse()
        {
            var subset = new[]
            {
                MansionZoneId.MainEntrance,
                MansionZoneId.LuxuryLivingRoom,
                MansionZoneId.ForensicLaboratory
            };

            Assert.IsFalse(EnvironmentMath.HasAllRequiredMansionZones(subset));
        }

        [Test]
        public void IsPointWithinViewCone_InsideRangeAndFov_ReturnsTrue()
        {
            bool visible = EnvironmentMath.IsPointWithinViewCone(
                observerPosition: Vector3.zero,
                observerForward: Vector3.forward,
                targetPosition: new Vector3(1f, 0f, 6f),
                maxRange: 12f,
                halfFovDegrees: 40f);

            Assert.IsTrue(visible);
        }

        [Test]
        public void IsPointWithinViewCone_BehindObserver_ReturnsFalse()
        {
            bool visible = EnvironmentMath.IsPointWithinViewCone(
                observerPosition: Vector3.zero,
                observerForward: Vector3.forward,
                targetPosition: new Vector3(0f, 0f, -4f),
                maxRange: 12f,
                halfFovDegrees: 40f);

            Assert.IsFalse(visible);
        }

        [Test]
        public void WorldToNormalizedMiniMap_ClampsWithinUnitSquare()
        {
            Vector2 center = EnvironmentMath.WorldToNormalizedMiniMap(
                Vector3.zero,
                new Vector2(-40f, -40f),
                new Vector2(40f, 40f));

            Assert.AreEqual(0.5f, center.x, 0.001f);
            Assert.AreEqual(0.5f, center.y, 0.001f);
        }
    }
}
