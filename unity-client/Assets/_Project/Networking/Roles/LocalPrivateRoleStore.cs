using System;
using System.Collections.Generic;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Networking.Roles
{
    /// <summary>
    /// Client-side store holding ONLY the local player's private role and personal objectives.
    /// Rejects any packet whose RecipientUserId does not match the authenticated local user.
    /// </summary>
    public sealed class LocalPrivateRoleStore
    {
        private readonly string _localUserId;
        private readonly List<ObjectiveItemState> _objectives = new List<ObjectiveItemState>();

        public bool HasAssignedRole { get; private set; }
        public PlayerRole LocalRole { get; private set; }
        public IReadOnlyList<ObjectiveItemState> Objectives => _objectives;

        public event Action<PlayerRole, IReadOnlyList<ObjectiveItemState>> RoleRevealed;
        public event Action<IReadOnlyList<ObjectiveItemState>> ObjectivesUpdated;

        public LocalPrivateRoleStore(string localUserId)
        {
            _localUserId = localUserId;
        }

        public bool AcceptPrivateRolePacket(PrivateRolePacket packet)
        {
            if (packet == null || packet.RecipientUserId != _localUserId)
            {
                return false;
            }

            LocalRole = packet.AssignedRole;
            HasAssignedRole = true;
            _objectives.Clear();
            if (packet.InitialObjectives != null)
            {
                _objectives.AddRange(packet.InitialObjectives);
            }

            RoleRevealed?.Invoke(LocalRole, _objectives);
            ObjectivesUpdated?.Invoke(_objectives);
            return true;
        }

        public void UpdateObjectiveProgress(string objectiveId, int currentProgress)
        {
            for (int i = 0; i < _objectives.Count; i++)
            {
                if (_objectives[i].ObjectiveId == objectiveId)
                {
                    ObjectiveItemState item = _objectives[i];
                    item.CurrentProgress = Math.Min(currentProgress, item.TargetProgress);
                    item.IsCompleted = item.CurrentProgress >= item.TargetProgress;
                    _objectives[i] = item;
                    ObjectivesUpdated?.Invoke(_objectives);
                    return;
                }
            }
        }
    }
}
