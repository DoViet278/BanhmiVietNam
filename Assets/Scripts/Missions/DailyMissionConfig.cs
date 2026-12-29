using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>The pool of missions and how the missions of a day are picked from it.</summary>
    [CreateAssetMenu(fileName = "DailyMissionConfig", menuName = "Banh Mi/Daily Mission Config")]
    public class DailyMissionConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Every mission that can appear.")]
        private List<DailyMissionData> missions = new List<DailyMissionData>();

        [SerializeField, Tooltip("One mission per entry. The number of entries is the number of missions per day.")]
        private List<MissionDifficulty> slots = new List<MissionDifficulty>
        {
            MissionDifficulty.Easy, MissionDifficulty.Medium, MissionDifficulty.Hard
        };

        [SerializeField, Tooltip("When no mission of a difficulty fits today: On = take another difficulty, Off = one mission less.")]
        private bool allowOtherDifficulties = true;

        [SerializeField, Range(0f, 1f), Tooltip("Missions that need less than this share of what the day offers are too easy. " +
            "They are only picked when nothing better is left.")]
        private float minimumEffort = 0.2f;

        [SerializeField, Range(0.1f, 1f), Tooltip("Share of the menu prices that a day is expected to bring in. Money missions stay below it.")]
        private float expectedSales = 0.85f;

        public IReadOnlyList<DailyMissionData> Missions => missions;
        public IReadOnlyList<MissionDifficulty> Slots => slots;
        public bool AllowOtherDifficulties => allowOtherDifficulties;
        public float MinimumEffort => minimumEffort;
        public float ExpectedSales => expectedSales;

        /// <summary>The mission with this ID, or null when it does not exist any more.</summary>
        public DailyMissionData Find(string id) => missions.Find(item => item != null && item.Id == id);
    }
}
