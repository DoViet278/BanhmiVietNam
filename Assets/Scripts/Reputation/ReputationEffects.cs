using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>What the reputation does to the business: more customers, and what they say on arrival.</summary>
    public class ReputationEffects : MonoBehaviour
    {
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private ShopUpgradeManager upgrades;

        /// <summary>1 = as many customers as without any reputation.</summary>
        public float CustomerMultiplier => reputation.LevelData != null ? reputation.LevelData.customerMultiplier : 1f;

        /// <summary>
        /// Fixed in the morning and saved. A level that changes during the day counts from the next one,
        /// so the queue never grows or shrinks while customers are being served.
        /// </summary>
        public int ExtraCustomersToday { get; private set; }

        /// <summary>The reputation and an attractive shop both bring people. Their shares are added, not multiplied.</summary>
        public void PlanDay(int day, int regularCustomers)
        {
            float attraction = upgrades.GetStat(ShopStat.CustomerAttraction) - 1f;
            ExtraCustomersToday = CountExtraCustomers(day, regularCustomers, CustomerMultiplier + attraction);
        }

        public void RestorePlan(int extraCustomers) => ExtraCustomersToday = Mathf.Max(0, extraCustomers);

        /// <summary>
        /// Whole customers for a fractional multiplier: 4 customers x 1.1 are 0.4 more per day, which makes
        /// two more within five days. Depends only on the day, so loading a game changes nothing.
        /// </summary>
        public static int CountExtraCustomers(int day, int regularCustomers, float multiplier)
        {
            double perDay = regularCustomers * (System.Math.Round(multiplier, 3) - 1d);
            if (perDay <= 0d || day < 1) return 0;
            const double rounding = 1e-6;
            return (int)(System.Math.Floor(day * perDay + rounding) - System.Math.Floor((day - 1) * perDay + rounding));
        }

        /// <summary>What this customer has heard about the stall, or null. Follows the real reputation.</summary>
        public string GetRemark(OrderData order)
        {
            int interval = reputation.Config.RemarkInterval;
            if (order == null || reputation.LevelData == null || order.Id % interval != 0) return null;
            IReadOnlyList<string> lines = reputation.RecentTrend < 0
                ? reputation.Config.DoubtfulRemarks
                : reputation.LevelData.customerRemarks;
            return lines == null || lines.Count == 0 ? null : lines[order.Id / interval % lines.Count];
        }
    }
}
