using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    [Serializable]
    public class QualityCriterionConfig
    {
        public QualityCriterionId id;
        public string displayName;
        [Min(0f), Tooltip("Importance relative to the other criteria. 0 switches the criterion off.")]
        public float weight;
        [Tooltip("Only for criteria that judge one spread, e.g. butter.")]
        public IngredientData spread;
    }

    [Serializable]
    public class QualityRatingConfig
    {
        public QualityRating rating;
        public string displayName;
        [Range(0, 100)] public int minimumScore;
        [Range(0, 3)] public int stars;
        [Tooltip("How the customer looks. Happy customers count as satisfied.")]
        public CustomerMood mood;
        public Color color = Color.white;
    }

    /// <summary>
    /// Weights, limits and scores of the sandwich evaluation. What counts as golden bread, a clean cut
    /// or enough butter is set where the mechanic is configured: ToastSettings, CuttingSettings and the
    /// spread profile of the ingredient.
    /// </summary>
    [CreateAssetMenu(fileName = "QualityEvaluationConfig", menuName = "Banh Mi/Quality Evaluation Config")]
    public class QualityEvaluationConfig : ScriptableObject
    {
        [SerializeField] private List<QualityCriterionConfig> criteria = new List<QualityCriterionConfig>();
        [SerializeField, Tooltip("Any order. The highest minimum score that was reached wins.")]
        private List<QualityRatingConfig> ratings = new List<QualityRatingConfig>();

        [Header("Ingredients")]
        [SerializeField, Range(0f, 100f), Tooltip("Points lost for each kind of ingredient nobody asked for.")]
        private float extraIngredientPenalty = 20f;
        [SerializeField, Min(0), Tooltip("Pieces of an unrequested ingredient the customer overlooks.")]
        private int extraPieceTolerance;
        [SerializeField, Min(0), Tooltip("Pieces a filling may be over or under the order without losing points.")]
        private int quantityTolerance;

        [Header("Toasting scores")]
        [SerializeField, Range(0f, 100f)] private float rawScore;
        [SerializeField, Range(0f, 100f)] private float clearlyUnderScore = 40f;
        [SerializeField, Range(0f, 100f)] private float slightlyUnderScore = 70f;
        [SerializeField, Range(0f, 100f)] private float perfectToastScore = 100f;
        [SerializeField, Range(0f, 100f)] private float slightlyOverScore = 70f;
        [SerializeField, Range(0f, 100f)] private float burntScore;

        [Header("Butter, pate and sauce")]
        [SerializeField, Range(0f, 1f), Tooltip("Share of the ideal coverage that is still good.")]
        private float slightlyThinShare = 0.75f;
        [SerializeField, Range(0f, 1f), Tooltip("Below this share of the ideal coverage there is almost nothing on the bread.")]
        private float almostNoneShare = 0.25f;
        [SerializeField, Range(0f, 1f), Tooltip("Below this the covered part is too lumpy.")]
        private float evenConsistency = 0.5f;
        [SerializeField, Range(0f, 1f), Tooltip("Below this too much of the spread lies on one side of the bread.")]
        private float evenDistribution = 0.6f;
        [SerializeField, Range(0f, 100f)] private float excellentSpreadScore = 100f;
        [SerializeField, Range(0f, 100f)] private float goodSpreadScore = 80f;
        [SerializeField, Range(0f, 100f)] private float averageSpreadScore = 55f;
        [SerializeField, Range(0f, 100f)] private float poorSpreadScore = 20f;

        [Header("Cut vegetables")]
        [SerializeField, Range(0f, 100f)] private float goodCutScore = 100f;
        [SerializeField, Range(0f, 100f)] private float slightlyOffCutScore = 75f;
        [SerializeField, Range(0f, 100f)] private float badCutScore = 40f;

        [Header("Placement")]
        [SerializeField, Range(0f, 1f), Tooltip("Share of a piece that has to lie on the bread. Low values forgive big fingers.")]
        private float requiredInsideShare = 0.6f;
        [SerializeField, Min(0f), Tooltip("Pieces of the same ingredient closer than this lie on top of each other. The bread is about 800 wide.")]
        private float pileDistance = 45f;
        [SerializeField, Range(0f, 1f), Tooltip("Share of piled pieces that is fine.")]
        private float toleratedPileShare = 0.25f;
        [SerializeField, Range(0f, 1f), Tooltip("Share of the bread length the fillings should reach across.")]
        private float requiredSpreadWidth = 0.4f;
        [SerializeField, Min(2), Tooltip("With fewer pieces the reach is not judged.")]
        private int minimumPiecesForWidth = 4;
        [SerializeField, Range(0f, 100f)] private float outsidePenalty = 40f;
        [SerializeField, Range(0f, 100f)] private float pilePenalty = 35f;
        [SerializeField, Range(0f, 100f)] private float narrowPenalty = 25f;

        [Header("Preparation time in seconds, multiplied by the customer's patience")]
        [SerializeField, Min(1f)] private float fastSeconds = 75f;
        [SerializeField, Min(1f)] private float normalSeconds = 120f;
        [SerializeField, Min(1f), Tooltip("After this the patience has run out.")] private float slowSeconds = 200f;
        [SerializeField, Range(0f, 100f)] private float fastScore = 100f;
        [SerializeField, Range(0f, 100f)] private float normalScore = 80f;
        [SerializeField, Range(0f, 100f)] private float slowScore = 50f;
        [SerializeField, Range(0f, 100f)] private float expiredScore;

        public IReadOnlyList<QualityCriterionConfig> Criteria => criteria;
        public IReadOnlyList<QualityRatingConfig> Ratings => ratings;
        public float ExtraIngredientPenalty => extraIngredientPenalty;
        public int ExtraPieceTolerance => extraPieceTolerance;
        public int QuantityTolerance => quantityTolerance;
        public float SlightlyThinShare => slightlyThinShare;
        public float AlmostNoneShare => almostNoneShare;
        public float EvenConsistency => evenConsistency;
        public float EvenDistribution => evenDistribution;
        public float ExcellentSpreadScore => excellentSpreadScore;
        public float GoodSpreadScore => goodSpreadScore;
        public float AverageSpreadScore => averageSpreadScore;
        public float PoorSpreadScore => poorSpreadScore;
        public float RequiredInsideShare => requiredInsideShare;
        public float PileDistance => pileDistance;
        public float ToleratedPileShare => toleratedPileShare;
        public float RequiredSpreadWidth => requiredSpreadWidth;
        public int MinimumPiecesForWidth => minimumPiecesForWidth;
        public float OutsidePenalty => outsidePenalty;
        public float PilePenalty => pilePenalty;
        public float NarrowPenalty => narrowPenalty;

        public float GetToastScore(ToastQuality quality)
        {
            switch (quality)
            {
                case ToastQuality.ClearlyUnder: return clearlyUnderScore;
                case ToastQuality.SlightlyUnder: return slightlyUnderScore;
                case ToastQuality.Perfect: return perfectToastScore;
                case ToastQuality.SlightlyOver: return slightlyOverScore;
                case ToastQuality.Burnt: return burntScore;
                default: return rawScore;
            }
        }

        public float GetCutScore(CutQuality quality)
        {
            return quality == CutQuality.Good ? goodCutScore
                : quality == CutQuality.TooThin || quality == CutQuality.TooThick ? slightlyOffCutScore : badCutScore;
        }

        public ServiceSpeed GetSpeed(float seconds, float patience)
        {
            if (seconds <= fastSeconds * patience) return ServiceSpeed.Fast;
            if (seconds <= normalSeconds * patience) return ServiceSpeed.Normal;
            return seconds <= slowSeconds * patience ? ServiceSpeed.Slow : ServiceSpeed.Expired;
        }

        public float GetSpeedScore(ServiceSpeed speed)
        {
            switch (speed)
            {
                case ServiceSpeed.Fast: return fastScore;
                case ServiceSpeed.Normal: return normalScore;
                case ServiceSpeed.Slow: return slowScore;
                default: return expiredScore;
            }
        }

        /// <summary>The best rating whose minimum was reached, or null when none are configured.</summary>
        public QualityRatingConfig GetRating(int score)
        {
            QualityRatingConfig best = null;
            QualityRatingConfig lowest = null;
            foreach (QualityRatingConfig item in ratings)
            {
                if (lowest == null || item.minimumScore < lowest.minimumScore) lowest = item;
                if (score >= item.minimumScore && (best == null || item.minimumScore > best.minimumScore)) best = item;
            }
            return best ?? lowest;
        }

        private void OnValidate()
        {
            normalSeconds = Mathf.Max(normalSeconds, fastSeconds);
            slowSeconds = Mathf.Max(slowSeconds, normalSeconds);
            almostNoneShare = Mathf.Min(almostNoneShare, slightlyThinShare);
        }
    }
}
