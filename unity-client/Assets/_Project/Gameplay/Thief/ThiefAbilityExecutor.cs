using System;
using UnityEngine;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Gameplay.Player;

namespace TheLastEvidence.Gameplay.Thief
{
    public sealed class ThiefAbilityExecutor : MonoBehaviour
    {
        [SerializeField] private CharacterAnimatorDriver animatorDriver;

        public bool SuppressFootsteps { get; private set; }

        public event Action<string> PlayAbilityAudioRequested;

        private void Awake()
        {
            if (animatorDriver == null)
            {
                animatorDriver = GetComponent<CharacterAnimatorDriver>();
            }
        }

        public void SetSilentMovementState(bool active)
        {
            SuppressFootsteps = active;
        }

        public void PlayAbilityFeedback(ThiefAbilityType ability, string audioCueId)
        {
            if (animatorDriver != null)
            {
                CharacterActionAnimation anim = ability switch
                {
                    ThiefAbilityType.EvidenceDestruction => CharacterActionAnimation.DestroyEvidence,
                    ThiefAbilityType.EvidenceContamination => CharacterActionAnimation.DestroyEvidence,
                    _ => CharacterActionAnimation.UseGadget
                };
                animatorDriver.TriggerAction(anim);
            }

            if (!string.IsNullOrEmpty(audioCueId))
            {
                PlayAbilityAudioRequested?.Invoke(audioCueId);
            }
        }
    }
}
