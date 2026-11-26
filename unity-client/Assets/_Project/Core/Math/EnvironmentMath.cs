using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Math
{
    public static class EnvironmentMath
    {
        public static bool IsPointWithinViewCone(
            Vector3 observerPosition,
            Vector3 observerForward,
            Vector3 targetPosition,
            float maxRange,
            float halfFovDegrees)
        {
            Vector3 toTarget = targetPosition - observerPosition;
            float sqrDistance = toTarget.sqrMagnitude;
            if (sqrDistance > maxRange * maxRange || sqrDistance < 0.0001f)
            {
                return false;
            }

            Vector3 dirNormalized = toTarget / Mathf.Sqrt(sqrDistance);
            float dot = Vector3.Dot(observerForward.normalized, dirNormalized);
            float cosThreshold = Mathf.Cos(halfFovDegrees * Mathf.Deg2Rad);
            return dot >= cosThreshold;
        }

        public static Vector2 WorldToNormalizedMiniMap(
            Vector3 worldPos,
            Vector2 boundsMin,
            Vector2 boundsMax)
        {
            float width = Mathf.Max(0.01f, boundsMax.x - boundsMin.x);
            float depth = Mathf.Max(0.01f, boundsMax.y - boundsMin.y);

            float u = Mathf.Clamp01((worldPos.x - boundsMin.x) / width);
            float v = Mathf.Clamp01((worldPos.z - boundsMin.y) / depth);
            return new Vector2(u, v);
        }

        public static bool HasAllRequiredMansionZones(IReadOnlyCollection<MansionZoneId> presentZones)
        {
            if (presentZones == null)
            {
                return false;
            }

            var set = new HashSet<MansionZoneId>(presentZones);
            MansionZoneId[] required = (MansionZoneId[])System.Enum.GetValues(typeof(MansionZoneId));
            for (int i = 0; i < required.Length; i++)
            {
                if (!set.Contains(required[i]))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
