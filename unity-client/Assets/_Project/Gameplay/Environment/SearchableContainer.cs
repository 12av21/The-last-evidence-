using System;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Gameplay.Environment
{
    public sealed class SearchableContainer : MonoBehaviour, IInteractable
    {
        [SerializeField] private string containerId = "container_01";
        [SerializeField] private string displayName = "Cabinet";
        [SerializeField] private MansionZoneId zoneId = MansionZoneId.LuxuryLivingRoom;
        [SerializeField] private EvidenceSpawnPoint linkedSpawnPoint;

        public string InteractableId => containerId;
        public InteractableKind Kind => InteractableKind.SearchableObject;
        public Transform InteractionTransform => transform;
        public MansionZoneId ZoneId => zoneId;
        public bool HasBeenSearched { get; private set; }

        public event Action<SearchableContainer, GameObject> Searched;

        public void Configure(string id, string title, MansionZoneId zone, EvidenceSpawnPoint spawnPoint = null)
        {
            containerId = id;
            displayName = title;
            zoneId = zone;
            linkedSpawnPoint = spawnPoint;
        }

        public bool CanInteract(GameObject interactor)
        {
            return !HasBeenSearched;
        }

        public InteractionPromptData GetPrompt(GameObject interactor)
        {
            return new InteractionPromptData
            {
                InteractableId = containerId,
                DisplayTitle = displayName,
                ActionVerb = HasBeenSearched ? "Searched" : "Search",
                Kind = Kind,
                IsAvailable = !HasBeenSearched
            };
        }

        public void Interact(GameObject interactor)
        {
            if (HasBeenSearched)
            {
                return;
            }

            HasBeenSearched = true;
            if (linkedSpawnPoint != null)
            {
                linkedSpawnPoint.RevealContainedEvidence();
            }

            Searched?.Invoke(this, interactor);
        }

        public void ResetSearchState()
        {
            HasBeenSearched = false;
        }
    }
}
