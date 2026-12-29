using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    [Serializable]
    public struct QualityBonusTier
    {
        [Range(0, 100)] public int minimumScore;
        [Range(0f, 1f), Tooltip("Share of the selling price paid on top.")] public float bonusShare;
    }

    /// <summary>Extra money for good work. The price itself comes from the recipe and BusinessSettings.</summary>
    [CreateAssetMenu(fileName = "RewardConfig", menuName = "Banh Mi/Reward Config")]
    public class RewardConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Any order. The tier with the highest minimum score that was reached counts.")]
        private List<QualityBonusTier> qualityBonus = new List<QualityBonusTier>();
        [SerializeField, Min(1)] private int rounding = 100;

        [Header("Special bonus")]
        [SerializeField, Range(0, 101), Tooltip("101 switches the special bonus off.")]
        private int specialBonusScore = 100;
        [SerializeField, Min(0), Tooltip("In VND.")] private int specialBonus = 1000;

        /// <param name="price">Selling price of the recipe.</param>
        /// <param name="basePayment">What is left of the price after deductions for wrong fillings.</param>
        public OrderReward Calculate(int price, int basePayment, int score)
        {
            var reward = new OrderReward { price = price, basePayment = basePayment };
            // Nobody tips for the wrong order.
            if (basePayment < price) return reward;

            float share = 0f;
            int reached = -1;
            foreach (QualityBonusTier tier in qualityBonus)
            {
                if (score < tier.minimumScore || tier.minimumScore <= reached) continue;
                reached = tier.minimumScore;
                share = tier.bonusShare;
            }
            reward.qualityBonus = Mathf.RoundToInt(price * share / rounding) * rounding;
            if (score >= specialBonusScore) reward.specialBonus = specialBonus;
            return reward;
        }
    }
}
