using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    public enum ReputationUnlockType
    {
        Customer,
        Recipe,
        SpecialOrder,
        ShopUpgrade,
        Event
    }

    /// <summary>
    /// Something a level opens up. Systems that do not exist yet can already be announced here and later
    /// ask <see cref="ReputationRewardManager.IsUnlocked"/> for the ID.
    /// </summary>
    [Serializable]
    public class ReputationUnlock
    {
        [Tooltip("Stable unique ID that other systems ask for.")] public string id;
        public ReputationUnlockType type;
        [Tooltip("Shown to the player.")] public string displayName;
        [Tooltip("Off: shown as \"coming soon\", because the feature is not in the game yet.")] public bool available;
        [Tooltip("Only for the type Customer: joins the customers of the stall.")] public CustomerData customer;
    }

    [Serializable]
    public class ReputationLevelData
    {
        public string displayName;
        [Min(0), Tooltip("Points from which the level is reached. The first level always starts at 0.")]
        public int requiredPoints;
        [TextArea(1, 2)] public string description;
        [TextArea(1, 2), Tooltip("Message on the level-up screen.")] public string congratulation;
        [Min(0.1f), Tooltip("1.2 = 20 % more customers per day, averaged over several days.")]
        public float customerMultiplier = 1f;
        [Min(0), Tooltip("One-time gift in VND.")] public int moneyReward;
        public List<ReputationUnlock> unlocks = new List<ReputationUnlock>();
        [TextArea(1, 2), Tooltip("What arriving customers say about the stall at this level.")]
        public string[] customerRemarks = Array.Empty<string>();
    }

    [Serializable]
    public struct ReputationRatingChange
    {
        public QualityRating rating;
        public int change;
    }

    /// <summary>All numbers and texts of the reputation. Holds no progress; that is <see cref="ReputationData"/>.</summary>
    [CreateAssetMenu(fileName = "ReputationConfig", menuName = "Banh Mi/Reputation Config")]
    public class ReputationConfig : ScriptableObject
    {
        [SerializeField, Tooltip("From the lowest to the highest. Sorted by points automatically.")]
        private List<ReputationLevelData> levels = new List<ReputationLevelData>();

        [Header("Points per order")]
        [SerializeField] private List<ReputationRatingChange> ratingChanges = new List<ReputationRatingChange>();
        [SerializeField, Tooltip("Added when the customer waited until the patience was used up.")]
        private int impatientChange = -1;
        [SerializeField, Tooltip("When a waiting customer is sent away without a sandwich.")]
        private int cancelledChange = -1;
        [SerializeField, Min(0), Tooltip("One order never costs more points than this.")]
        private int maximumLoss = 4;

        [Header("What customers say")]
        [SerializeField, Min(1), Tooltip("Every how many orders a customer mentions the reputation.")]
        private int remarkInterval = 2;
        [SerializeField, TextArea(1, 2), Tooltip("Used while the reputation went down over the latest orders.")]
        private string[] doubtfulRemarks = Array.Empty<string>();

        public IReadOnlyList<ReputationLevelData> Levels => levels;
        public int MaxLevel => Mathf.Max(1, levels.Count);
        public int CancelledChange => Mathf.Max(-maximumLoss, cancelledChange);
        public int RemarkInterval => Mathf.Max(1, remarkInterval);
        public IReadOnlyList<string> DoubtfulRemarks => doubtfulRemarks;

        private void OnValidate() => levels.Sort((a, b) => a.requiredPoints.CompareTo(b.requiredPoints));

        /// <param name="level">Counts from 1.</param>
        public ReputationLevelData GetLevel(int level) =>
            level >= 1 && level <= levels.Count ? levels[level - 1] : null;

        /// <summary>The level that belongs to these points, counted from 1.</summary>
        public int GetLevelNumber(int points)
        {
            int level = 1;
            for (int i = 1; i < levels.Count; i++) if (points >= levels[i].requiredPoints) level = i + 1;
            return level;
        }

        /// <summary>What one judged order does to the reputation.</summary>
        /// <param name="influence">How much people listen to this customer, 1 = normal.</param>
        public int GetChange(QualityEvaluationResult result, float influence)
        {
            int change = 0;
            foreach (ReputationRatingChange item in ratingChanges) if (item.rating == result.rating) change = item.change;
            change = Mathf.RoundToInt(change * Mathf.Max(0f, influence));

            QualityCriterion time = result.GetCriterion(QualityCriterionId.Time);
            if (time != null && time.applicable && time.score == 0) change += impatientChange;
            return Mathf.Max(-maximumLoss, change);
        }
    }
}
