using System;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Gameplay.Environment
{
    public sealed class HidingSpot : MonoBehaviour, IInteractable
    {
        [SerializeField] private string spotId = "hide_01";
        [SerializeField] private string displayName = "Wardrobe Alcove";
        [SerializeField] private MansionZoneId zoneId = MansionZoneId.MasterBedroom;
        [SerializeField] private Transform insideAnchor;
        [SerializeField] private Transform exitAnchor;

        private GameObject _occupant;

        public string InteractableId => spotId;
        public InteractableKind Kind => InteractableKind.HidingSpot;
        public Transform InteractionTransform => transform;
        public MansionZoneId ZoneId => zoneId;
        public bool IsOccupied => _occupant != null;

        public event Action<HidingSpot, GameObject, bool> OccupancyChanged;

        public void Configure(string id, string title, MansionZoneId zone, Transform inside, Transform exit)
        {
            spotId = id;
            displayName = title;
            zoneId = zone;
            insideAnchor = inside;
            exitAnchor = exit;
        }

        public bool CanInteract(GameObject interactor)
        {
            return _occupant == null || _occupant == interactor;
        }

        public InteractionPromptData GetPrompt(GameObject interactor)
        {
            bool occupantIsCaller = _occupant == interactor;
            return new InteractionPromptData
            {
                InteractableId = spotId,
                DisplayTitle = displayName,
                ActionVerb = occupantIsCaller ? "Exit Cover" : (_occupant == null ? "Hide" : "Occupied"),
                Kind = Kind,
                IsAvailable = CanInteract(interactor)
            };
        }

        public void Interact(GameObject interactor)
        {
            if (interactor == null)
            {
                return;
            }

            if (_occupant == null)
            {
                _occupant = interactor;
                if (insideAnchor != null)
                {
                    interactor.transform.position = insideAnchor.position;
                }
                OccupancyChanged?.Invoke(this, interactor, true);
            }
            else if (_occupant == interactor)
            {
                _occupant = null;
                if (exitAnchor != null)
                {
                    interactor.transform.position = exitAnchor.position;
                }
                OccupancyChanged?.Invoke(this, interactor, false);
            }
        }
    }
}
