using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Progress of one objective.</summary>
    [Serializable]
    public class MissionObjectiveProgress
    {
        public int current;
        /// <summary>Fixed when the mission is handed out, so later balancing does not move a running mission.</summary>
        public int target;
        /// <summary>What was counted already, where the same thing may only count once: recipes or bought levels.</summary>
        public List<string> counted = new List<string>();

        public bool IsDone => current >= target;
        public float Share => target <= 0 ? 1f : Mathf.Clamp01(current / (float)target);

        public void Add(int amount) => current = Mathf.Min(target, current + Mathf.Max(0, amount));

        /// <summary>Adds one, but only the first time for every key.</summary>
        public void AddOnce(string key)
        {
            if (counted.Contains(key)) return;
            counted.Add(key);
            Add(1);
        }
    }

    /// <summary>A mission the player has. Refers to its <see cref="DailyMissionData"/> by ID.</summary>
    [Serializable]
    public class DailyMissionRuntimeData
    {
        public string missionId;
        /// <summary>The business day it was handed out. Together with the ID it is unique.</summary>
        public int assignedDay;
        /// <summary>In the order of the objectives of the mission.</summary>
        public List<MissionObjectiveProgress> objectives = new List<MissionObjectiveProgress>();
        public bool isCompleted;
        public bool isRewardClaimed;

        public bool CanClaim => isCompleted && !isRewardClaimed;

        /// <summary>0..1, the average of all objectives.</summary>
        public float Progress
        {
            get
            {
                if (isCompleted || objectives.Count == 0) return isCompleted ? 1f : 0f;
                float sum = 0f;
                foreach (MissionObjectiveProgress item in objectives) sum += item.Share;
                return sum / objectives.Count;
            }
        }
    }

    /// <summary>Everything about the missions that is written to the save file.</summary>
    [Serializable]
    public class DailyMissionSaveData
    {
        /// <summary>The business day whose missions were handed out. 0 = none yet, also in older files.</summary>
        public int day;
        /// <summary>Order numbers only count up, so anything up to this one was already counted.</summary>
        public int lastOrderId;
        /// <summary>Missions of today, and completed ones of earlier days that still wait for their reward.</summary>
        public List<DailyMissionRuntimeData> missions = new List<DailyMissionRuntimeData>();
        /// <summary>What the player had the day before, to avoid repeating it.</summary>
        public List<string> previousIds = new List<string>();
        /// <summary>Completed missions that are not repeatable.</summary>
        public List<string> finishedIds = new List<string>();
    }
}
