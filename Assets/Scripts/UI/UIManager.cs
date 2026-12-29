using UnityEngine;

namespace BanhMi
{
    /// <summary>Turns game events into messages for the player.</summary>
    public class UIManager : MonoBehaviour
    {
        [SerializeField] private OrderManager orders;
        [SerializeField] private CookingManager cooking;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private ToastUI toast;

        private void OnEnable()
        {
            cooking.ActionRejected += HandleActionRejected;
            cooking.SandwichReset += HandleSandwichReset;
            orders.OrderCompleted += HandleOrderCompleted;
            interaction.HintRequested += toast.ShowInfo;
        }

        private void OnDisable()
        {
            cooking.ActionRejected -= HandleActionRejected;
            cooking.SandwichReset -= HandleSandwichReset;
            orders.OrderCompleted -= HandleOrderCompleted;
            interaction.HintRequested -= toast.ShowInfo;
        }

        private void HandleSandwichReset() => toast.ShowSuccess("Đã làm lại, nguyên liệu được trả về kho");

        private void HandleOrderCompleted(OrderData order, QualityEvaluationResult result)
        {
            string payment = "+" + MoneyFormat.Vnd(result.reward.Total);
            if (result.reward.basePayment >= result.reward.price) toast.ShowSuccess($"Giao bánh thành công! {payment}");
            else toast.ShowInfo($"Chưa đúng yêu cầu: khách trả {payment}/{MoneyFormat.Vnd(result.reward.price)}");
        }

        private void HandleActionRejected(CookingResult reason, IngredientData ingredient)
        {
            string message = GetMessage(reason, ingredient != null ? ingredient.InlineName : "nguyên liệu");
            if (message != null) toast.ShowWarning(message);
        }

        private static string GetMessage(CookingResult reason, string ingredientName)
        {
            switch (reason)
            {
                case CookingResult.OutOfStock: return $"Hết {ingredientName} rồi! Mua thêm ở cửa hàng nhé";
                case CookingResult.BreadRequired: return "Đặt bánh mì vào trước đã";
                case CookingResult.BreadInUse: return "Lấy hết nhân ra trước đã";
                case CookingResult.PortionLimitReached: return $"Đủ {ingredientName} rồi!";
                case CookingResult.NoFillings: return "Thêm nhân bánh trước đã";
                default: return null;
            }
        }
    }
}
