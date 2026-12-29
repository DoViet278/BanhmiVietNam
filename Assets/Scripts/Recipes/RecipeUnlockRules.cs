using System;
using System.Collections.Generic;

namespace BanhMi
{
    /// <summary>How far the business has come, as far as recipes care about it.</summary>
    public struct BusinessStatus
    {
        public int Reputation;
        public int Day;
        public int CompletedOrders;
        public int Money;
        public int ShopLevel;
        public Func<RecipeData, bool> IsUnlocked;
    }

    /// <summary>One requirement and how much of it is done.</summary>
    public readonly struct RecipeRequirement
    {
        public readonly RecipeUnlockConditions Condition;
        public readonly int Current;
        public readonly int Required;
        /// <summary>Only for <see cref="RecipeUnlockConditions.PreviousRecipes"/>.</summary>
        public readonly RecipeData Recipe;

        public bool IsMet => Current >= Required;
        public float Progress => Required <= 0 || IsMet ? 1f : Math.Max(0f, Current / (float)Required);

        public RecipeRequirement(RecipeUnlockConditions condition, int current, int required, RecipeData recipe = null)
        {
            Condition = condition;
            Current = current;
            Required = required;
            Recipe = recipe;
        }
    }

    /// <summary>Compares requirements with the state of the business. No scene access, so it can be unit tested.</summary>
    public static class RecipeUnlockRules
    {
        /// <summary>Every condition that counts for this recipe. Empty when it is known from the start.</summary>
        public static List<RecipeRequirement> GetRequirements(RecipeUnlockData unlock, BusinessStatus status)
        {
            var result = new List<RecipeRequirement>();
            if (unlock == null) return result;

            void Add(RecipeUnlockConditions condition, int current, int required)
            {
                if ((unlock.Conditions & condition) != 0) result.Add(new RecipeRequirement(condition, current, required));
            }
            Add(RecipeUnlockConditions.Reputation, status.Reputation, unlock.RequiredReputation);
            Add(RecipeUnlockConditions.BusinessDay, status.Day, unlock.RequiredDay);
            Add(RecipeUnlockConditions.CompletedOrders, status.CompletedOrders, unlock.RequiredCompletedOrders);
            Add(RecipeUnlockConditions.Money, status.Money, unlock.RequiredMoney);
            Add(RecipeUnlockConditions.ShopLevel, status.ShopLevel, unlock.RequiredShopLevel);
            if ((unlock.Conditions & RecipeUnlockConditions.PreviousRecipes) != 0)
            {
                foreach (RecipeData recipe in unlock.RequiredRecipes)
                {
                    if (recipe == null) continue;
                    bool done = status.IsUnlocked != null && status.IsUnlocked(recipe);
                    result.Add(new RecipeRequirement(RecipeUnlockConditions.PreviousRecipes, done ? 1 : 0, 1, recipe));
                }
            }
            return result;
        }

        public static bool CanUnlock(RecipeUnlockData unlock, BusinessStatus status)
        {
            if (unlock == null) return true;
            List<RecipeRequirement> requirements = GetRequirements(unlock, status);
            return requirements.Count > 0 && requirements.TrueForAll(item => item.IsMet);
        }
    }
}
