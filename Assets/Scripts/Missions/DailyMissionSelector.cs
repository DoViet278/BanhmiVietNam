using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Picks the missions of a day. Pure rules without any state, so they are easy to test.</summary>
    public static class DailyMissionSelector
    {
        /// <summary>
        /// One mission per slot, never the same one twice. Fewer when not enough missions can be done today.
        /// </summary>
        /// <param name="previousIds">Missions of the day before. Only repeated when nothing else fits.</param>
        /// <param name="finishedIds">Completed missions that must not come back.</param>
        public static List<DailyMissionData> Select(DailyMissionConfig config, MissionConditions now,
            ICollection<string> previousIds, ICollection<string> finishedIds, System.Random random)
        {
            List<DailyMissionData> pool = config.Missions.Where(item => IsPossible(item, now, finishedIds))
                .GroupBy(item => item.Id).Select(group => group.First()).ToList();
            var picked = new List<DailyMissionData>();

            bool Pick(Func<DailyMissionData, bool> fits)
            {
                List<IGrouping<int, DailyMissionData>> ranked = pool.Where(item => fits(item) && !picked.Contains(item))
                    .GroupBy(item => GetPenalty(item, picked, previousIds, config, now)).OrderBy(group => group.Key).ToList();
                if (ranked.Count == 0) return false;
                List<DailyMissionData> best = ranked[0].ToList();
                picked.Add(best[random.Next(best.Count)]);
                return true;
            }

            // Every slot gets its own difficulty first; what is left over may fill the gaps afterwards.
            int gaps = config.Slots.Count(difficulty => !Pick(item => item.Difficulty == difficulty));
            for (int i = 0; i < gaps && config.AllowOtherDifficulties; i++) Pick(_ => true);
            return picked.OrderBy(item => item.Difficulty).ToList();
        }

        /// <summary>Whether the mission can be completed today with what the player has unlocked.</summary>
        public static bool IsPossible(DailyMissionData mission, MissionConditions now, ICollection<string> finishedIds)
        {
            if (mission == null || !mission.IsActive || string.IsNullOrEmpty(mission.Id) || mission.Objectives.Count == 0) return false;
            if (now.Day < mission.MinimumDay || (!mission.IsRepeatable && finishedIds.Contains(mission.Id))) return false;
            if (mission.RequiredEvent != null && !now.IsEventActive(mission.RequiredEvent)) return false;
            foreach (IngredientReward item in mission.Reward.ingredients)
            {
                if (item.ingredient != null && !now.IsIngredientUnlocked(item.ingredient)) return false;
            }
            return mission.Objectives.All(objective => IsPossible(objective, now));
        }

        private static bool IsPossible(MissionObjective objective, MissionConditions now)
        {
            MissionObjectiveRule rule = MissionObjectiveRules.Get(objective.type);
            if (rule == null || !rule.IsValid(objective)) return false;
            int target = rule.GetTarget(objective, now);
            return target > rule.GetStart(objective, now) && target <= rule.GetReachable(objective, now);
        }

        /// <summary>Share of the day's possibilities the mission asks for, 0..1.</summary>
        private static float GetEffort(DailyMissionData mission, MissionConditions now) => mission.Objectives.Max(objective =>
        {
            MissionObjectiveRule rule = MissionObjectiveRules.Get(objective.type);
            int start = rule.GetStart(objective, now);
            return (rule.GetTarget(objective, now) - start) / (float)Mathf.Max(1, rule.GetReachable(objective, now) - start);
        });

        // A repeated mission is the worst, then two of a kind, then one that is done in no time.
        private static int GetPenalty(DailyMissionData mission, List<DailyMissionData> picked, ICollection<string> previousIds,
            DailyMissionConfig config, MissionConditions now)
        {
            int penalty = previousIds.Contains(mission.Id) ? 4 : 0;
            if (picked.Exists(item => item.Category == mission.Category)) penalty += 2;
            if (GetEffort(mission, now) < config.MinimumEffort) penalty += 1;
            return penalty;
        }
    }
}
