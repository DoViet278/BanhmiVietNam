using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Saved in assets as numbers, so only append. The same goes for the other enums here.</summary>
    public enum CustomerCategory
    {
        LocalResident,
        Student,
        Worker,
        OfficeWorker,
        FoodLover
    }

    public enum CustomerPersonality
    {
        Friendly,
        Cheerful,
        Hurried,
        Curious,
        Picky
    }

    public enum PreferenceKind
    {
        /// <summary>More of it, or added when the recipe has none.</summary>
        Extra,
        Less,
        Without
    }

    [Serializable]
    public class IngredientPreference
    {
        public IngredientData ingredient;
        public PreferenceKind kind;
        [Min(1), Tooltip("Pieces more or less than in the recipe. Ignored for spreads and for Without.")]
        public int amount = 1;
    }

    /// <summary>
    /// What makes a customer a person: taste, habits and words. The name, the pictures and the patience are on
    /// the <see cref="CustomerData"/> that refers to it. What happened between them and the shop is never
    /// written here; see <see cref="CustomerRuntimeData"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "Profile", menuName = "Banh Mi/Customer Profile")]
    public class CustomerProfileData : ScriptableObject
    {
        [SerializeField, TextArea(2, 3)] private string description;
        [SerializeField] private CustomerCategory category;
        [SerializeField] private CustomerPersonality personality;

        [Header("Taste")]
        [SerializeField, Tooltip("The first one is the favourite. The next ones are asked for while it is locked.")]
        private List<RecipeData> preferredRecipes = new List<RecipeData>();
        [SerializeField, Range(0f, 1f), Tooltip("How often they order a preferred recipe. Otherwise they take what the menu offers.")]
        private float preferredRecipeChance = 0.6f;
        [SerializeField, Tooltip("In the order in which the player learns them. One entry per ingredient.")]
        private List<IngredientPreference> ingredientPreferences = new List<IngredientPreference>();
        [SerializeField, Range(0f, 1f), Tooltip("How often they ask for something the player already knows about them.")]
        private float requestChance = 0.7f;
        [SerializeField, Min(0f), Tooltip("Multiplies the tip of a regular customer.")] private float generosity = 1f;

        [Header("Visits")]
        [SerializeField, Min(1), Tooltip("First business day they may show up.")] private int earliestDay = 1;
        [SerializeField, Min(1), Tooltip("1 = may come every day.")] private int minimumDaysBetweenVisits = 1;
        [SerializeField, Min(0), Tooltip("After this many days they come for sure, if there is a place. 0 = never for sure.")]
        private int maximumDaysBetweenVisits = 3;
        [SerializeField, Range(0f, 1f), Tooltip("Chance for each day between the two limits.")] private float returnChance = 0.6f;

        [Header("Words")]
        [SerializeField, Tooltip("On the first visit.")] private string introduction;
        [SerializeField, Tooltip("On later visits.")] private string[] greetings = Array.Empty<string>();
        [SerializeField, Tooltip("After a visit they liked.")] private string[] praises = Array.Empty<string>();
        [SerializeField, Tooltip("After a visit they did not like.")] private string[] complaints = Array.Empty<string>();
        [SerializeField, Tooltip("When they order their favourite again. {0} is the recipe.")] private string usualOrder;

        public string Description => description;
        public CustomerCategory Category => category;
        public CustomerPersonality Personality => personality;
        public IReadOnlyList<RecipeData> PreferredRecipes => preferredRecipes;
        /// <summary>The recipe they like best, or null.</summary>
        public RecipeData FavoriteRecipe => preferredRecipes.Count > 0 ? preferredRecipes[0] : null;
        public float PreferredRecipeChance => preferredRecipeChance;
        public IReadOnlyList<IngredientPreference> IngredientPreferences => ingredientPreferences;
        public float RequestChance => requestChance;
        public float Generosity => generosity;
        public int EarliestDay => earliestDay;
        public int MinimumDaysBetweenVisits => minimumDaysBetweenVisits;
        public int MaximumDaysBetweenVisits => maximumDaysBetweenVisits;
        public float ReturnChance => returnChance;
        public string Introduction => introduction;
        public IReadOnlyList<string> Greetings => greetings;
        public IReadOnlyList<string> Praises => praises;
        public IReadOnlyList<string> Complaints => complaints;
        public string UsualOrder => usualOrder;

        public bool Prefers(RecipeData recipe) => recipe != null && preferredRecipes.Contains(recipe);
    }
}
