using UnityEngine;

namespace TheLastEvidence.Core.Config
{
    [CreateAssetMenu(
        fileName = "ExtractionConfig",
        menuName = "TheLastEvidence/Config/Extraction Config")]
    public sealed class ExtractionConfigSO : ScriptableObject
    {
        [Header("Activation Prerequisites")]
        [Min(1)] public int requiredThiefObjectiveActions = 2;

        [Header("Helicopter Arrival & Boarding")]
        [Min(5f)] public float helicopterArrivalCountdownSeconds = 45f;
        [Min(1f)] public float boardingChannelSeconds = 4.5f;
        [Min(1f)] public float boardingRadiusMeters = 4.0f;

        [Header("Detective Interruption")]
        [Min(1f)] public float detectiveInterruptRadiusMeters = 3.2f;
        [Min(1f)] public float interruptReattemptCooldownSeconds = 6.0f;
    }
}
