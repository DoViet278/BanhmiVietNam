using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BanhMi.Tests
{
    /// <summary>The price rule: how much of the order was right.</summary>
    public class QualityRulesTests
    {
        private static RecipeData Classic => AssetDatabase.LoadAssetAtPath<RecipeData>(
            "Assets/ScriptableObjects/Recipes/Recipe_classic.asset");

        private static Sandwich MakeExact(RecipeData recipe)
        {
            var sandwich = new Sandwich();
            foreach (RecipeIngredient item in recipe.Ingredients)
            {
                for (int i = 0; i < item.quantity; i++) sandwich.Add(item.ingredient);
            }
            return sandwich;
        }

        [Test]
        public void Order_ExactRecipeIsPerfect_MissingAndExtraCost()
        {
            RecipeData recipe = Classic;
            Sandwich sandwich = MakeExact(recipe);
            Assert.AreEqual(1f, QualityRules.RateOrder(recipe.Ingredients, sandwich.Portions));

            IngredientData meat = recipe.Ingredients.First(item => !item.ingredient.IsSpread).ingredient;
            sandwich.Add(meat);
            float withExtra = QualityRules.RateOrder(recipe.Ingredients, sandwich.Portions);
            sandwich.Remove(meat);
            sandwich.Remove(meat);
            float withMissing = QualityRules.RateOrder(recipe.Ingredients, sandwich.Portions);

            Assert.Less(withExtra, 1f);
            Assert.Less(withMissing, withExtra);
            Assert.AreEqual(0f, QualityRules.RateOrder(recipe.Ingredients, new Sandwich().Portions));
        }

        [Test]
        public void Order_SecondKnifeLoadIsNotAnExtra()
        {
            RecipeData recipe = Classic;
            Sandwich sandwich = MakeExact(recipe);
            sandwich.Add(recipe.Ingredients.First(item => item.ingredient.IsSpread).ingredient);
            Assert.AreEqual(1f, QualityRules.RateOrder(recipe.Ingredients, sandwich.Portions));
        }
    }
}
