using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Owns the player's balance, in VND.</summary>
    public class MoneyManager : MonoBehaviour
    {
        public int Balance { get; private set; }

        public event Action<int> BalanceChanged;

        /// <summary>Replaces the balance, for a new game or a loaded one.</summary>
        public void Restore(int balance) => SetBalance(Mathf.Max(0, balance));

        public void Add(int amount)
        {
            if (amount > 0) SetBalance(Balance + amount);
        }

        public bool CanAfford(int amount) => amount >= 0 && Balance >= amount;

        /// <summary>Takes the amount, or nothing at all when there is not enough money.</summary>
        public bool TrySpend(int amount)
        {
            if (!CanAfford(amount)) return false;
            if (amount > 0) SetBalance(Balance - amount);
            return true;
        }

        private void SetBalance(int value)
        {
            Balance = value;
            BalanceChanged?.Invoke(Balance);
        }
    }
}
