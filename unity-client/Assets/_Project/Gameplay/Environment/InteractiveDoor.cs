using System;
using UnityEngine;
using UnityEngine.AI;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Gameplay.Environment
{
    public sealed class InteractiveDoor : MonoBehaviour, IInteractable
    {
        [Header("Identity & Access")]
        [SerializeField] private string doorId = "door_default";
        [SerializeField] private string displayName = "Door";
        [SerializeField] private MansionZoneId zoneId = MansionZoneId.MainEntrance;
        [SerializeField] private bool isHiddenPassage;
        [SerializeField] private bool startsLocked;
        [SerializeField] private bool startsOpen;

        [Header("Motion")]
        [SerializeField] private Transform doorLeaf;
        [SerializeField] private float openAngleY = 92f;
        [SerializeField] private float openSlideOffsetX = 0f;
        [SerializeField] private bool useSlideMotion;
        [SerializeField] private float motionSpeed = 7f;
        [SerializeField] private NavMeshObstacle navMeshObstacle;

        private Quaternion _closedRotation;
        private Quaternion _openRotation;
        private Vector3 _closedLocalPos;
        private Vector3 _openLocalPos;

        public string InteractableId => doorId;
        public InteractableKind Kind => isHiddenPassage ? InteractableKind.HiddenPassage : InteractableKind.Door;
        public Transform InteractionTransform => transform;
        public MansionZoneId ZoneId => zoneId;
        public bool IsOpen { get; private set; }
        public bool IsLocked { get; private set; }

        public event Action<InteractiveDoor, bool> DoorStateChanged;

        private void Awake()
        {
            if (doorLeaf == null)
            {
                doorLeaf = transform;
            }

            _closedRotation = doorLeaf.localRotation;
            _openRotation = _closedRotation * Quaternion.Euler(0f, openAngleY, 0f);
            _closedLocalPos = doorLeaf.localPosition;
            _openLocalPos = _closedLocalPos + new Vector3(openSlideOffsetX, 0f, 0f);

            IsLocked = startsLocked;
            IsOpen = !startsLocked && startsOpen;
            UpdateObstacleCarving();
        }

        public void Configure(string id, string label, MansionZoneId zone, bool locked, bool hiddenPassage = false)
        {
            doorId = id;
            displayName = label;
            zoneId = zone;
            startsLocked = locked;
            isHiddenPassage = hiddenPassage;
            IsLocked = locked;
        }

        private void Update()
        {
            if (doorLeaf == null)
            {
                return;
            }

            float t = 1f - Mathf.Exp(-motionSpeed * Time.deltaTime);
            if (useSlideMotion)
            {
                Vector3 targetPos = IsOpen ? _openLocalPos : _closedLocalPos;
                doorLeaf.localPosition = Vector3.Lerp(doorLeaf.localPosition, targetPos, t);
            }
            else
            {
                Quaternion targetRot = IsOpen ? _openRotation : _closedRotation;
                doorLeaf.localRotation = Quaternion.Slerp(doorLeaf.localRotation, targetRot, t);
            }
        }

        public bool CanInteract(GameObject interactor)
        {
            return !IsLocked;
        }

        public InteractionPromptData GetPrompt(GameObject interactor)
        {
            return new InteractionPromptData
            {
                InteractableId = doorId,
                DisplayTitle = displayName,
                ActionVerb = IsLocked ? "Locked" : (IsOpen ? "Close" : "Open"),
                Kind = Kind,
                IsAvailable = !IsLocked
            };
        }

        public void Interact(GameObject interactor)
        {
            if (IsLocked)
            {
                return;
            }

            SetOpen(!IsOpen);
        }

        public void SetOpen(bool open)
        {
            if (IsLocked && open)
            {
                return;
            }

            IsOpen = open;
            UpdateObstacleCarving();
            DoorStateChanged?.Invoke(this, IsOpen);
        }

        public void SetLocked(bool locked)
        {
            IsLocked = locked;
            if (locked && IsOpen)
            {
                IsOpen = false;
            }
            UpdateObstacleCarving();
        }

        private void UpdateObstacleCarving()
        {
            if (navMeshObstacle != null)
            {
                navMeshObstacle.carving = !IsOpen;
                navMeshObstacle.enabled = !IsOpen;
            }
        }
    }
}
