using TMPro;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Shows on the shop button how many ingredients are running low.</summary>
    public class LowStockBadgeUI : MonoBehaviour
    {
        [SerializeField] private IngredientShopManager shop;
        [SerializeField] private InventoryManager inventory;
        [SerializeField] private GameObject badge;
        [SerializeField] private TMP_Text countText;

        private void OnEnable()
        {
            inventory.QuantityChanged += HandleQuantityChanged;
            Refresh();
        }

        private void OnDisable() => inventory.QuantityChanged -= HandleQuantityChanged;

        private void HandleQuantityChanged(IngredientData ingredient, int quantity) => Refresh();

        private void Refresh()
        {
            int low = 0;
            foreach (IngredientData ingredient in shop.Ingredients)
            {
                if (inventory.IsLow(ingredient)) low++;
            }
            badge.SetActive(low > 0);
            countText.text = low.ToString();
        }
    }
}
