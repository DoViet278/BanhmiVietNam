using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>What a recipe asks for. Tick several to demand all of them. Saved as numbers, so only append.</summary>
    [Flags]
    public enum RecipeUnlockConditions
    {
        Reputation = 1,
        BusinessDay = 2,
        CompletedOrders = 4,
        PreviousRecipes = 8,
        Money = 16,
        ShopLevel = 32
    }

    /// <summary>
    /// Requirements of one recipe, assigned at <see cref="RecipeData.Unlock"/>. Only the ticked conditions
    /// count. With none ticked the recipe never opens by itself, only through an upgrade that contains it.
    /// </summary>
    [CreateAssetMenu(fileName = "RecipeUnlock", menuName = "Banh Mi/Recipe Unlock")]
    public class RecipeUnlockData : ScriptableObject
    {
        [SerializeField, Tooltip("All ticked conditions must be met.")] private RecipeUnlockConditions conditions;
        [SerializeField, Min(0)] private int requiredReputation;
        [SerializeField, Min(1)] private int requiredDay = 1;
        [SerializeField, Min(0)] private int requiredCompletedOrders;
        [SerializeField, Min(0), Tooltip("Money the player must own, in VND. It is not spent.")] private int requiredMoney;
        [SerializeField, Min(1), Tooltip("Stage of the shop, 1 to 5.")] private int requiredShopLevel = 1;
        [SerializeField] private List<RecipeData> requiredRecipes = new List<RecipeData>();

        public RecipeUnlockConditions Conditions => conditions;
        public int RequiredReputation => requiredReputation;
        public int RequiredDay => requiredDay;
        public int RequiredCompletedOrders => requiredCompletedOrders;
        public int RequiredMoney => requiredMoney;
        public int RequiredShopLevel => requiredShopLevel;
        public IReadOnlyList<RecipeData> RequiredRecipes => requiredRecipes;
    }
}
