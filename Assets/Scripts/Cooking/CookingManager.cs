using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Applies the sandwich rules. Stock is taken when a portion is added, returned when it is
    /// removed or reset, and only really spent once the order is completed.
    /// </summary>
    public class CookingManager : MonoBehaviour, IQualityDataSource
    {
        [SerializeField] private IngredientCatalog catalog;
        [SerializeField] private InventoryManager inventory;

        private readonly Sandwich sandwich = new Sandwich();

        public Sandwich Sandwich => sandwich;
        public bool IsLocked { get; private set; }

        /// <summary>Ingredient and its new portion count.</summary>
        public event Action<IngredientData, int> PortionAdded;
        /// <summary>Ingredient and its new portion count.</summary>
        public event Action<IngredientData, int> PortionRemoved;
        public event Action SandwichCleared;
        public event Action SandwichReset;
        public event Action SandwichCompleted;
        /// <summary>Raised when an action is refused. The ingredient may be null.</summary>
        public event Action<CookingResult, IngredientData> ActionRejected;

        /// <summary>Clears the board, unlocks input and lays out a fresh baguette.</summary>
        public void BeginSandwich()
        {
            DiscardSandwich();
            if (catalog != null && catalog.DefaultBread != null) AddIngredient(catalog.DefaultBread);
        }

        /// <summary>Tests whether a portion could be added now, reporting the reason to the player if not.</summary>
        public CookingResult CheckAdd(IngredientData ingredient)
        {
            CookingResult result = CheckCanAdd(ingredient);
            return result == CookingResult.Success ? result : Reject(result, ingredient);
        }

        public CookingResult AddIngredient(IngredientData ingredient)
        {
            CookingResult result = CheckAdd(ingredient);
            if (result != CookingResult.Success) return result;

            // Update the sandwich before the inventory, so inventory listeners see the final state.
            int count = sandwich.Add(ingredient);
            inventory.TryConsume(ingredient);
            PortionAdded?.Invoke(ingredient, count);
            return CookingResult.Success;
        }

        public CookingResult RemoveIngredient(IngredientData ingredient)
        {
            if (IsLocked) return Reject(CookingResult.Locked, ingredient);
            if (sandwich.GetCount(ingredient) == 0) return Reject(CookingResult.NotInSandwich, ingredient);
            if (ingredient.IsBread && sandwich.FillingCount > 0) return Reject(CookingResult.BreadInUse, ingredient);

            sandwich.Remove(ingredient);
            inventory.Add(ingredient);
            PortionRemoved?.Invoke(ingredient, sandwich.GetCount(ingredient));
            return CookingResult.Success;
        }

        /// <summary>Returns every portion to the inventory and starts again with a fresh baguette.</summary>
        public CookingResult ResetSandwich()
        {
            if (IsLocked) return Reject(CookingResult.Locked, null);
            if (sandwich.FillingCount == 0) return Reject(CookingResult.NoFillings, null);

            ReturnPortions();
            BeginSandwich();
            SandwichReset?.Invoke();
            return CookingResult.Success;
        }

        /// <summary>Puts everything on the board back into stock and leaves the board empty.</summary>
        public void ReturnPortions()
        {
            var portions = new List<KeyValuePair<IngredientData, int>>(sandwich.Portions);
            DiscardSandwich();
            foreach (KeyValuePair<IngredientData, int> portion in portions) inventory.Add(portion.Key, portion.Value);
        }

        public void WriteQualityData(CookingQualityData data)
        {
            data.Contents = new Dictionary<IngredientData, int>();
            foreach (KeyValuePair<IngredientData, int> portion in sandwich.Portions) data.Contents.Add(portion.Key, portion.Value);
        }

        /// <summary>Finishes the sandwich and locks input until <see cref="BeginSandwich"/>.</summary>
        public CookingResult CompleteOrder()
        {
            if (IsLocked) return Reject(CookingResult.Locked, null);
            if (!sandwich.HasBread) return Reject(CookingResult.BreadRequired, null);
            if (sandwich.FillingCount == 0) return Reject(CookingResult.NoFillings, null);

            IsLocked = true;
            SandwichCompleted?.Invoke();
            return CookingResult.Success;
        }

        /// <summary>Empties the board without returning anything to the inventory.</summary>
        public void DiscardSandwich()
        {
            IsLocked = false;
            sandwich.Clear();
            SandwichCleared?.Invoke();
        }

        private CookingResult CheckCanAdd(IngredientData ingredient)
        {
            if (IsLocked) return CookingResult.Locked;
            if (ingredient == null) return CookingResult.InvalidIngredient;
            if (!ingredient.IsBread && !sandwich.HasBread) return CookingResult.BreadRequired;
            if (sandwich.GetCount(ingredient) >= ingredient.MaxPortions) return CookingResult.PortionLimitReached;
            if (inventory.GetQuantity(ingredient) <= 0) return CookingResult.OutOfStock;
            return CookingResult.Success;
        }

        private CookingResult Reject(CookingResult reason, IngredientData ingredient)
        {
            ActionRejected?.Invoke(reason, ingredient);
            return reason;
        }
    }
}
