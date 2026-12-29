using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Hands out rewards through the systems that own the money, the reputation and the stock.</summary>
    public class MissionRewardManager : MonoBehaviour
    {
        [SerializeField] private DailyReportManager accounts;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private InventoryManager inventory;

        /// <summary>
        /// Gives every part of the reward. The caller makes sure that this happens once. Each part is
        /// booked before anyone hears about it, so a listener that fails cannot cost the player the rest.
        /// </summary>
        public void Grant(MissionReward reward)
        {
            // A gift raises the balance and shows up in the report, but is not profit of the day.
            if (reward.money > 0) Give(() => accounts.ReceiveGift(reward.money));
            foreach (IngredientReward item in reward.ingredients)
            {
                if (item.ingredient != null && item.amount > 0) Give(() => inventory.Add(item.ingredient, item.amount));
            }
            // Last, because it may unlock levels and recipes, which open their own messages.
            if (reward.reputation > 0) Give(() => reputation.AddReward(reward.reputation));
        }

        private void Give(Action part)
        {
            try
            {
                part();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }
    }
}
