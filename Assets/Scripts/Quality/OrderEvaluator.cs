using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Judges a finished order: collects the measurements, scores them and works out the payment. It
    /// changes nothing in the game; whoever is interested listens to <see cref="OrderEvaluated"/>.
    /// </summary>
    public class OrderEvaluator : MonoBehaviour
    {
        /// <summary>Older results are dropped, so the save file stays small.</summary>
        public const int HistoryLimit = 20;

        [SerializeField] private OrderManager orders;
        [SerializeField] private GameProgress progress;
        [SerializeField] private ShopUpgradeManager upgrades;
        [SerializeField, Tooltip("Knows how much a regular customer tips.")] private RegularCustomerManager regulars;

        [SerializeField] private DailyEventEffects events;

        [Header("Data")]
        [SerializeField] private QualityEvaluationConfig config;
        [SerializeField] private QualityFeedbackData feedback;
        [SerializeField] private RewardConfig rewards;
        [SerializeField] private BusinessSettings business;
        [SerializeField] private ToastSettings toastSettings;
        [SerializeField] private CuttingSettings cuttingSettings;

        [SerializeField, Tooltip("Cooking mechanics that implement IQualityDataSource.")]
        private MonoBehaviour[] sources = Array.Empty<MonoBehaviour>();

        private readonly List<QualityEvaluationResult> history = new List<QualityEvaluationResult>();
        private QualityCriteriaRater rater;

        /// <summary>The latest paid orders, oldest first.</summary>
        public IReadOnlyList<QualityEvaluationResult> History => history;

        /// <summary>Raised once per order, before it is paid.</summary>
        public event Action<OrderData, QualityEvaluationResult> OrderEvaluated;

        private void OnEnable() => orders.OrderCompleted += HandleOrderCompleted;

        private void OnDisable() => orders.OrderCompleted -= HandleOrderCompleted;

        public void RestoreHistory(IEnumerable<QualityEvaluationResult> results)
        {
            history.Clear();
            if (results == null) return;
            foreach (QualityEvaluationResult result in results) if (result != null) AddToHistory(result);
        }

        /// <summary>Judges the sandwich as it is now. Asking again for the same order returns the first result.</summary>
        public QualityEvaluationResult Evaluate(OrderData order)
        {
            if (order.Evaluation != null) return order.Evaluation;

            CookingQualityData data = CollectData();
            var findings = new List<QualityFinding>();
            rater ??= new QualityCriteriaRater(config, toastSettings, cuttingSettings);
            var result = new QualityEvaluationResult
            {
                orderId = order.Id,
                day = progress.CurrentDay,
                customerId = order.Customer.Id,
                recipeId = order.Recipe.Id,
                completionSeconds = order.PreparationSeconds,
                criteria = rater.Rate(order.Ingredients, data, order.PreparationSeconds, GetPatience(order.Customer),
                    findings)
            };
            result.score = QualityScoreCalculator.Calculate(result.criteria);
            QualityRatingConfig rating = config.GetRating(result.score);
            if (rating != null)
            {
                result.rating = rating.rating;
                result.mood = rating.mood;
            }
            QualityFeedbackGenerator.Write(result, findings, feedback);
            result.customerComment = order.Customer.GetComment(result.rating, order.Id);

            int price = order.Recipe.SellPrice;
            float correctShare = data.Contents != null ? QualityRules.RateOrder(order.Ingredients, data.Contents) : 1f;
            result.reward = rewards.Calculate(price, business.GetPayment(price, correctShare), result.score);
            result.reward.loyaltyBonus = regulars.GetTip(order, result);
            result.reward.eventBonus = events.GetOrderBonus(order, result.score, result.reward);

            order.SetEvaluation(result);
            OrderEvaluated?.Invoke(order, result);
            return result;
        }

        /// <summary>How patient this customer is, 1 = normal: habit, then upgrades, then events.</summary>
        public float GetPatience(CustomerData customer) =>
            events.GetPatience(customer.Patience * upgrades.GetStat(ShopStat.CustomerPatience), customer);

        private CookingQualityData CollectData()
        {
            var data = new CookingQualityData();
            foreach (MonoBehaviour source in sources)
            {
                if (source is IQualityDataSource provider) provider.WriteQualityData(data);
                else Debug.LogWarning("Not a quality data source: " + source, this);
            }
            return data;
        }

        private void HandleOrderCompleted(OrderData order, QualityEvaluationResult result) => AddToHistory(result);

        private void AddToHistory(QualityEvaluationResult result)
        {
            history.Add(result);
            if (history.Count > HistoryLimit) history.RemoveAt(0);
        }
    }
}
