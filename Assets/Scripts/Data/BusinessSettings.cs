using UnityEngine;

namespace BanhMi
{
    /// <summary>Numbers that decide how hard it is to run the stall. Ingredient and recipe prices are on their own assets.</summary>
    [CreateAssetMenu(fileName = "BusinessSettings", menuName = "Banh Mi/Business Settings")]
    public class BusinessSettings : ScriptableObject
    {
        [Header("Starting out")]
        [SerializeField, Min(0), Tooltip("Money a new player starts with, in VND.")]
        private int startingMoney = 100000;

        [Header("Every day")]
        [SerializeField, Min(1)] private int customersPerDay = 4;
        [SerializeField, Min(0), Tooltip("Paid when the day ends. Never more than the player owns.")]
        private int stallFee = 8000;

        [Header("Without any upgrade")]
        [SerializeField, Min(1), Tooltip("Pieces of each ingredient that fit into the storage.")]
        private int storagePerIngredient = 30;

        [Header("Selling")]
        [SerializeField, Range(0.1f, 1f), Tooltip("Share of correct fillings from which the full price is paid. Below it the customer pays proportionally.")]
        private float fullPriceAccuracy = 0.9f;
        [SerializeField, Range(0f, 1f), Tooltip("Share of the price paid even for a completely wrong sandwich.")]
        private float minimumShare = 0.2f;
        [SerializeField, Min(1)] private int priceRounding = 500;

        [Header("When the money runs out")]
        [SerializeField, Min(0), Tooltip("Gift offered when no recipe can be made any more.")]
        private int rescueMoney = 40000;
        [SerializeField, Min(0)] private int rescueLimit = 1;

        public int StartingMoney => startingMoney;
        public int CustomersPerDay => customersPerDay;
        public int StallFee => stallFee;
        public int RescueMoney => rescueMoney;
        public int RescueLimit => rescueLimit;

        /// <summary>The value of a statistic before any upgrade. Most are multipliers, so 1 means normal.</summary>
        public float GetBaseValue(ShopStat stat)
        {
            switch (stat)
            {
                case ShopStat.None: return 0f;
                case ShopStat.CustomersPerDay: return customersPerDay;
                case ShopStat.StorageCapacity: return storagePerIngredient;
                default: return 1f;
            }
        }

        /// <summary>What a customer pays for a sandwich with this share of correct fillings.</summary>
        public int GetPayment(int sellPrice, float accuracy)
        {
            if (accuracy >= fullPriceAccuracy) return sellPrice;
            return Mathf.RoundToInt(sellPrice * Mathf.Clamp(accuracy, minimumShare, 1f) / priceRounding) * priceRounding;
        }
    }
}
