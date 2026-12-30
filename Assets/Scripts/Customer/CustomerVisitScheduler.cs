using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>A customer with a profile who may come today, and what is known about them.</summary>
    public class VisitCandidate
    {
        public CustomerData Customer;
        /// <summary>Null when they never came.</summary>
        public CustomerRuntimeData Record;
        /// <summary>Added to the return chance of the profile.</summary>
        public float ChanceBonus;

        public bool IsNew => Record == null || Record.totalVisits == 0;
        public int DaysAway(int day) => day - Record.lastVisitDay;
    }

    /// <summary>Decides who comes on a day. Has no state; the random source is passed in, so tests can repeat it.</summary>
    public static class CustomerVisitScheduler
    {
        /// <summary>Most customers with a profile on a day. One place always stays open for a passer-by.</summary>
        public static int GetRegularLimit(int places, float share) =>
            places <= 1 ? places : Mathf.Clamp(Mathf.FloorToInt(places * share), 1, places - 1);

        /// <summary>
        /// The customers of a day, one entry per place; null is a passer-by. Nobody appears twice.
        /// People who stayed away longest go first, then new faces, then those who come by chance.
        /// </summary>
        public static List<CustomerData> Plan(IEnumerable<VisitCandidate> candidates, int day, int places,
            RegularCustomerConfig config, System.Random random)
        {
            var due = new List<VisitCandidate>();
            var newcomers = new List<VisitCandidate>();
            var lucky = new List<VisitCandidate>();
            var known = new HashSet<string>();
            foreach (VisitCandidate item in candidates)
            {
                CustomerProfileData profile = item.Customer != null ? item.Customer.Profile : null;
                if (profile == null || !known.Add(item.Customer.Id)) continue;
                if (item.IsNew)
                {
                    if (day >= profile.EarliestDay && newcomers.Count < config.MaximumNewcomers) newcomers.Add(item);
                    continue;
                }
                int away = item.DaysAway(day);
                if (away < profile.MinimumDaysBetweenVisits) continue;
                if (profile.MaximumDaysBetweenVisits > 0 && away >= profile.MaximumDaysBetweenVisits) due.Add(item);
                else if (random.NextDouble() < profile.ReturnChance + item.ChanceBonus) lucky.Add(item);
            }

            List<VisitCandidate> chosen = due.OrderByDescending(item => item.DaysAway(day))
                .Concat(newcomers)
                .Concat(Shuffle(lucky, random).OrderByDescending(item => item.DaysAway(day)))
                .Take(GetRegularLimit(places, config.MaximumRegularShare)).ToList();

            // New faces come first and in their order, so the first morning follows the story.
            List<CustomerData> first = chosen.Where(item => item.IsNew).Select(item => item.Customer).ToList();
            IEnumerable<CustomerData> others = chosen.Where(item => !item.IsNew).Select(item => item.Customer);
            others = others.Concat(Enumerable.Repeat<CustomerData>(null, Mathf.Max(0, places - chosen.Count)));
            return first.Concat(Shuffle(others, random)).ToList();
        }

        private static List<T> Shuffle<T>(IEnumerable<T> items, System.Random random)
        {
            List<T> list = items.ToList();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (list[i], list[other]) = (list[other], list[i]);
            }
            return list;
        }
    }
}
