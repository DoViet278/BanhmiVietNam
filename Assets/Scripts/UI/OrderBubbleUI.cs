using TMPro;
using UnityEngine;

namespace BanhMi
{
    /// <summary>The customer's speech bubble: request while waiting, an opinion once served.</summary>
    public class OrderBubbleUI : MonoBehaviour
    {
        [SerializeField] private OrderManager orders;
        [SerializeField] private ReputationEffects reputation;
        [SerializeField] private RegularCustomerManager regulars;
        [SerializeField] private RectTransform bubble;
        [SerializeField] private TMP_Text customerNameText;
        [SerializeField] private TMP_Text orderLineText;
        [SerializeField] private TMP_Text ingredientsText;

        private Coroutine popRoutine;

        private void OnEnable()
        {
            orders.OrderStarted += HandleOrderStarted;
            orders.OrderCompleted += HandleOrderCompleted;
        }

        private void OnDisable()
        {
            orders.OrderStarted -= HandleOrderStarted;
            orders.OrderCompleted -= HandleOrderCompleted;
        }

        private void HandleOrderStarted(OrderData order)
        {
            // Acquaintances talk about their own experience, the others about what they have heard.
            string line = regulars.GetOrderLine(order);
            if (line == null)
            {
                string remark = reputation.GetRemark(order);
                line = string.IsNullOrEmpty(remark) ? order.Recipe.OrderLine : remark + " " + order.Recipe.OrderLine;
            }
            int level = regulars.GetLevel(order.Customer);
            string customer = level > 1 ? $"{order.Customer.DisplayName} · {regulars.GetLevelData(order.Customer).displayName}" : order.Customer.DisplayName;
            Show(customer, line, order.BuildIngredientSummary());
        }

        private void HandleOrderCompleted(OrderData order, QualityEvaluationResult result)
        {
            Show(order.Customer.DisplayName, result.customerComment, string.Empty);
        }

        private void Show(string customerName, string line, string ingredients)
        {
            customerNameText.text = customerName;
            orderLineText.text = line;
            ingredientsText.text = ingredients;
            ingredientsText.gameObject.SetActive(!string.IsNullOrEmpty(ingredients));

            if (popRoutine != null) StopCoroutine(popRoutine);
            popRoutine = StartCoroutine(UITween.Pop(bubble, 0.6f, 0.28f));
        }
    }
}
