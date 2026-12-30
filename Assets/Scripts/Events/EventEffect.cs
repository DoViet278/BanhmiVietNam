using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// What an event can change. Every value is used by one system, which asks <see cref="DailyEventEffects"/>.
    /// Assets store the numbers, so only append.
    /// </summary>
    public enum EventEffectType
    {
        /// <summary>1 = normal. How many customers come on a day.</summary>
        CustomerSpawnRate = 0,
        /// <summary>1 = normal. How long customers wait happily.</summary>
        CustomerPatience = 1,
        /// <summary>Applied to the chance that a known customer comes back today.</summary>
        CustomerReturnChance = 2,
        IngredientPrice = 3,
        /// <summary>Applied to the selling price. Only the part on top of it is paid, as an event bonus.</summary>
        OrderReward = 4,
        /// <summary>Applied to the reputation gained by an order. Losses stay as they are.</summary>
        ReputationReward = 5,
        /// <summary>1 = as likely as any other recipe of the menu.</summary>
        RecipeRequestWeight = 6,
        /// <summary>Normally 0. Chance that the target customers take a place of the day. Use Add.</summary>
        SpecialCustomerChance = 7
    }

    public enum EffectOperation { Multiply = 0, Add = 1 }

    /// <summary>What a value is asked for. Leave out what does not matter.</summary>
    public struct EventSubject
    {
        public IngredientData Ingredient;
        public RecipeData Recipe;
        public CustomerData Customer;
        /// <summary>Quality of the finished order.</summary>
        public int Score;
    }

    /// <summary>Limits an effect. Empty lists mean everything.</summary>
    [Serializable]
    public class EventTarget
    {
        public List<IngredientData> ingredients = new List<IngredientData>();
        [Tooltip("In addition to the ingredients above.")] public List<IngredientType> ingredientTypes = new List<IngredientType>();
        public List<RecipeData> recipes = new List<RecipeData>();
        [Tooltip("In addition to the recipes above.")] public List<RecipeCategory> recipeCategories = new List<RecipeCategory>();
        public List<CustomerData> customers = new List<CustomerData>();

        public bool HasIngredients => ingredients.Count > 0 || ingredientTypes.Count > 0;
        public bool HasRecipes => recipes.Count > 0 || recipeCategories.Count > 0;
        public bool HasCustomers => customers.Count > 0;

        public bool Fits(IngredientData ingredient) => !HasIngredients
            || (ingredient != null && (ingredients.Contains(ingredient) || ingredientTypes.Contains(ingredient.Type)));

        public bool Fits(RecipeData recipe) => !HasRecipes
            || (recipe != null && (recipes.Contains(recipe) || recipeCategories.Contains(recipe.Category)));

        public bool Fits(CustomerData customer) => !HasCustomers || (customer != null && customers.Contains(customer));

        public bool Fits(EventSubject subject) => Fits(subject.Ingredient) && Fits(subject.Recipe) && Fits(subject.Customer);
    }

    /// <summary>One change that lasts as long as its event.</summary>
    [Serializable]
    public class EventEffect
    {
        public EventEffectType type;
        public EffectOperation operation;
        [Tooltip("Multiply: 1.5 = 50% more, 0.8 = 20% less. Add: 0.2 = 20 percentage points more.")] public float value = 1f;
        public EventTarget target = new EventTarget();
        [Range(0, 100), Tooltip("Only for rewards of orders: the lowest score that counts. 0 = any.")] public int minimumScore;

        /// <summary>The change as a share, e.g. 0.5 for 50% more.</summary>
        public float Change => operation == EffectOperation.Multiply ? value - 1f : value;

        public bool Applies(EventSubject subject) => subject.Score >= minimumScore && target.Fits(subject);
    }

    /// <summary>Smallest and largest total factor that events may reach together.</summary>
    [Serializable]
    public struct EventEffectLimit
    {
        public EventEffectType type;
        [Min(0f)] public float minimum;
        [Min(0f)] public float maximum;
    }

    /// <summary>
    /// The calculation all event effects share: (permanent value + everything added) x everything multiplied.
    /// The order of the events never matters, and the permanent value is only read.
    /// </summary>
    public static class EventModifiers
    {
        public static float Apply(float permanent, IEnumerable<EventEffect> effects, EventEffectType type, EventSubject subject,
            float minimumFactor = 0f, float maximumFactor = float.MaxValue)
        {
            float added = 0f;
            float factor = 1f;
            foreach (EventEffect effect in effects)
            {
                if (effect.type != type || !effect.Applies(subject)) continue;
                if (effect.operation == EffectOperation.Add) added += effect.value;
                else factor *= Mathf.Max(0f, effect.value);
            }
            float result = (permanent + added) * factor;
            return permanent > 0f ? Mathf.Clamp(result, permanent * minimumFactor, permanent * maximumFactor) : result;
        }
    }
}
