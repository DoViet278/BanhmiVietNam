using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Keeps the reputation points and the level that follows from them. It listens to finished and
    /// cancelled orders and takes rewards; levels, effects and the UI build on its events.
    /// </summary>
    public class ReputationManager : MonoBehaviour
    {
        /// <summary>Older changes are dropped, so the save file stays small.</summary>
        public const int HistoryLimit = 20;
        private const int TrendLength = 3;

        [SerializeField] private OrderManager orders;
        [SerializeField] private GameManager game;
        [SerializeField] private ReputationConfig config;
        [SerializeField] private DailyEventEffects events;

        public ReputationConfig Config => config;
        /// <summary>Live progress for saving. Change it only through this class.</summary>
        public ReputationData Data { get; private set; } = new ReputationData();
        public int Points => Data.points;
        /// <summary>Counts from 1.</summary>
        public int Level => config.GetLevelNumber(Data.points);
        public ReputationLevelData LevelData => config.GetLevel(Level);
        /// <summary>Null at the highest level.</summary>
        public ReputationLevelData NextLevelData => config.GetLevel(Level + 1);
        public int HighestLevel => Data.highestLevel;

        /// <summary>Points as a share of what the next level needs, 1 at the highest level.</summary>
        public float LevelProgress
        {
            get
            {
                ReputationLevelData next = NextLevelData;
                return next == null || next.requiredPoints <= 0 ? 1f : Mathf.Clamp01(Points / (float)next.requiredPoints);
            }
        }

        /// <summary>Sum of the latest changes. Negative while the stall is getting a bad name.</summary>
        public int RecentTrend
        {
            get
            {
                int sum = 0;
                for (int i = Mathf.Max(0, Data.history.Count - TrendLength); i < Data.history.Count; i++) sum += Data.history[i].change;
                return sum;
            }
        }

        /// <summary>Raised once per counted order, also when the points stayed the same, and once per reward.</summary>
        public event Action<ReputationChange> ReputationChanged;
        /// <summary>The current level went up or down.</summary>
        public event Action<ReputationChange> LevelChanged;
        /// <summary>A level was reached for the first time. Raised for each one when several are skipped.</summary>
        public event Action<int, ReputationLevelData> MilestoneReached;
        /// <summary>Anything changed, including loading and starting over. For displays.</summary>
        public event Action Changed;

        private void OnEnable()
        {
            orders.OrderCompleted += HandleOrderCompleted;
            orders.OrderCancelled += HandleOrderCancelled;
            game.NewGameStarted += HandleNewGameStarted;
        }

        private void OnDisable()
        {
            orders.OrderCompleted -= HandleOrderCompleted;
            orders.OrderCancelled -= HandleOrderCancelled;
            game.NewGameStarted -= HandleNewGameStarted;
        }

        /// <summary>Continues with saved progress. Missing or damaged values fall back to safe ones.</summary>
        public void Restore(ReputationData saved)
        {
            Data = saved ?? new ReputationData();
            Data.points = Mathf.Max(0, Data.points);
            Data.lifetimeEarned = Mathf.Max(Data.points, Data.lifetimeEarned);
            Data.lastOrderId = Mathf.Max(0, Data.lastOrderId);
            Data.highestLevel = Mathf.Clamp(Mathf.Max(Level, Data.highestLevel), 1, config.MaxLevel);
            Data.claimedLevels ??= new List<int>();
            Data.history ??= new List<ReputationRecord>();
            Changed?.Invoke();
        }

        /// <summary>Counts a finished order. Returns false when it was counted before.</summary>
        public bool RegisterOrder(OrderData order, QualityEvaluationResult result)
        {
            if (order == null || result == null) return false;
            int change = config.GetChange(result, order.Customer.ReputationInfluence);
            int bonus = events.GetReputationBonus(order, result.score, change);
            return Apply(order, ReputationReason.OrderServed, change + bonus, bonus);
        }

        /// <summary>Adds points that were not earned by an order. The caller makes sure it happens once.</summary>
        public void AddReward(int points)
        {
            if (points > 0) Change(null, ReputationReason.MissionReward, points);
        }

        /// <summary>The change an order caused, or null when it is unknown.</summary>
        public int? GetChange(int orderId)
        {
            ReputationRecord record = Data.history.FindLast(item => item.orderId == orderId);
            return record?.change;
        }

        /// <summary>The part of <see cref="GetChange"/> that came from an event.</summary>
        public int GetEventBonus(int orderId) => Data.history.FindLast(item => item.orderId == orderId)?.eventBonus ?? 0;

        /// <summary>Marks a reward as handed out. Returns true only the first time and only for a reached level.</summary>
        public bool TryClaim(int level)
        {
            if (level < 1 || level > Data.highestLevel || Data.claimedLevels.Contains(level)) return false;
            Data.claimedLevels.Add(level);
            return true;
        }

        private bool Apply(OrderData order, ReputationReason reason, int amount, int eventBonus = 0)
        {
            if (order.Id <= Data.lastOrderId) return false;
            Data.lastOrderId = order.Id;
            Change(order, reason, amount, eventBonus);
            return true;
        }

        private void Change(OrderData order, ReputationReason reason, int amount, int eventBonus = 0)
        {
            int oldPoints = Points;
            int oldLevel = Level;
            Data.points = Mathf.Max(0, oldPoints + amount);
            var change = new ReputationChange(order, reason, oldPoints, Points, oldLevel, Level);
            Data.lifetimeEarned += Mathf.Max(0, change.Amount);
            Data.history.Add(new ReputationRecord
            {
                orderId = order?.Id ?? 0, reason = reason, change = change.Amount, eventBonus = eventBonus, points = Points
            });
            if (Data.history.Count > HistoryLimit) Data.history.RemoveAt(0);
            int oldHighest = Data.highestLevel;
            Data.highestLevel = Mathf.Max(oldHighest, change.NewLevel);

            ReputationChanged?.Invoke(change);
            if (change.NewLevel != change.OldLevel) LevelChanged?.Invoke(change);
            for (int level = oldHighest + 1; level <= change.NewLevel; level++) MilestoneReached?.Invoke(level, config.GetLevel(level));
            Changed?.Invoke();
        }

        private void HandleOrderCompleted(OrderData order, QualityEvaluationResult result) => RegisterOrder(order, result);

        private void HandleOrderCancelled(OrderData order) => Apply(order, ReputationReason.OrderCancelled, config.CancelledChange);

        private void HandleNewGameStarted() => Restore(null);
    }
}
