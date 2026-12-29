using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    [Serializable]
    public struct RecipeIngredient
    {
        public IngredientData ingredient;
        [Min(1)] public int quantity;
    }

    /// <summary>Saved in assets as numbers, so only append.</summary>
    public enum RecipeDifficulty
    {
        Easy = 1,
        Medium = 2,
        Hard = 3
    }

    public enum RecipeCategory
    {
        Traditional,
        Meat,
        Egg,
        Special
    }

    /// <summary>A sandwich a customer can ask for. Holds no progress; see <see cref="RecipeUnlockManager"/>.</summary>
    [CreateAssetMenu(fileName = "Recipe", menuName = "Banh Mi/Recipe")]
    public class RecipeData : ScriptableObject
    {
        [SerializeField, Tooltip("Stable unique ID, stored in save files.")] private string id;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField, TextArea, Tooltip("What the customer says.")] private string orderLine;
        [SerializeField, Tooltip("Used in lists.")] private Sprite icon;
        [SerializeField, Tooltip("Large picture on the recipe page.")] private Sprite previewImage;
        [SerializeField] private RecipeDifficulty difficulty = RecipeDifficulty.Easy;
        [SerializeField] private RecipeCategory category;
        [SerializeField, Min(0), Tooltip("Shown to the player as a guide, in seconds.")] private int estimatedSeconds = 45;
        [SerializeField, Min(0), Tooltip("Price paid by the customer, in VND.")]
        private int sellPrice;
        [SerializeField, Tooltip("Empty = known from the start.")]
        private RecipeUnlockData unlock;
        [SerializeField, Tooltip("Fillings only. Every sandwich already includes a baguette.")]
        private List<RecipeIngredient> ingredients = new List<RecipeIngredient>();
        [SerializeField, TextArea(1, 2), Tooltip("One entry per step. The numbers are added automatically.")]
        private List<string> preparationSteps = new List<string>();

        public string Id => id;
        public string DisplayName => displayName;
        public string OrderLine => orderLine;
        public int SellPrice => sellPrice;
        public string Description => description;
        public Sprite Icon => icon;
        public Sprite PreviewImage => previewImage != null ? previewImage : icon;
        public RecipeDifficulty Difficulty => difficulty;
        public RecipeCategory Category => category;
        public int EstimatedSeconds => estimatedSeconds;
        /// <summary>Null for recipes that are known from the start.</summary>
        public RecipeUnlockData Unlock => unlock;
        public IReadOnlyList<RecipeIngredient> Ingredients => ingredients;
        public IReadOnlyList<string> PreparationSteps => preparationSteps;
    }
}
