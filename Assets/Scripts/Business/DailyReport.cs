using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Money movements of one day. Ingredients count when they are bought, never again when they are
    /// sold, so the profit always matches what happened to the balance.
    /// </summary>
    [Serializable]
    public class DailyReport
    {
        public int day = 1;
        public int customersServed;
        public int sandwichesSold;
        public int revenue;
        public int ingredientExpenses;
        public int stallFee;
        public int upgradeExpenses;
        /// <summary>Help from outside. Changes the balance but is not profit.</summary>
        public int gifts;
        /// <summary>Part of the revenue that was paid on top of the price for good work.</summary>
        public int qualityBonuses;
        public int ratedOrders;
        public int scoreTotal;

        /// <summary>Average quality of the day, 0..100.</summary>
        public int AverageScore => ratedOrders > 0 ? Mathf.RoundToInt(scoreTotal / (float)ratedOrders) : 0;

        public int NetProfit => revenue - ingredientExpenses - stallFee - upgradeExpenses;
    }
}
