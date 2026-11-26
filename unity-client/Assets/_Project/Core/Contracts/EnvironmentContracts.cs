using System;
using UnityEngine;

namespace TheLastEvidence.Core.Contracts
{
    public enum MapId
    {
        BillionaireMansion = 0,
        LuxuryHotel = 1,
        PrivateIsland = 2,
        ArtMuseum = 3,
        Casino = 4
    }

    public enum MansionZoneId
    {
        MainEntrance = 0,
        LuxuryLivingRoom = 1,
        MasterBedroom = 2,
        GuestBedrooms = 3,
        Kitchen = 4,
        DiningRoom = 5,
        Office = 6,
        SecurityRoom = 7,
        ForensicLaboratory = 8,
        Garage = 9,
        Garden = 10,
        SwimmingPool = 11,
        UndergroundVault = 12,
        HelicopterLandingZone = 13
    }

    public enum EvidenceCategory
    {
        Fingerprints = 0,
        Footprints = 1,
        CctvRecordings = 2,
        BrokenObjects = 3,
        BloodTraces = 4,
        MissingValuables = 5,
        AccessLogs = 6,
        ToolMarks = 7,
        SuspiciousRoomActivity = 8,
        TamperingIndicators = 9
    }

    public enum InteractableKind
    {
        Door = 0,
        SearchableObject = 1,
        EvidenceItem = 2,
        CctvTerminal = 3,
        ForensicMachine = 4,
        HidingSpot = 5,
        HelicopterBoarding = 6,
        HiddenPassage = 7
    }

    public struct InteractionPromptData
    {
        public string InteractableId;
        public string DisplayTitle;
        public string ActionVerb;
        public InteractableKind Kind;
        public bool IsAvailable;
    }

    public interface IInteractable
    {
        string InteractableId { get; }
        InteractableKind Kind { get; }
        Transform InteractionTransform { get; }
        bool CanInteract(GameObject interactor);
        InteractionPromptData GetPrompt(GameObject interactor);
        void Interact(GameObject interactor);
    }
}
