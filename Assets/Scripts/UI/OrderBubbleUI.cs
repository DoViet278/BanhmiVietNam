using TMPro;
using UnityEngine;

namespace BanhMi
{
    /// <summary>The customer's speech bubble: request while waiting, an opinion once served.</summary>
    public class OrderBubbleUI : MonoBehaviour
    {
        [SerializeField] private OrderManager orders;
        [SerializeField] private ReputationEffects reputation;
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
            string remark = reputation.GetRemark(order);
            string line = string.IsNullOrEmpty(remark) ? order.Recipe.OrderLine : remark + " " + order.Recipe.OrderLine;
            Show(order.Customer.DisplayName, line, order.BuildIngredientSummary());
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
