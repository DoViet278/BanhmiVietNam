using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// What an order does to the relationship. Only reads the finished evaluation; the quality itself is
    /// never judged here.
    /// </summary>
    public static class RelationshipRules
    {
        private const int TipRounding = 100;

        public static bool IsGood(QualityEvaluationResult result) => result.rating >= QualityRating.Good;

        /// <param name="record">The customer before this order.</param>
        public static int GetChange(RegularCustomerConfig config, OrderData order, QualityEvaluationResult result,
            CustomerRuntimeData record)
        {
            bool good = IsGood(result);
            int change = config.GetRatingChange(result.rating);
            if (good && order.Customer.Profile.Prefers(order.Recipe)) change += config.PreferredRecipeBonus;
            if (order.Requests.Count > 0) change += RespectsRequests(order, result) ? config.RequestBonus : config.RequestPenalty;
            if (Has(result, FeedbackCode.IngredientMissing) || Has(result, FeedbackCode.IngredientUnwanted)) change += config.WrongIngredientPenalty;
            if (Has(result, FeedbackCode.PatienceExpired)) change += config.WaitingPenalty;
            if (good && record.goodStreak + 1 >= config.StreakLength) change += config.StreakBonus;
            return change;
        }

        /// <summary>The evaluation compares with the personal order, so a wrong number of the ingredient breaks the wish.</summary>
        public static bool RespectsRequests(OrderData order, QualityEvaluationResult result)
        {
            foreach (IngredientPreference wish in order.Requests)
            {
                if (result.mistakes.Exists(item => item.ingredientId == wish.ingredient.Id
                    && (item.criterion == QualityCriterionId.IngredientAccuracy || item.criterion == QualityCriterionId.Quantity))) return false;
            }
            return true;
        }

        public static int ClampPoints(RegularCustomerConfig config, int points, int highestLevel)
        {
            int minimum = config.LevelsCanDrop ? 0 : config.GetLevel(highestLevel)?.requiredPoints ?? 0;
            return Mathf.Clamp(points, minimum, Mathf.Max(minimum, config.MaximumPoints));
        }

        /// <summary>In VND. Nobody tips for the wrong order or for something they do not care about.</summary>
        public static int GetTip(RelationshipLevelData level, OrderData order, QualityEvaluationResult result)
        {
            CustomerProfileData profile = order.Customer.Profile;
            bool deserved = profile != null && level != null && IsGood(result) && profile.Prefers(order.Recipe)
                && result.reward.basePayment >= result.reward.price;
            return deserved ? Mathf.RoundToInt(result.reward.price * level.tipShare * profile.Generosity / TipRounding) * TipRounding : 0;
        }

        private static bool Has(QualityEvaluationResult result, FeedbackCode code) => result.mistakes.Exists(item => item.code == code);
    }
}
