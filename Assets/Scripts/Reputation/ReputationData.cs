using System;
using System.Collections.Generic;

namespace BanhMi
{
    /// <summary>Why the reputation changed. Stored in save files, so only append.</summary>
    public enum ReputationReason
    {
        OrderServed,
        OrderCancelled,
        MissionReward
    }

    [Serializable]
    public class ReputationRecord
    {
        /// <summary>0 when the change did not come from an order.</summary>
        public int orderId;
        public ReputationReason reason;
        public int change;
        /// <summary>The part of the change that an event has added.</summary>
        public int eventBonus;
        public int points;
    }

    /// <summary>
    /// The player's reputation, written to the save file as it is. The current level is missing on
    /// purpose: it always follows from the points, so the two can never disagree.
    /// </summary>
    [Serializable]
    public class ReputationData
    {
        public int points;
        /// <summary>Everything ever gained, without the losses.</summary>
        public int lifetimeEarned;
        public int highestLevel = 1;
        /// <summary>Levels whose reward was handed out.</summary>
        public List<int> claimedLevels = new List<int>();
        /// <summary>Order numbers only count up, so anything up to this one was already counted.</summary>
        public int lastOrderId;
        /// <summary>The latest changes, oldest first.</summary>
        public List<ReputationRecord> history = new List<ReputationRecord>();
    }

    /// <summary>One change with everything a listener may want to know. Levels count from 1.</summary>
    public readonly struct ReputationChange
    {
        /// <summary>Null when the change did not come from an order.</summary>
        public readonly OrderData Order;
        public readonly ReputationReason Reason;
        public readonly int OldPoints;
        public readonly int NewPoints;
        public readonly int OldLevel;
        public readonly int NewLevel;

        /// <summary>What really changed. Points never fall below zero.</summary>
        public int Amount => NewPoints - OldPoints;

        public ReputationChange(OrderData order, ReputationReason reason, int oldPoints, int newPoints, int oldLevel, int newLevel)
        {
            Order = order;
            Reason = reason;
            OldPoints = oldPoints;
            NewPoints = newPoints;
            OldLevel = oldLevel;
            NewLevel = newLevel;
        }
    }
}
