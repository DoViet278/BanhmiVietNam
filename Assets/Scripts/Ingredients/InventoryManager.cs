using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Owns the runtime stock of every ingredient.</summary>
    public class InventoryManager : MonoBehaviour
    {
        private readonly Dictionary<string, int> quantities = new Dictionary<string, int>();

        /// <summary>Raised with the ingredient and its new quantity.</summary>
        public event Action<IngredientData, int> QuantityChanged;

        /// <summary>Sets every ingredient in the catalog back to its starting quantity.</summary>
        public void ResetToStartingStock(IngredientCatalog catalog)
        {
            quantities.Clear();
            if (catalog == null) return;

            foreach (IngredientData ingredient in catalog.Ingredients)
            {
                if (ingredient == null) continue;
                SetQuantity(ingredient, ingredient.StartingQuantity);
                if (ingredient.PreparedForm != null)
                {
                    SetQuantity(ingredient.PreparedForm, ingredient.PreparedForm.StartingQuantity);
                }
            }
        }

        /// <summary>Replaces the whole stock, e.g. with saved quantities. Unknown IDs are ignored.</summary>
        public void Restore(IngredientCatalog catalog, IReadOnlyDictionary<string, int> saved)
        {
            quantities.Clear();
            foreach (IngredientData ingredient in catalog.Ingredients)
            {
                if (ingredient == null) continue;
                RestoreOne(ingredient, saved);
                if (ingredient.PreparedForm != null) RestoreOne(ingredient.PreparedForm, saved);
            }
        }

        private void RestoreOne(IngredientData ingredient, IReadOnlyDictionary<string, int> saved)
        {
            SetQuantity(ingredient, saved.TryGetValue(ingredient.Id, out int quantity) ? Mathf.Max(0, quantity) : 0);
        }

        public int GetQuantity(IngredientData ingredient)
        {
            return ingredient != null && quantities.TryGetValue(ingredient.Id, out int amount) ? amount : 0;
        }

        public bool TryConsume(IngredientData ingredient, int amount = 1)
        {
            if (ingredient == null || amount <= 0) return false;

            int current = GetQuantity(ingredient);
            if (current < amount) return false;

            SetQuantity(ingredient, current - amount);
            return true;
        }

        public void Add(IngredientData ingredient, int amount = 1)
        {
            if (ingredient == null || amount <= 0) return;
            SetQuantity(ingredient, GetQuantity(ingredient) + amount);
        }

        public bool IsLow(IngredientData ingredient) => GetQuantity(ingredient) <= ingredient.LowStockLevel;

        private void SetQuantity(IngredientData ingredient, int amount)
        {
            quantities[ingredient.Id] = amount;
            QuantityChanged?.Invoke(ingredient, amount);
        }
    }
}
