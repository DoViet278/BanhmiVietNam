using System;
using System.Collections.Generic;

namespace BanhMi
{
    /// <summary>What the player wants to buy. Nothing here costs money until the shop accepts the purchase.</summary>
    public class ShoppingCart
    {
        public const int MaxQuantity = 99;

        private readonly Dictionary<IngredientData, int> items = new Dictionary<IngredientData, int>();

        public IReadOnlyDictionary<IngredientData, int> Items => items;
        /// <summary>How much of an ingredient still fits into the storage. Null = no limit.</summary>
        public Func<IngredientData, int> SpaceFor { get; set; }
        /// <summary>What one piece costs today. Null = the normal price.</summary>
        public Func<IngredientData, int> PriceOf { get; set; }
        public int Total { get; private set; }
        public int ItemCount { get; private set; }
        public bool IsEmpty => items.Count == 0;

        public event Action Changed;

        public int GetQuantity(IngredientData ingredient)
        {
            return ingredient != null && items.TryGetValue(ingredient, out int quantity) ? quantity : 0;
        }

        /// <summary>Changes the quantity by a positive or negative amount, within 0 and the maximum.</summary>
        public void Add(IngredientData ingredient, int amount = 1)
        {
            if (ingredient == null || amount == 0) return;

            int current = GetQuantity(ingredient);
            int quantity = Math.Min(MaxQuantity, current + amount);
            if (amount > 0 && SpaceFor != null) quantity = Math.Min(quantity, Math.Max(current, SpaceFor(ingredient)));
            quantity = Math.Max(0, quantity);
            if (quantity == current) return;
            if (quantity == 0) items.Remove(ingredient);
            else items[ingredient] = quantity;
            Recalculate();
        }

        public void Clear()
        {
            if (items.Count == 0) return;
            items.Clear();
            Recalculate();
        }

        /// <summary>Call it when prices have changed.</summary>
        public void Refresh()
        {
            if (!IsEmpty) Recalculate();
        }

        private void Recalculate()
        {
            Total = 0;
            ItemCount = 0;
            foreach (KeyValuePair<IngredientData, int> item in items)
            {
                Total += (PriceOf != null ? PriceOf(item.Key) : item.Key.PurchasePrice) * item.Value;
                ItemCount += item.Value;
            }
            Changed?.Invoke();
        }
    }
}
