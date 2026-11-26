using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Config
{
    [Serializable]
    public sealed class ObjectiveTemplate
    {
        public string objectiveId;
        public string title;
        [TextArea(1, 3)] public string description;
        [Min(1)] public int targetProgress = 1;
    }

    [CreateAssetMenu(
        fileName = "RoleObjectivesConfig",
        menuName = "TheLastEvidence/Config/Role Objectives Config")]
    public sealed class RoleObjectivesConfigSO : ScriptableObject
    {
        [Header("Detective Objectives")]
        public List<ObjectiveTemplate> detectiveObjectives = new List<ObjectiveTemplate>
        {
            new ObjectiveTemplate
            {
                objectiveId = "det_search_rooms",
                title = "Investigate Mansion Zones",
                description = "Search rooms and inspect suspicious objects for clues.",
                targetProgress = 5
            },
            new ObjectiveTemplate
            {
                objectiveId = "det_submit_forensics",
                title = "Analyze Clues in Lab",
                description = "Submit collected evidence to the Forensic Machine.",
                targetProgress = 3
            },
            new ObjectiveTemplate
            {
                objectiveId = "det_accuse_thief",
                title = "Identify the Hidden Thief",
                description = "Coordinate the team accusation before the thief escapes.",
                targetProgress = 1
            }
        };

        [Header("Secret Thief Objectives")]
        public List<ObjectiveTemplate> thiefObjectives = new List<ObjectiveTemplate>
        {
            new ObjectiveTemplate
            {
                objectiveId = "thief_destroy_evidence",
                title = "Eliminate Key Evidence",
                description = "Destroy or contaminate incriminating clues undetected.",
                targetProgress = 3
            },
            new ObjectiveTemplate
            {
                objectiveId = "thief_sabotage_cctv",
                title = "Disrupt Mansion Security",
                description = "Sabotage CCTV cameras or lure detectives with distractions.",
                targetProgress = 2
            },
            new ObjectiveTemplate
            {
                objectiveId = "thief_escape_heli",
                title = "Helicopter Extraction",
                description = "Unlock and board the extraction helicopter without being caught.",
                targetProgress = 1
            }
        };

        public List<ObjectiveItemState> BuildInitialObjectives(PlayerRole role)
        {
            List<ObjectiveTemplate> source = role == PlayerRole.Thief ? thiefObjectives : detectiveObjectives;
            var result = new List<ObjectiveItemState>(source.Count);

            for (int i = 0; i < source.Count; i++)
            {
                ObjectiveTemplate tpl = source[i];
                result.Add(new ObjectiveItemState
                {
                    ObjectiveId = tpl.objectiveId,
                    Title = tpl.title,
                    Description = tpl.description,
                    CurrentProgress = 0,
                    TargetProgress = Mathf.Max(1, tpl.targetProgress),
                    IsCompleted = false
                });
            }

            return result;
        }
    }
}
