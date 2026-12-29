using System;
using System.Collections;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Brings a customer to the counter for each order and lets them react to the result.</summary>
    public class CustomerManager : MonoBehaviour
    {
        [SerializeField] private OrderManager orders;
        [SerializeField] private CustomerController customer;

        /// <summary>Raised when a customer is happy with the sandwich. For reputation and regular customers.</summary>
        public event Action<CustomerData, QualityEvaluationResult> CustomerSatisfied;

        private void OnEnable() => orders.OrderStarted += HandleOrderStarted;

        private void OnDisable() => orders.OrderStarted -= HandleOrderStarted;

        public IEnumerator PlayReactionRoutine(OrderData order, QualityEvaluationResult result, float duration)
        {
            if (result.IsSatisfied) CustomerSatisfied?.Invoke(order.Customer, result);
            return customer.PlayReactionRoutine(result.mood, duration);
        }

        public IEnumerator PlayLeaveRoutine() => customer.PlayLeaveRoutine();

        private void HandleOrderStarted(OrderData order) => customer.Enter(order.Customer);
    }
}
