using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Tracks the current day and how many of its customers have been served.</summary>
    public class GameProgress : MonoBehaviour
    {
        public int CurrentDay { get; private set; } = 1;
        /// <summary>Served today.</summary>
        public int CustomersServed { get; private set; }

        public event Action ProgressChanged;

        public void Restore(int day, int customersServed)
        {
            CurrentDay = Mathf.Max(1, day);
            CustomersServed = Mathf.Max(0, customersServed);
            ProgressChanged?.Invoke();
        }

        public void RegisterCustomerServed() => Restore(CurrentDay, CustomersServed + 1);

        public void AdvanceDay() => Restore(CurrentDay + 1, 0);
    }
}
