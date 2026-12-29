using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>The result of the day, shown after the last customer.</summary>
    public class DailyReportUI : MonoBehaviour
    {
        private static readonly Color ProfitColor = new Color32(0x3E, 0x8E, 0x41, 0xFF);
        private static readonly Color LossColor = new Color32(0xC6, 0x2F, 0x2A, 0xFF);

        [SerializeField] private GameManager game;
        [SerializeField] private DailyReportManager accounts;
        [SerializeField] private MoneyManager money;
        [SerializeField] private InventoryManager inventory;
        [SerializeField] private IngredientShopManager shop;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text labelsText;
        [SerializeField] private TMP_Text valuesText;
        [SerializeField] private TMP_Text profitText;
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private TMP_Text inventoryText;
        [SerializeField] private TMP_Text lowStockText;
        [SerializeField] private Button nextDayButton;
        [SerializeField] private Button upgradesButton;
        [SerializeField] private UpgradeScreenUI upgrades;

        private void Awake() => root.SetActive(false);

        private void OnEnable()
        {
            game.PhaseChanged += HandlePhaseChanged;
            accounts.Changed += Refresh;
            nextDayButton.onClick.AddListener(game.StartNextDay);
            upgradesButton.onClick.AddListener(upgrades.Open);
        }

        private void OnDisable()
        {
            game.PhaseChanged -= HandlePhaseChanged;
            accounts.Changed -= Refresh;
            nextDayButton.onClick.RemoveListener(game.StartNextDay);
            upgradesButton.onClick.RemoveListener(upgrades.Open);
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            root.SetActive(phase == GamePhase.Report);
            if (phase != GamePhase.Report) return;
            Refresh();
            StartCoroutine(UITween.Pop(window, 0.8f, 0.25f));
        }

        private void Refresh()
        {
            if (!root.activeSelf) return;

            DailyReport report = accounts.Today;
            titleText.text = $"Kết quả ngày {report.day}";
            var labels = new StringBuilder();
            var values = new StringBuilder();
            void Row(string label, string value)
            {
                if (labels.Length > 0)
                {
                    labels.Append('\n');
                    values.Append('\n');
                }
                labels.Append(label);
                values.Append(value);
            }
            Row("Khách đã phục vụ", report.customersServed.ToString());
            Row("Bánh mì đã bán", report.sandwichesSold.ToString());
            if (report.ratedOrders > 0) Row("Điểm chất lượng trung bình", $"{report.AverageScore}/100");
            Row("Doanh thu", MoneyFormat.Signed(report.revenue));
            if (report.qualityBonuses > 0) Row("Trong đó tiền thưởng", MoneyFormat.Signed(report.qualityBonuses));
            Row("Mua nguyên liệu", MoneyFormat.Signed(-report.ingredientExpenses));
            Row("Phí chỗ bán", MoneyFormat.Signed(-report.stallFee));
            if (report.upgradeExpenses > 0) Row("Nâng cấp", MoneyFormat.Signed(-report.upgradeExpenses));
            if (report.gifts > 0) Row("Tiền được tặng (không tính lãi)", MoneyFormat.Signed(report.gifts));
            labelsText.text = labels.ToString();
            valuesText.text = values.ToString();

            profitText.text = MoneyFormat.Signed(report.NetProfit);
            profitText.color = report.NetProfit >= 0 ? ProfitColor : LossColor;
            balanceText.text = MoneyFormat.Vnd(money.Balance);
            ShowInventory();
        }

        private void ShowInventory()
        {
            var stock = new StringBuilder();
            var low = new StringBuilder();
            void Append(StringBuilder text, string item)
            {
                if (text.Length > 0) text.Append(", ");
                // Keeps a name and its number on one line.
                text.Append(item.Replace(' ', '\u00A0'));
            }
            foreach (IngredientData ingredient in shop.Ingredients)
            {
                int quantity = inventory.GetQuantity(ingredient);
                if (quantity > 0) Append(stock, $"{ingredient.DisplayName} {quantity}");
                if (inventory.IsLow(ingredient)) Append(low, ingredient.DisplayName);
                IngredientData prepared = ingredient.PreparedForm;
                int pieces = inventory.GetQuantity(prepared);
                if (pieces > 0) Append(stock, $"{prepared.DisplayName} {pieces}");
            }
            inventoryText.text = stock.Length > 0 ? stock.ToString() : "Không còn gì";
            lowStockText.text = low.Length > 0 ? $"Sắp hết: {low}" : "Nguyên liệu vẫn còn đủ";
        }
    }
}
