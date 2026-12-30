using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Sells ingredients. This is the only place where ingredients cost money: selling a sandwich
    /// never charges for them again.
    /// </summary>
    public class IngredientShopManager : MonoBehaviour
    {
        [SerializeField] private IngredientCatalog catalog;
        [SerializeField] private MoneyManager money;
        [SerializeField] private DailyReportManager accounts;
        [SerializeField] private InventoryManager inventory;
        [SerializeField] private OrderManager orders;
        [SerializeField] private CookingManager cooking;
        [SerializeField] private BusinessProgressionManager progression;
        [SerializeField] private ShopUpgradeManager upgrades;
        [SerializeField, Tooltip("Changes prices for a while.")] private DailyEventEffects events;

        public ShoppingCart Cart { get; } = new ShoppingCart();
        /// <summary>What is for sale now.</summary>
        public IReadOnlyList<IngredientData> Ingredients => progression.UnlockedIngredients;

        /// <summary>Raised after a successful purchase with the amount paid.</summary>
        public event Action<int> Purchased;

        /// <summary>
        /// Pieces of each ingredient that can be kept. The limit is per ingredient, so a full storage never
        /// blocks the one thing that is missing. It only limits buying: nothing is ever thrown away.
        /// </summary>
        public int StorageCapacity => upgrades.GetWholeStat(ShopStat.StorageCapacity);

        private void Awake()
        {
            Cart.SpaceFor = GetFreeSpace;
            Cart.PriceOf = GetPrice;
        }

        private void OnEnable() => events.Changed += Cart.Refresh;

        private void OnDisable() => events.Changed -= Cart.Refresh;

        /// <summary>What one piece costs today. Everything that is shown, checked and paid uses this price.</summary>
        public int GetPrice(IngredientData ingredient) => events.GetPrice(ingredient);

        public int GetFreeSpace(IngredientData ingredient) => Mathf.Max(0, StorageCapacity - inventory.GetQuantity(ingredient));

        /// <summary>Money still missing to pay for the cart, or zero.</summary>
        public int MissingMoney => Mathf.Max(0, Cart.Total - money.Balance);

        /// <summary>Pays for the cart and moves it into the inventory. Changes nothing unless it succeeds.</summary>
        public PurchaseResult Purchase()
        {
            if (Cart.IsEmpty) return PurchaseResult.CartEmpty;

            int total = Cart.Total;
            if (!accounts.TryPayIngredients(total)) return PurchaseResult.NotEnoughMoney;

            foreach (KeyValuePair<IngredientData, int> item in Cart.Items) inventory.Add(item.Key, item.Value);
            Cart.Clear();
            Purchased?.Invoke(total);
            return PurchaseResult.Success;
        }

        /// <summary>
        /// Adds what is still missing for the next customers, one order after the other, and stops at
        /// the first one the player cannot afford or store.
        /// </summary>
        public ShoppingListResult AddShoppingList(int customers)
        {
            var plan = new StockPlan(this, true);
            foreach (CustomerVisit visit in orders.GetUpcomingVisits(customers))
            {
                int cost = Reserve(plan, visit.Ingredients, out Dictionary<IngredientData, int> missing);
                if (!money.CanAfford(Cart.Total + cost)) return ShoppingListResult.NotEnoughMoney;
                foreach (KeyValuePair<IngredientData, int> item in missing)
                {
                    if (Cart.GetQuantity(item.Key) + item.Value > GetFreeSpace(item.Key)) return ShoppingListResult.StorageFull;
                }
                foreach (KeyValuePair<IngredientData, int> item in missing) Cart.Add(item.Key, item.Value);
            }
            return ShoppingListResult.Covered;
        }

        /// <summary>Whether one more sandwich of this kind can be made with the stock and the money for what is missing.</summary>
        public bool CanSupply(RecipeData recipe) => CanSupply(recipe.Ingredients);

        /// <param name="content">Fillings only, like in a recipe.</param>
        public bool CanSupply(IReadOnlyList<RecipeIngredient> content)
        {
            // What still lies on the board belongs to the customer who was just served.
            return money.CanAfford(Reserve(new StockPlan(this, false), content, out _));
        }

        /// <summary>Sets aside what one sandwich needs. Returns the price of what is missing.</summary>
        private int Reserve(StockPlan plan, IReadOnlyList<RecipeIngredient> content, out Dictionary<IngredientData, int> missing)
        {
            missing = new Dictionary<IngredientData, int>();
            plan.Reserve(catalog.DefaultBread, 1, missing);
            foreach (RecipeIngredient item in content) plan.Reserve(item.ingredient, item.quantity, missing);

            int cost = 0;
            foreach (KeyValuePair<IngredientData, int> item in missing) cost += GetPrice(item.Key) * item.Value;
            return cost;
        }

        /// <summary>Whether the stock is enough for at least a very simple sandwich.</summary>
        public bool CanMakeSandwich()
        {
            if (inventory.GetQuantity(catalog.DefaultBread) <= 0) return false;
            foreach (IngredientData ingredient in Ingredients)
            {
                if (ingredient.IsBread) continue;
                if (inventory.GetQuantity(ingredient) > 0) return true;
                if (ingredient.PreparedForm != null && inventory.GetQuantity(ingredient.PreparedForm) > 0) return true;
            }
            return false;
        }

        /// <summary>False when the player has neither the stock nor the money for one more sandwich.</summary>
        public bool CanContinue()
        {
            if (CanMakeSandwich()) return true;

            int cost = inventory.GetQuantity(catalog.DefaultBread) > 0 ? 0 : GetPrice(catalog.DefaultBread);
            int filling = int.MaxValue;
            foreach (IngredientData ingredient in Ingredients)
            {
                if (ingredient.IsBread) continue;
                if (inventory.GetQuantity(ingredient) > 0) filling = 0;
                filling = Mathf.Min(filling, GetPrice(ingredient));
            }
            return filling != int.MaxValue && money.CanAfford(cost + filling);
        }

        private IngredientData FindSourceOf(IngredientData prepared)
        {
            foreach (IngredientData ingredient in Ingredients)
            {
                if (ingredient.PreparedForm == prepared) return ingredient;
            }
            return null;
        }

        /// <summary>Stock that is not yet promised to an order, including the cart and maybe the sandwich on the board.</summary>
        private class StockPlan
        {
            private readonly IngredientShopManager shop;
            private readonly Dictionary<IngredientData, int> free = new Dictionary<IngredientData, int>();

            private readonly bool includeBoard;

            public StockPlan(IngredientShopManager shop, bool includeBoard)
            {
                this.shop = shop;
                this.includeBoard = includeBoard;
            }

            public void Reserve(IngredientData ingredient, int quantity, Dictionary<IngredientData, int> missing)
            {
                if (ingredient == null) return;

                IngredientData source = shop.FindSourceOf(ingredient);
                int available = GetFree(ingredient, source);
                if (available < quantity)
                {
                    // Slices are not for sale: buy enough whole ones instead.
                    int perPurchase = source != null ? source.PreparedYield : 1;
                    int purchases = Mathf.CeilToInt((quantity - available) / (float)perPurchase);
                    IngredientData bought = source != null ? source : ingredient;
                    missing.TryGetValue(bought, out int already);
                    missing[bought] = already + purchases;
                    available += purchases * perPurchase;
                }
                free[ingredient] = available - quantity;
            }

            private int GetFree(IngredientData ingredient, IngredientData source)
            {
                if (free.TryGetValue(ingredient, out int amount)) return amount;
                amount = shop.inventory.GetQuantity(ingredient) + shop.Cart.GetQuantity(ingredient);
                if (includeBoard) amount += shop.cooking.Sandwich.GetCount(ingredient);
                if (source != null)
                {
                    amount += (shop.inventory.GetQuantity(source) + shop.Cart.GetQuantity(source)) * source.PreparedYield;
                }
                return amount;
            }
        }
    }
}
