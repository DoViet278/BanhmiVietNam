using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>What one order did to a relationship.</summary>
    public readonly struct RelationshipChange
    {
        public readonly CustomerData Customer;
        public readonly int OldPoints;
        public readonly int NewPoints;
        public readonly int OldLevel;
        public readonly int NewLevel;

        public RelationshipChange(CustomerData customer, int oldPoints, int newPoints, int oldLevel, int newLevel)
        {
            Customer = customer;
            OldPoints = oldPoints;
            NewPoints = newPoints;
            OldLevel = oldLevel;
            NewLevel = newLevel;
        }
    }

    /// <summary>
    /// Remembers the customers with a profile: visits, relationship, what the player knows about them and
    /// which rewards were paid. It follows the orders through events and knows nothing about the UI. The
    /// rules are in <see cref="RelationshipRules"/>, who comes is decided by <see cref="CustomerVisitPlanner"/>.
    /// </summary>
    public class RegularCustomerManager : MonoBehaviour
    {
        [SerializeField] private RegularCustomerConfig config;
        [SerializeField] private OrderManager orders;
        [SerializeField] private GameProgress progress;
        [SerializeField, Tooltip("Pays the one-time rewards of the levels.")] private MissionRewardManager rewards;

        /// <summary>Live records for saving. Change them only through this class.</summary>
        public CustomerSaveData Data { get; private set; } = new CustomerSaveData();
        public RegularCustomerConfig Config => config;
        public int DiscoveredCount => Data.records.Count;
        public int RegularCount => Data.records.Count(item => config.GetLevelFor(item.points) >= config.RegularLevel);

        /// <summary>A customer with a profile came for the very first time.</summary>
        public event Action<CustomerData> CustomerDiscovered;
        /// <summary>Somebody the player knows came again.</summary>
        public event Action<CustomerData> CustomerReturned;
        /// <summary>Any visit of a customer with a profile, after it was counted.</summary>
        public event Action<OrderData> VisitStarted;
        public event Action<OrderData, CustomerVisitRecord> VisitCompleted;
        public event Action<RelationshipChange> RelationshipChanged;
        /// <summary>Up or down.</summary>
        public event Action<RelationshipChange> LevelChanged;
        /// <summary>The player learned the favourite recipe of this customer.</summary>
        public event Action<CustomerData, RecipeData> FavoriteDiscovered;
        public event Action<CustomerData, IngredientPreference> PreferenceDiscovered;
        /// <summary>A level was reached for the first time and its reward was paid, with the level number.</summary>
        public event Action<CustomerData, int> RewardClaimed;
        /// <summary>Raised after any of the above and after loading. For displays and saving.</summary>
        public event Action Changed;

        private void OnEnable()
        {
            orders.OrderStarted += HandleOrderStarted;
            orders.OrderCompleted += HandleOrderCompleted;
            orders.OrderCancelled += HandleOrderCancelled;
        }

        private void OnDisable()
        {
            orders.OrderStarted -= HandleOrderStarted;
            orders.OrderCompleted -= HandleOrderCompleted;
            orders.OrderCancelled -= HandleOrderCancelled;
        }

        // ---- questions

        /// <summary>Null for passers-by and for people who never came.</summary>
        public CustomerRuntimeData GetRecord(CustomerData customer) =>
            customer != null && customer.IsPersistent ? Data.records.Find(item => item.customerId == customer.Id) : null;

        public int GetLevel(CustomerData customer) => config.GetLevelFor(GetRecord(customer)?.points ?? 0);

        public RelationshipLevelData GetLevelData(CustomerData customer) => config.GetLevel(GetLevel(customer));

        public bool IsRegular(CustomerData customer) => GetRecord(customer) != null && GetLevel(customer) >= config.RegularLevel;

        /// <summary>What the customer adds to the price because they like the shop. Does not pay anything.</summary>
        public int GetTip(OrderData order, QualityEvaluationResult result) =>
            GetRecord(order.Customer) != null ? RelationshipRules.GetTip(GetLevelData(order.Customer), order, result) : 0;

        /// <summary>The points of an order, or null when its customer has no profile or it is too long ago.</summary>
        public int? GetChange(OrderData order) =>
            GetRecord(order.Customer)?.history.Find(item => item.orderId == order.Id)?.points;

        /// <summary>What the customer says when ordering, or null for passers-by.</summary>
        public string GetOrderLine(OrderData order)
        {
            if (!order.Customer.IsPersistent) return null;
            CustomerRuntimeData record = GetRecord(order.Customer);
            // This visit may or may not be counted yet, depending on who hears about the order first.
            int prior = record == null ? 0 : record.totalVisits - (Data.lastVisitOrderId >= order.Id ? 1 : 0);
            return CustomerDialogue.GetOrderLine(order, record, prior);
        }

        // ---- a visit

        private void HandleOrderStarted(OrderData order)
        {
            // After loading, the waiting customer orders again. That is still the same visit.
            if (order.Id <= Data.lastVisitOrderId) return;
            Data.lastVisitOrderId = order.Id;
            if (!order.Customer.IsPersistent) return;

            CustomerRuntimeData record = GetRecord(order.Customer);
            bool isNew = record == null;
            if (isNew)
            {
                record = new CustomerRuntimeData { customerId = order.Customer.Id, firstVisitDay = progress.CurrentDay };
                Data.records.Add(record);
            }
            record.totalVisits++;
            record.lastVisitDay = progress.CurrentDay;

            if (isNew) CustomerDiscovered?.Invoke(order.Customer);
            else CustomerReturned?.Invoke(order.Customer);
            VisitStarted?.Invoke(order);
            Changed?.Invoke();
        }

        private void HandleOrderCompleted(OrderData order, QualityEvaluationResult result)
        {
            if (order == null || result == null || !TryClose(order, out CustomerRuntimeData record)) return;

            int change = RelationshipRules.GetChange(config, order, result, record);
            record.completedOrders++;
            record.moneySpent += result.reward.Total;
            if (order.Recipe == order.Customer.Profile.FavoriteRecipe) record.favoriteOrders++;
            bool good = RelationshipRules.IsGood(result);
            record.goodStreak = good ? record.goodStreak + 1 : 0;
            if (good) record.satisfiedOrders++;
            else if (result.rating == QualityRating.Poor) record.dissatisfiedOrders++;
            Finish(order, record, change, new CustomerVisitRecord { score = result.score, satisfied = good, moneySpent = result.reward.Total });
        }

        private void HandleOrderCancelled(OrderData order)
        {
            if (order == null || !TryClose(order, out CustomerRuntimeData record)) return;
            record.dissatisfiedOrders++;
            record.goodStreak = 0;
            Finish(order, record, config.CancelledPenalty, new CustomerVisitRecord { score = -1 });
        }

        /// <summary>True exactly once per order, and only for customers with a record.</summary>
        private bool TryClose(OrderData order, out CustomerRuntimeData record)
        {
            record = null;
            if (order.Id <= Data.lastResultOrderId) return false;
            Data.lastResultOrderId = order.Id;
            record = GetRecord(order.Customer);
            return record != null;
        }

        private void Finish(OrderData order, CustomerRuntimeData record, int change, CustomerVisitRecord visit)
        {
            CustomerData customer = order.Customer;
            int oldPoints = record.points;
            int oldLevel = config.GetLevelFor(oldPoints);
            record.points = RelationshipRules.ClampPoints(config, oldPoints + change, record.highestLevel);
            int newLevel = config.GetLevelFor(record.points);
            int bestBefore = record.highestLevel;
            record.highestLevel = Mathf.Max(bestBefore, newLevel);

            visit.day = progress.CurrentDay;
            visit.orderId = order.Id;
            visit.recipeId = order.Recipe.Id;
            visit.points = record.points - oldPoints;
            record.AddToHistory(visit);

            bool learnedFavorite = TryLearnFavorite(customer.Profile, record);
            var learned = new List<IngredientPreference>();
            var rewarded = new List<int>();
            for (int level = bestBefore + 1; level <= record.highestLevel; level++)
            {
                learned.AddRange(LearnPreferences(customer.Profile, record, config.GetLevel(level).revealedPreferences));
                if (record.claimedLevels.Contains(level)) continue;
                // Marked before anything is paid, so nothing the reward sets in motion can repeat it.
                record.claimedLevels.Add(level);
                rewarded.Add(level);
            }

            // Everything is final now, so listeners may read or save right away.
            foreach (int level in rewarded) rewards.Grant(config.GetLevel(level).reward);
            var summary = new RelationshipChange(customer, oldPoints, record.points, oldLevel, newLevel);
            VisitCompleted?.Invoke(order, visit);
            if (record.points != oldPoints) RelationshipChanged?.Invoke(summary);
            if (newLevel != oldLevel) LevelChanged?.Invoke(summary);
            foreach (int level in rewarded) RewardClaimed?.Invoke(customer, level);
            if (learnedFavorite) FavoriteDiscovered?.Invoke(customer, customer.Profile.FavoriteRecipe);
            foreach (IngredientPreference item in learned) PreferenceDiscovered?.Invoke(customer, item);
            Changed?.Invoke();
        }

        private bool TryLearnFavorite(CustomerProfileData profile, CustomerRuntimeData record)
        {
            if (!string.IsNullOrEmpty(record.favoriteRecipeId) || profile.FavoriteRecipe == null
                || record.completedOrders < config.OrdersUntilFavoriteIsKnown) return false;
            record.favoriteRecipeId = profile.FavoriteRecipe.Id;
            return true;
        }

        private static List<IngredientPreference> LearnPreferences(CustomerProfileData profile, CustomerRuntimeData record, int count)
        {
            List<IngredientPreference> learned = profile.IngredientPreferences
                .Where(item => item.ingredient != null && !record.Knows(item)).Take(count).ToList();
            record.knownIngredients.AddRange(learned.Select(item => item.ingredient.Id));
            return learned;
        }

        // ---- saving

        public void ResetProgress() => Restore(null);

        /// <summary>Continues with saved records. Nothing is announced and nothing is paid.</summary>
        public void Restore(CustomerSaveData saved)
        {
            Data = saved ?? new CustomerSaveData();
            Data.records ??= new List<CustomerRuntimeData>();
            Data.lastVisitOrderId = Mathf.Max(0, Data.lastVisitOrderId);
            Data.lastResultOrderId = Mathf.Max(0, Data.lastResultOrderId);
            var known = new HashSet<string>();
            // Customers can disappear from the game, and nobody may be in the list twice.
            Data.records.RemoveAll(item => item == null || !IsKnownRegular(item.customerId) || !known.Add(item.customerId));
            foreach (CustomerRuntimeData record in Data.records) Repair(record);
            Changed?.Invoke();
        }

        private bool IsKnownRegular(string id)
        {
            CustomerData customer = config.Find(id);
            return customer != null && customer.IsPersistent;
        }

        private void Repair(CustomerRuntimeData record)
        {
            record.claimedLevels ??= new List<int>();
            record.knownIngredients ??= new List<string>();
            record.history ??= new List<CustomerVisitRecord>();
            record.history.RemoveAll(item => item == null);
            record.points = Mathf.Clamp(record.points, 0, config.MaximumPoints);
            record.highestLevel = Mathf.Max(1, record.highestLevel);
        }
    }
}
