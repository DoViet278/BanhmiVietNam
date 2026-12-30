using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>One ingredient in the shop: price, stock, quantity selector and cost.</summary>
    public class ShopItemUI : MonoBehaviour
    {
        private static readonly Color NormalColor = new Color32(0x3E, 0x8E, 0x41, 0xFF);
        private static readonly Color LowColor = new Color32(0xC6, 0x2F, 0x2A, 0xFF);
        private static readonly Color PriceColor = new Color32(0xE8, 0x75, 0x2A, 0xFF);

        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private TMP_Text ownedText;
        [SerializeField] private TMP_Text quantityText;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private Button minusButton;
        [SerializeField] private HoldRepeatButton minus;
        [SerializeField] private HoldRepeatButton plus;

        public IngredientData Ingredient { get; private set; }
        public RectTransform PlusButton => (RectTransform)plus.transform;

        /// <summary>Ingredient and +1 or -1.</summary>
        public event Action<IngredientData, int> QuantityChangeRequested;

        private void Awake()
        {
            minus.Fired += HandleMinus;
            plus.Fired += HandlePlus;
        }

        private void OnDestroy()
        {
            minus.Fired -= HandleMinus;
            plus.Fired -= HandlePlus;
        }

        public void Setup(IngredientData ingredient)
        {
            Ingredient = ingredient;
            name = $"ShopItem_{ingredient.Id}";
            iconImage.sprite = ingredient.Icon;
            nameText.text = ingredient.DisplayName;
        }

        /// <param name="price">What one piece costs today. The normal price is shown next to a changed one.</param>
        public void Show(int owned, int capacity, bool low, int quantity, int price)
        {
            int normal = Ingredient.PurchasePrice;
            priceText.text = price == normal ? $"{MoneyFormat.Vnd(price)}/phần" : $"<s>{MoneyFormat.Vnd(normal)}</s> {MoneyFormat.Vnd(price)}/phần";
            priceText.color = price == normal ? PriceColor : price < normal ? NormalColor : LowColor;
            ownedText.text = $"Trong kho: {owned}/{capacity}";
            ownedText.color = low ? LowColor : NormalColor;
            quantityText.text = quantity.ToString();
            costText.text = MoneyFormat.Vnd(price * quantity);
            costText.alpha = quantity > 0 ? 1f : 0.4f;
            minusButton.interactable = quantity > 0;
        }

        private void HandleMinus() => QuantityChangeRequested?.Invoke(Ingredient, -1);

        private void HandlePlus() => QuantityChangeRequested?.Invoke(Ingredient, 1);
    }
}
