using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// The stall's cash book. Every amount that enters or leaves the balance goes through here, so the
    /// report and the balance cannot drift apart.
    /// </summary>
    public class DailyReportManager : MonoBehaviour
    {
        [SerializeField] private MoneyManager money;

        public DailyReport Today { get; private set; } = new DailyReport();

        public event Action Changed;

        public void BeginDay(int day) => Restore(new DailyReport { day = day });

        public void Restore(DailyReport report)
        {
            Today = report ?? new DailyReport();
            Changed?.Invoke();
        }

        public void RecordSale(OrderReward reward, int score)
        {
            Today.customersServed++;
            Today.sandwichesSold++;
            Today.revenue += reward.Total;
            Today.qualityBonuses += reward.Bonus;
            Today.ratedOrders++;
            Today.scoreTotal += score;
            money.Add(reward.Total);
            Changed?.Invoke();
        }

        public bool TryPayIngredients(int amount)
        {
            if (!money.TrySpend(amount)) return false;
            Today.ingredientExpenses += amount;
            Changed?.Invoke();
            return true;
        }

        public bool TryPayUpgrade(int amount)
        {
            if (!money.TrySpend(amount)) return false;
            Today.upgradeExpenses += amount;
            Changed?.Invoke();
            return true;
        }

        /// <summary>The fee never pushes the player below zero.</summary>
        public void PayStallFee(int fee)
        {
            int paid = Mathf.Clamp(fee, 0, money.Balance);
            money.TrySpend(paid);
            Today.stallFee += paid;
            Changed?.Invoke();
        }

        public void ReceiveGift(int amount)
        {
            money.Add(amount);
            Today.gifts += amount;
            Changed?.Invoke();
        }
    }
}
