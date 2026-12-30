using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Hands out the reward of every level once, without the player asking for it, and knows what the
    /// reached levels have unlocked. Losing points later takes nothing away again.
    /// </summary>
    public class ReputationRewardManager : MonoBehaviour
    {
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private DailyReportManager accounts;

        /// <summary>The reward of a level was handed out, with the level number.</summary>
        public event Action<int, ReputationLevelData> RewardClaimed;
        /// <summary>For recipes, special orders, decorations and other systems to come.</summary>
        public event Action<ReputationUnlock> ContentUnlocked;

        private void OnEnable() => reputation.MilestoneReached += HandleMilestoneReached;

        private void OnDisable() => reputation.MilestoneReached -= HandleMilestoneReached;

        public bool IsClaimed(int level) => level <= 1 || reputation.Data.claimedLevels.Contains(level);

        /// <summary>Whether a reached level has unlocked this ID.</summary>
        public bool IsUnlocked(string unlockId)
        {
            for (int level = 1; level <= reputation.HighestLevel; level++)
            {
                foreach (ReputationUnlock unlock in reputation.Config.GetLevel(level).unlocks)
                {
                    if (unlock.id == unlockId) return true;
                }
            }
            return false;
        }

        /// <summary>Whether this customer only comes with a level that was never reached. False for everybody else.</summary>
        public bool IsStillAway(CustomerData customer)
        {
            for (int level = reputation.HighestLevel + 1; reputation.Config.GetLevel(level) != null; level++)
            {
                foreach (ReputationUnlock unlock in reputation.Config.GetLevel(level).unlocks)
                {
                    if (unlock.type == ReputationUnlockType.Customer && unlock.customer == customer) return true;
                }
            }
            return false;
        }

        private void HandleMilestoneReached(int reached, ReputationLevelData data)
        {
            if (!reputation.TryClaim(reached)) return;
            // Booked as a gift: it raises the balance but is not profit of the day.
            if (data.moneyReward > 0) accounts.ReceiveGift(data.moneyReward);
            RewardClaimed?.Invoke(reached, data);
            foreach (ReputationUnlock unlock in data.unlocks) ContentUnlocked?.Invoke(unlock);
        }
    }
}
