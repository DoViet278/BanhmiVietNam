using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Owns which recipes and ingredients the player has unlocked. Upgrades belong to
    /// <see cref="ShopUpgradeManager"/>.
    /// </summary>
    public class BusinessProgressionManager : MonoBehaviour
    {
        private const int StartingLevel = 1;

        [SerializeField] private IngredientCatalog catalog;
        [SerializeField] private ProgressionData data;

        private readonly List<IngredientData> ingredients = new List<IngredientData>();
        private readonly List<RecipeData> recipes = new List<RecipeData>();

        public IReadOnlyList<IngredientData> UnlockedIngredients => ingredients;
        public IReadOnlyList<RecipeData> UnlockedRecipes => recipes;
        /// <summary>Locked ones included, in the order of the recipe book.</summary>
        public IReadOnlyList<RecipeData> AllRecipes => data.Recipes;

        public event Action Changed;
        /// <summary>A recipe was added while playing. Not raised when a saved game is loaded.</summary>
        public event Action<RecipeData> RecipeUnlocked;

        public void ResetProgress() => Restore(Array.Empty<string>(), Array.Empty<string>());

        /// <summary>Applies saved IDs. Starting content is always included, so updates can add more of it.</summary>
        public void Restore(ICollection<string> ingredientIds, ICollection<string> recipeIds)
        {
            ingredients.Clear();
            recipes.Clear();
            ingredients.AddRange(catalog.Ingredients.Where(item => item != null
                && (item.UnlockLevel <= StartingLevel || ingredientIds.Contains(item.Id))));
            recipes.AddRange(data.Recipes.Where(item => item != null
                && (item.Unlock == null || recipeIds.Contains(item.Id))));
            foreach (RecipeData recipe in recipes) AddIngredientsOf(recipe);
            Changed?.Invoke();
        }

        public bool IsUnlocked(IngredientData ingredient) => ingredients.Contains(ingredient);

        /// <summary>Like <see cref="IsUnlocked(IngredientData)"/>, but also true for what the kitchen makes itself, such as slices.</summary>
        public bool IsSupplied(IngredientData ingredient) =>
            ingredient != null && ingredients.Exists(item => item == ingredient || item.PreparedForm == ingredient);

        public bool IsUnlocked(RecipeData recipe) => recipe != null && recipes.Contains(recipe);

        /// <summary>The recipe with this ID, or null.</summary>
        public RecipeData FindRecipe(string id) => data.Recipes.FirstOrDefault(item => item != null && item.Id == id);

        /// <summary>
        /// Adds a recipe together with the ingredients it needs. Returns false when nothing changed.
        /// The requirements are checked by <see cref="RecipeUnlockManager"/>.
        /// </summary>
        public bool UnlockRecipe(RecipeData recipe)
        {
            if (!AddRecipe(recipe)) return false;
            Changed?.Invoke();
            RecipeUnlocked?.Invoke(recipe);
            return true;
        }

        private bool AddRecipe(RecipeData recipe)
        {
            if (recipe == null || recipes.Contains(recipe)) return false;
            recipes.Add(recipe);
            // The same order as after loading, because customers go through this list.
            List<RecipeData> order = data.Recipes.ToList();
            recipes.Sort((a, b) => order.IndexOf(a).CompareTo(order.IndexOf(b)));
            AddIngredientsOf(recipe);
            return true;
        }

        private void AddIngredientsOf(RecipeData recipe)
        {
            foreach (RecipeIngredient item in recipe.Ingredients)
            {
                // Prepared pieces such as cucumber slices are made from something the shop sells.
                IngredientData sold = catalog.Ingredients.FirstOrDefault(other => other != null && item.ingredient != null
                    && (other == item.ingredient || other.PreparedForm == item.ingredient));
                if (sold != null && !ingredients.Contains(sold)) ingredients.Add(sold);
            }
        }

        /// <summary>Adds ingredients that come with an upgrade to the shop.</summary>
        public void UnlockIngredients(IEnumerable<IngredientData> added)
        {
            int before = ingredients.Count;
            ingredients.AddRange(added.Where(item => item != null && !ingredients.Contains(item)));
            if (ingredients.Count > before) Changed?.Invoke();
        }
    }
}
