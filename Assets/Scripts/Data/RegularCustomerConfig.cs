using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    [Serializable]
    public class RelationshipLevelData
    {
        public string displayName;
        [Min(0)] public int requiredPoints;
        [TextArea(1, 2)] public string description;
        [Tooltip("Shown to the player as the benefit of this level.")] public string benefit;

        [Header("While on this level")]
        [Range(0f, 1f), Tooltip("Share of the price on top, for a preferred recipe that was made well.")] public float tipShare;
        [Range(0f, 1f), Tooltip("Added to the chance of coming back.")] public float returnChanceBonus;

        [Header("Once, when it is reached for the first time")]
        [Min(0), Tooltip("Ingredient preferences the customer tells about.")] public int revealedPreferences;
        public MissionReward reward = new MissionReward();
    }

    [Serializable]
    public struct RelationshipRatingChange
    {
        public QualityRating rating;
        public int change;
    }

    /// <summary>
    /// Everybody who can come to the shop, and the rules for getting to know them. Personal habits are on
    /// the profile of each customer.
    /// </summary>
    [CreateAssetMenu(fileName = "RegularCustomerConfig", menuName = "Banh Mi/Regular Customer Config")]
    public class RegularCustomerConfig : ScriptableObject
    {
        [Header("People")]
        [SerializeField, Tooltip("Customers with a profile, in the order of the customer book. Those that a reputation level brings stay away until then.")]
        private List<CustomerData> regulars = new List<CustomerData>();
        [SerializeField, Tooltip("Customers without a profile.")] private List<CustomerData> passersby = new List<CustomerData>();

        [Header("Who comes on a day")]
        [SerializeField, Range(0f, 1f), Tooltip("Most customers with a profile, as a share of the day. At least one place is left to passers-by.")]
        private float maximumRegularShare = 0.75f;
        [SerializeField, Min(0), Tooltip("Most new faces on one day.")] private int maximumNewcomers = 3;

        [Header("Getting to know them")]
        [SerializeField] private List<RelationshipLevelData> levels = new List<RelationshipLevelData>();
        [SerializeField, Min(1), Tooltip("From this level on they count as regular customers.")] private int regularLevel = 4;
        [SerializeField, Min(0), Tooltip("Nobody gets more points than this.")] private int maximumPoints = 250;
        [SerializeField, Tooltip("Off: points never fall below what the best level so far needs.")] private bool levelsCanDrop = true;
        [SerializeField, Min(1), Tooltip("Served orders after which the player knows the favourite recipe.")]
        private int ordersUntilFavoriteIsKnown = 3;
        [SerializeField, Min(0), Tooltip("Most personal wishes in one order.")] private int maximumRequests = 2;

        [Header("Points for an order")]
        [SerializeField] private List<RelationshipRatingChange> ratingChanges = new List<RelationshipRatingChange>();
        [SerializeField, Tooltip("A preferred recipe that was made well.")] private int preferredRecipeBonus = 3;
        [SerializeField, Tooltip("All personal wishes were respected.")] private int requestBonus = 2;
        [SerializeField, Tooltip("A personal wish was ignored. Negative.")] private int requestPenalty = -3;
        [SerializeField, Tooltip("Something is missing or was not ordered. Negative.")] private int wrongIngredientPenalty = -2;
        [SerializeField, Tooltip("The customer lost patience. Negative.")] private int waitingPenalty = -2;
        [SerializeField, Tooltip("Every good order from the length of the streak on.")] private int streakBonus = 2;
        [SerializeField, Min(2)] private int streakLength = 3;
        [SerializeField, Tooltip("Sent away without a sandwich. Negative.")] private int cancelledPenalty = -4;

        public IReadOnlyList<CustomerData> Regulars => regulars;
        public IReadOnlyList<CustomerData> Passersby => passersby;
        public float MaximumRegularShare => maximumRegularShare;
        public int MaximumNewcomers => maximumNewcomers;
        public IReadOnlyList<RelationshipLevelData> Levels => levels;
        public int RegularLevel => regularLevel;
        public int MaximumPoints => maximumPoints;
        public bool LevelsCanDrop => levelsCanDrop;
        public int OrdersUntilFavoriteIsKnown => ordersUntilFavoriteIsKnown;
        public int MaximumRequests => maximumRequests;
        public int PreferredRecipeBonus => preferredRecipeBonus;
        public int RequestBonus => requestBonus;
        public int RequestPenalty => requestPenalty;
        public int WrongIngredientPenalty => wrongIngredientPenalty;
        public int WaitingPenalty => waitingPenalty;
        public int StreakBonus => streakBonus;
        public int StreakLength => streakLength;
        public int CancelledPenalty => cancelledPenalty;

        /// <summary>The customer with this ID, passers-by included, or null.</summary>
        public CustomerData Find(string id) =>
            regulars.Concat(passersby).FirstOrDefault(item => item != null && item.Id == id);

        public int GetRatingChange(QualityRating rating) => ratingChanges.Find(item => item.rating == rating).change;

        /// <summary>Counts from 1.</summary>
        public RelationshipLevelData GetLevel(int level) => level >= 1 && level <= levels.Count ? levels[level - 1] : null;

        /// <summary>The highest level whose points were reached, at least 1.</summary>
        public int GetLevelFor(int points)
        {
            int level = 1;
            for (int i = 1; i < levels.Count; i++) if (points >= levels[i].requiredPoints) level = i + 1;
            return level;
        }
    }
}
