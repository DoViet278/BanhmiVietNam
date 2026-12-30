using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// Shop window. It opens by itself while the stall is being prepared and can be opened from the
    /// top bar to restock during the day.
    /// </summary>
    public class IngredientShopUI : MonoBehaviour
    {
        private static readonly Color AffordableColor = new Color32(0x5B, 0x2D, 0x18, 0xFF);
        private static readonly Color TooExpensiveColor = new Color32(0xC6, 0x2F, 0x2A, 0xFF);

        [Header("Systems")]
        [SerializeField] private GameManager game;
        [SerializeField] private IngredientShopManager shop;
        [SerializeField] private MoneyManager money;
        [SerializeField] private InventoryManager inventory;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private IngredientCatalog catalog;
        [SerializeField] private BusinessProgressionManager progression;
        [SerializeField] private ShopUpgradeManager shopUpgrades;

        [Header("Window")]
        [SerializeField] private GameObject root;
        [SerializeField] private Button shopButton;
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private RectTransform itemContainer;
        [SerializeField] private ShopItemUI itemPrefab;
        [SerializeField] private ToastUI toast;
        [SerializeField] private ConfirmDialogUI confirm;

        [Header("Cart")]
        [SerializeField] private TMP_Text cartCountText;
        [SerializeField] private TMP_Text totalText;
        [SerializeField] private TMP_Text remainingText;
        [SerializeField] private Button listButton;
        [SerializeField] private Button clearButton;
        [SerializeField] private Button upgradesButton;
        [SerializeField] private UpgradeScreenUI upgrades;
        [SerializeField] private Button buyButton;
        [SerializeField] private Button leaveButton;
        [SerializeField] private TMP_Text leaveLabel;

        private readonly List<ShopItemUI> items = new List<ShopItemUI>();

        public bool IsOpen => root.activeSelf;
        public RectTransform ListButton => (RectTransform)listButton.transform;
        public RectTransform BuyButton => (RectTransform)buyButton.transform;
        public RectTransform LeaveButton => (RectTransform)leaveButton.transform;

        private void Awake()
        {
            root.SetActive(false);
            foreach (IngredientData ingredient in catalog.Ingredients)
            {
                ShopItemUI item = Instantiate(itemPrefab, itemContainer);
                item.Setup(ingredient);
                item.QuantityChangeRequested += HandleQuantityChange;
                items.Add(item);
            }
        }

        private void OnEnable()
        {
            game.PhaseChanged += HandlePhaseChanged;
            shop.Cart.Changed += Refresh;
            progression.Changed += Refresh;
            shopUpgrades.Changed += Refresh;
            money.BalanceChanged += HandleBalanceChanged;
            inventory.QuantityChanged += HandleQuantityChanged;
            shopButton.onClick.AddListener(Open);
            listButton.onClick.AddListener(HandleList);
            clearButton.onClick.AddListener(shop.Cart.Clear);
            upgradesButton.onClick.AddListener(upgrades.Open);
            buyButton.onClick.AddListener(HandleBuy);
            leaveButton.onClick.AddListener(HandleLeave);
        }

        private void OnDisable()
        {
            game.PhaseChanged -= HandlePhaseChanged;
            shop.Cart.Changed -= Refresh;
            progression.Changed -= Refresh;
            shopUpgrades.Changed -= Refresh;
            money.BalanceChanged -= HandleBalanceChanged;
            inventory.QuantityChanged -= HandleQuantityChanged;
            shopButton.onClick.RemoveListener(Open);
            listButton.onClick.RemoveListener(HandleList);
            clearButton.onClick.RemoveListener(shop.Cart.Clear);
            upgradesButton.onClick.RemoveListener(upgrades.Open);
            buyButton.onClick.RemoveListener(HandleBuy);
            leaveButton.onClick.RemoveListener(HandleLeave);
        }

        public RectTransform GetPlusButton(IngredientData ingredient)
        {
            ShopItemUI item = items.FirstOrDefault(entry => entry.Ingredient == ingredient);
            return item != null ? item.PlusButton : null;
        }

        private void Open()
        {
            interaction.SetPaused(this, true);
            root.SetActive(true);
            leaveLabel.text = game.Phase == GamePhase.Preparing ? "Mở quầy" : "Về quầy";
            Refresh();
        }

        private void Close()
        {
            shop.Cart.Clear();
            root.SetActive(false);
            interaction.SetPaused(this, false);
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Preparing) Open();
            else Close();
        }

        private void HandleQuantityChange(IngredientData ingredient, int amount)
        {
            int before = shop.Cart.GetQuantity(ingredient);
            shop.Cart.Add(ingredient, amount);
            if (amount > 0 && shop.Cart.GetQuantity(ingredient) == before && before >= shop.GetFreeSpace(ingredient))
            {
                toast.ShowWarning($"Kho chỉ chứa được {shop.StorageCapacity} phần mỗi loại");
            }
        }

        private void HandleList()
        {
            ShoppingListResult result = shop.AddShoppingList(game.RemainingCustomers);
            if (result == ShoppingListResult.NotEnoughMoney) toast.ShowWarning("Không đủ tiền mua cho tất cả khách hôm nay");
            else if (result == ShoppingListResult.StorageFull) toast.ShowWarning("Kho không đủ chỗ cho cả ngày, nhớ mua thêm giữa buổi");
            else if (shop.Cart.IsEmpty) toast.ShowSuccess("Hôm nay đã đủ nguyên liệu rồi");
            else toast.ShowInfo("Đã thêm đủ nguyên liệu cho hôm nay");
        }

        private void HandleBuy()
        {
            if (shop.Cart.IsEmpty)
            {
                toast.ShowInfo("Giỏ hàng đang trống");
                return;
            }
            if (shop.MissingMoney > 0)
            {
                ShowNotEnoughMoney();
                return;
            }
            string list = string.Join(", ", shop.Cart.Items.Select(item => 
                $"{item.Key.DisplayName.Replace(' ', '\u00A0')}\u00A0x{item.Value}"));
            confirm.Show("Mua nguyên liệu?",
                $"{list}\n\nTổng cộng: {MoneyFormat.Vnd(shop.Cart.Total)}\nTiền còn lại: {MoneyFormat.Vnd(money.Balance - shop.Cart.Total)}",
                "Mua", ConfirmPurchase);
        }

        private void ConfirmPurchase()
        {
            int total = shop.Cart.Total;
            switch (shop.Purchase())
            {
                case PurchaseResult.Success:
                    toast.ShowSuccess($"Đã mua! -{MoneyFormat.Vnd(total)}");
                    break;
                case PurchaseResult.NotEnoughMoney:
                    ShowNotEnoughMoney();
                    break;
            }
        }

        private void ShowNotEnoughMoney()
        {
            toast.ShowWarning($"Không đủ tiền! Bạn còn thiếu {MoneyFormat.Vnd(shop.MissingMoney)}");
            StartCoroutine(UITween.Shake(totalText.transform));
        }

        private void HandleLeave()
        {
            if (shop.Cart.IsEmpty) Leave();
            else confirm.Show("Rời cửa hàng?", "Các món trong giỏ chưa được thanh toán.", "Rời đi", Leave);
        }

        private void Leave()
        {
            if (game.Phase == GamePhase.Open) Close();
            else if (!game.OpenForBusiness()) toast.ShowWarning("Hãy mua bánh mì và nhân bánh trước");
        }

        private void HandleBalanceChanged(int balance) => Refresh();

        private void HandleQuantityChanged(IngredientData ingredient, int quantity) => Refresh();

        private void Refresh()
        {
            if (!IsOpen) return;

            foreach (ShopItemUI item in items)
            {
                item.gameObject.SetActive(progression.IsUnlocked(item.Ingredient));
                item.Show(inventory.GetQuantity(item.Ingredient), shop.StorageCapacity, inventory.IsLow(item.Ingredient),
                    shop.Cart.GetQuantity(item.Ingredient), shop.GetPrice(item.Ingredient));
            }
            balanceText.text = MoneyFormat.Vnd(money.Balance);
            cartCountText.text = $"Giỏ hàng: {shop.Cart.ItemCount} món";
            totalText.text = $"Tổng: {MoneyFormat.Vnd(shop.Cart.Total)}";
            bool affordable = shop.MissingMoney == 0;
            totalText.color = affordable ? AffordableColor : TooExpensiveColor;
            remainingText.color = totalText.color;
            remainingText.text = affordable
                ? $"Còn lại: {MoneyFormat.Vnd(money.Balance - shop.Cart.Total)}"
                : $"Còn thiếu: {MoneyFormat.Vnd(shop.MissingMoney)}";
            clearButton.interactable = !shop.Cart.IsEmpty;
        }
    }
}
