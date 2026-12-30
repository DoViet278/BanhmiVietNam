using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    public enum MissionDifficulty { Easy = 0, Medium = 1, Hard = 2 }

    /// <summary>Used to pick different kinds of missions for one day.</summary>
    public enum MissionCategory { Service, Sales, Quality, Recipes, Customers, Business }

    [Serializable]
    public class IngredientReward
    {
        public IngredientData ingredient;
        [Min(1)] public int amount = 1;
    }

    [Serializable]
    public class MissionReward
    {
        [Min(0), Tooltip("In VND. Booked as a gift, so it is not profit of the day.")] public int money;
        [Min(0)] public int reputation;
        public List<IngredientReward> ingredients = new List<IngredientReward>();
    }

    /// <summary>One mission of the pool. Never changes while playing; see <see cref="DailyMissionRuntimeData"/>.</summary>
    [CreateAssetMenu(fileName = "Mission", menuName = "Banh Mi/Daily Mission")]
    public class DailyMissionData : ScriptableObject
    {
        [SerializeField, Tooltip("Stable unique ID. Save files refer to it, so never change it.")] private string id;
        [SerializeField, Tooltip("Shown to the player.")] private string displayName;
        [SerializeField, TextArea(1, 3)] private string description;
        [SerializeField] private Sprite icon;
        [SerializeField] private MissionCategory category;
        [SerializeField] private MissionDifficulty difficulty;

        [SerializeField, Tooltip("Usually one. With several, the mission is complete when all of them are.")]
        private List<MissionObjective> objectives = new List<MissionObjective> { new MissionObjective() };

        [SerializeField] private MissionReward reward = new MissionReward();

        [Header("When it appears")]
        [SerializeField, Tooltip("Off: never picked. Missions that are already running stay.")] private bool isActive = true;
        [SerializeField, Tooltip("Off: not picked again once it was completed.")] private bool isRepeatable = true;
        [SerializeField, Min(1), Tooltip("First business day it can be picked.")] private int minimumDay = 1;
        [SerializeField, Tooltip("Only picked on a day with this event. Empty = any day.")] private DailyEventData requiredEvent;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public MissionCategory Category => category;
        public MissionDifficulty Difficulty => difficulty;
        public IReadOnlyList<MissionObjective> Objectives => objectives;
        public MissionReward Reward => reward;
        public bool IsActive => isActive;
        public bool IsRepeatable => isRepeatable;
        public int MinimumDay => minimumDay;
        public DailyEventData RequiredEvent => requiredEvent;
    }
}
