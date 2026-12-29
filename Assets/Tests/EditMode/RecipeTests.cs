using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BanhMi.Tests
{
    /// <summary>The unlock rules, and whether the recipe assets of the game make sense.</summary>
    public class RecipeTests
    {
        private static List<RecipeData> All() => AssetDatabase.LoadAssetAtPath<ProgressionData>(
            AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:ProgressionData").Single())).Recipes.ToList();

        private static RecipeData Get(string id) => All().Single(recipe => recipe.Id == id);

        private static BusinessStatus Status(int reputation = 0, int day = 1, int orders = 0, int money = 0, params string[] unlocked) =>
            new BusinessStatus
            {
                Reputation = reputation, Day = day, CompletedOrders = orders, Money = money,
                IsUnlocked = recipe => unlocked.Contains(recipe.Id)
            };

        private static bool CanUnlock(string id, BusinessStatus status) => RecipeUnlockRules.CanUnlock(Get(id).Unlock, status);

        [Test]
        public void Recipes_WithoutUnlockData_AreKnownFromTheStart()
        {
            CollectionAssert.AreEquivalent(new[] { "classic", "grilled_pork", "spicy" },
                All().Where(recipe => recipe.Unlock == null).Select(recipe => recipe.Id));
            Assert.IsTrue(CanUnlock("grilled_pork", Status()));
        }

        [TestCase("cold_cuts", 49, 9, 9, false), TestCase("cold_cuts", 50, 1, 0, true)]
        [TestCase("egg", 999, 9, 9, false), TestCase("egg", 0, 1, 10, true)]
        [TestCase("meatball", 999, 2, 99, false), TestCase("meatball", 0, 3, 0, true)]
        [TestCase("chicken", 149, 9, 99, false), TestCase("chicken", 150, 1, 0, true)]
        public void SingleCondition_CountsAlone(string id, int reputation, int day, int orders, bool expected)
        {
            Assert.AreEqual(expected, CanUnlock(id, Status(reputation, day, orders)));
        }

        [Test]
        public void CombinedConditions_MustAllBeMet()
        {
            Assert.IsFalse(CanUnlock("special", Status(300)));
            Assert.IsFalse(CanUnlock("special", Status(300, 1, 0, 0, "cold_cuts", "egg")));
            Assert.IsFalse(CanUnlock("special", Status(299, 1, 0, 0, "cold_cuts", "egg", "chicken")));
            Assert.IsTrue(CanUnlock("special", Status(300, 1, 0, 0, "cold_cuts", "egg", "chicken")));
        }

        [Test]
        public void MoneyCondition_AndEmptyUnlock()
        {
            var unlock = ScriptableObject.CreateInstance<RecipeUnlockData>();
            Assert.IsFalse(RecipeUnlockRules.CanUnlock(unlock, Status(999, 99, 99, 999999)), "Only an upgrade opens it");
            var asset = new SerializedObject(unlock);
            asset.FindProperty("conditions").intValue = (int)RecipeUnlockConditions.Money;
            asset.FindProperty("requiredMoney").intValue = 100000;
            asset.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsFalse(RecipeUnlockRules.CanUnlock(unlock, Status(0, 1, 0, 99999)));
            Assert.IsTrue(RecipeUnlockRules.CanUnlock(unlock, Status(0, 1, 0, 100000)));
            Object.DestroyImmediate(unlock);
        }

        [Test]
        public void Progress_IsReported()
        {
            RecipeRequirement item = RecipeUnlockRules.GetRequirements(Get("egg").Unlock, Status(0, 1, 7)).Single();
            Assert.AreEqual(0.7f, item.Progress, 0.001f);
            Assert.AreEqual("Phục vụ 10 đơn hàng", RecipeFormat.Requirement(item));
            Assert.AreEqual("7/10", RecipeFormat.Progress(item));
        }

        [Test]
        public void Assets_AreComplete_AndCanBeCooked()
        {
            List<RecipeData> recipes = All();
            CollectionAssert.AllItemsAreUnique(recipes.Select(recipe => recipe.Id).ToList());
            var catalog = AssetDatabase.LoadAssetAtPath<IngredientCatalog>(
                AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:IngredientCatalog").Single()));
            foreach (RecipeData recipe in recipes)
            {
                Assert.IsNotEmpty(recipe.DisplayName, recipe.Id);
                Assert.IsNotEmpty(recipe.Description, recipe.Id);
                Assert.IsNotNull(recipe.Icon, recipe.Id);
                Assert.IsNotNull(recipe.PreviewImage, recipe.Id);
                Assert.GreaterOrEqual(recipe.PreparationSteps.Count, 3, recipe.Id);
                Assert.Greater(recipe.EstimatedSeconds, 0, recipe.Id);
                Assert.LessOrEqual(recipe.Ingredients.Count, 9, recipe.Id + ": the recipe page shows nine and the bread");
                Assert.IsTrue(recipe.Ingredients.All(item => item.ingredient != null && item.quantity > 0), recipe.Id);
                CollectionAssert.AllItemsAreUnique(recipe.Ingredients.Select(item => item.ingredient).ToList(), recipe.Id);
                float cost = catalog.DefaultBread.PurchasePrice;
                foreach (RecipeIngredient item in recipe.Ingredients)
                {
                    IngredientData sold = catalog.Ingredients.FirstOrDefault(other => other == item.ingredient || other.PreparedForm == item.ingredient);
                    Assert.IsNotNull(sold, $"{recipe.Id}: the shop must sell {item.ingredient.Id}");
                    cost += sold == item.ingredient ? sold.PurchasePrice * item.quantity : sold.PurchasePrice;
                }
                Assert.Greater(recipe.SellPrice, cost, recipe.Id + " must earn money");
            }
        }

        [Test]
        public void ReputationScreens_AnnounceTheSameLevels_AsTheUnlockData()
        {
            var config = AssetDatabase.LoadAssetAtPath<ReputationConfig>("Assets/ScriptableObjects/Reputation/ReputationConfig.asset");
            var announced = config.Levels.SelectMany(level => level.unlocks.Where(unlock => unlock.id.StartsWith("recipe_") && unlock.available)
                .Select(unlock => $"{unlock.id} {level.requiredPoints}"));
            var real = All().Where(recipe => recipe.Unlock != null && (recipe.Unlock.Conditions & RecipeUnlockConditions.Reputation) != 0)
                .Select(recipe => $"recipe_{recipe.Id} {recipe.Unlock.RequiredReputation}");
            CollectionAssert.AreEquivalent(real, announced);
        }

        [Test]
        public void SaveData_WithoutRecipes_GetsSafeDefaults()
        {
            SaveData data = JsonUtility.FromJson<SaveData>(@"{""version"":1,""money"":5000,""day"":3,""orderIndex"":8}");
            Assert.IsEmpty(data.recipes);
            Assert.AreEqual(-1, data.completedOrders);
            Assert.IsTrue(string.IsNullOrEmpty(data.currentRecipe));
        }
    }
}
