using System.Collections;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Measures how long the customer waits. Time stands still while a window or dialogue is open.</summary>
    public class OrderTimer : MonoBehaviour
    {
        [SerializeField] private OrderManager orders;
        [SerializeField] private CookingManager cooking;
        [SerializeField] private CookingInteractionManager interaction;

        private Coroutine routine;

        private void OnEnable() => orders.OrderStarted += HandleOrderStarted;

        private void OnDisable() => orders.OrderStarted -= HandleOrderStarted;

        private void HandleOrderStarted(OrderData order)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Measure(order));
        }

        private IEnumerator Measure(OrderData order)
        {
            yield return null;
            while (orders.CurrentOrder == order && order.Evaluation == null)
            {
                if (!interaction.IsPaused && !cooking.IsLocked) order.AddPreparationTime(Time.deltaTime);
                yield return null;
            }
            routine = null;
        }
    }
}
