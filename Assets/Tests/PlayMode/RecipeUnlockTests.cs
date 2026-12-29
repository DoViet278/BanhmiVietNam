using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    /// <summary>The twelve scenarios of the recipe unlock system, played in the real scene.</summary>
    public class RecipeUnlockTests : GameplayTestBase
    {
        private static readonly string[] Starters = { "classic", "grilled_pork", "spicy" };

        private RecipeUnlockManager recipes;
        private ReputationManager reputation;
        private OrderManager orders;
        private BusinessProgressionManager progression;
        private int nextId = 5000;

        protected override IEnumerator StartState()
        {
            yield return base.StartState();
            FindSystems();
        }

        private void FindSystems()
        {
            recipes = Object.FindFirstObjectByType<RecipeUnlockManager>();
            reputation = Object.FindFirstObjectByType<ReputationManager>();
            orders = Object.FindFirstObjectByType<OrderManager>();
            progression = Object.FindFirstObjectByType<BusinessProgressionManager>();
        }

        private IEnumerator Reopen()
        {
            for (int i = 0; i < 3; i++) yield return null;
            yield return LoadGame();
            FindSystems();
        }

        private RecipeData Get(string id) => progression.FindRecipe(id);

        private string[] Unlocked() => progression.UnlockedRecipes.Select(recipe => recipe.Id).ToArray();

        /// <summary>Sets the points and then judges one order, so the reputation really changes.</summary>
        private void ReachReputation(int points, int score = 95)
        {
            reputation.Restore(new ReputationData { points = points - (score >= 90 ? 5 : -2), highestLevel = 5, claimedLevels = { 1, 2, 3, 4, 5 } });
            var order = new OrderData(nextId++, orders.CurrentOrder.Customer, orders.CurrentOrder.Recipe);
            order.SetEvaluation(new QualityEvaluationResult
            {
                orderId = order.Id, score = score, rating = score >= 90 ? QualityRating.Excellent : QualityRating.Poor
            });
            Assert.IsTrue(reputation.RegisterOrder(order, order.Evaluation));
            Assert.AreEqual(points, reputation.Points);
        }

        /// <summary>Real cooking and payment, without gestures.</summary>
        private IEnumerator Serve(int count)
        {
            for (int i = 0; i < count; i++)
            {
                AddSlices(5);
                yield return ServeOrder();
                yield return ContinueToNext();
            }
        }

        private IEnumerator ConfirmPopup(string expectedName)
        {
            yield return WaitUntil(() => GameObject.Find("NewRecipeName") != null);
            Assert.AreEqual(expectedName, TextOf("NewRecipeName"));
            yield return new WaitForSeconds(0.4f);
            yield return Tap("NewRecipeButton");
            yield return null;
        }

        private void AssertNoPopup() => Assert.IsNull(GameObject.Find("NewRecipeName"));

        [UnityTest]
        public IEnumerator Test01_DefaultRecipes_AreUnlockedAtTheStart()
        {
            yield return null;
            CollectionAssert.AreEqual(Starters, Unlocked());
            Assert.AreEqual(8, recipes.AllRecipes.Count);
            Assert.AreEqual(0, recipes.NewCount);
            AssertNoPopup();
            Game.StartNewGame();
            CollectionAssert.AreEqual(Starters, Unlocked());
        }

        [UnityTest]
        public IEnumerator Test02_Reputation_UnlocksARecipe()
        {
            ReachReputation(49);
            Assert.IsFalse(recipes.IsUnlocked(Get("cold_cuts")));
            ReachReputation(50);
            Assert.IsTrue(recipes.IsUnlocked(Get("cold_cuts")));
            Assert.IsFalse(recipes.IsUnlocked(Get("chicken")));
            yield return ConfirmPopup("Bánh mì thịt nguội");
            AssertNoPopup();
        }

        [UnityTest]
        public IEnumerator Test03_CompletedOrders_UnlockARecipe()
        {
            recipes.Restore(null, 8);
            yield return Serve(1);
            Assert.AreEqual(9, recipes.CompletedOrders);
            Assert.IsFalse(recipes.IsUnlocked(Get("egg")));
            AddSlices(5);
            yield return ServeOrder();
            Assert.AreEqual(10, recipes.CompletedOrders);
            Assert.IsTrue(recipes.IsUnlocked(Get("egg")));
            AssertNoPopup();
            yield return ContinueToNext();
            yield return ConfirmPopup("Bánh mì trứng");
        }

        [UnityTest]
        public IEnumerator Test04_BusinessDay_UnlocksARecipe()
        {
            for (int day = 1; day < 3; day++)
            {
                Assert.IsFalse(recipes.IsUnlocked(Get("meatball")));
                Game.CloseEarly();
                Game.StartNextDay();
                if (day < 2) Game.OpenForBusiness();
                yield return null;
            }
            Assert.AreEqual(3, Progress.CurrentDay);
            Assert.IsTrue(recipes.IsUnlocked(Get("meatball")));
            Assert.AreEqual(3, recipes.GetUnlockDay(Get("meatball")));
            Assert.IsTrue(recipes.IsOnMenu(Get("meatball")), "Unlocked before opening, so it can be sold today");
            CollectionAssert.Contains(progression.UnlockedIngredients.Select(item => item.Id), "meatball", "The shop sells it now");
            yield return ConfirmPopup("Bánh mì xíu mại");
        }

        [UnityTest]
        public IEnumerator Test05_CombinedConditions_WaitForTheLastOne()
        {
            ReachReputation(300);
            Assert.IsFalse(recipes.IsUnlocked(Get("special")), "The egg recipe is still missing");
            recipes.Restore(recipes.Records.ToList(), 10);
            recipes.CheckRequirements();
            Assert.IsTrue(recipes.IsUnlocked(Get("egg")));
            Assert.IsTrue(recipes.IsUnlocked(Get("special")), "Unlocked in the same check");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test06_SeveralRecipes_UnlockTogether_AndAreShownOneByOne()
        {
            var unlocked = new List<string>();
            recipes.RecipeUnlocked += recipe => unlocked.Add(recipe.Id);
            ReachReputation(150);
            CollectionAssert.AreEqual(new[] { "cold_cuts", "chicken" }, unlocked);
            Assert.AreEqual(2, recipes.NewCount);
            yield return ConfirmPopup("Bánh mì thịt nguội");
            yield return ConfirmPopup("Bánh mì gà");
            AssertNoPopup();
        }

        [UnityTest]
        public IEnumerator Test07_Recipes_AreNeverUnlockedTwice()
        {
            int events = 0;
            recipes.RecipeUnlocked += recipe => events++;
            ReachReputation(60);
            ReachReputation(70);
            recipes.CheckRequirements();
            Assert.IsFalse(progression.UnlockRecipe(Get("cold_cuts")));
            Assert.AreEqual(1, events);
            Assert.AreEqual(1, recipes.Records.Count);
            CollectionAssert.AllItemsAreUnique(Unlocked());
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test08_Orders_OnlyAskForRecipesOnTheMenu()
        {
            for (int i = 0; i < 20; i++)
            {
                orders.StartNextOrder();
                CollectionAssert.Contains(Starters, orders.CurrentOrder.Recipe.Id);
            }
            ReachReputation(50);
            for (int i = 0; i < 20; i++)
            {
                orders.StartNextOrder();
                Assert.AreNotEqual("cold_cuts", orders.CurrentOrder.Recipe.Id, "Joins the menu on the next morning");
            }
            Game.CloseEarly();
            Game.StartNextDay();
            CollectionAssert.Contains(orders.GetUpcoming(8).Select(recipe => recipe.Id), "cold_cuts");
            Game.OpenForBusiness();
            var asked = new HashSet<string>();
            for (int i = 0; i < 20; i++)
            {
                orders.StartNextOrder();
                asked.Add(orders.CurrentOrder.Recipe.Id);
            }
            CollectionAssert.AreEquivalent(Starters.Append("cold_cuts"), asked);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test08b_Orders_PreferWhatTheStallCanMake()
        {
            var shop = Object.FindFirstObjectByType<IngredientShopManager>();
            Inventory.TryConsume(Ingredient("pork"), Inventory.GetQuantity(Ingredient("pork")));
            Money.TrySpend(Money.Balance);
            AddSlices(20);
            Assert.IsFalse(shop.CanSupply(Get("grilled_pork")));
            Assert.IsTrue(shop.CanSupply(Get("classic")));
            for (int i = 0; i < 6; i++)
            {
                orders.StartNextOrder(shop.CanSupply);
                Assert.AreEqual("classic", orders.CurrentOrder.Recipe.Id);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test09_Progress_IsSaved_AndNothingIsAnnouncedAgain()
        {
            yield return Serve(1);
            ReachReputation(50);
            yield return ConfirmPopup("Bánh mì thịt nguội");
            string order = orders.CurrentOrder.Recipe.Id;
            yield return Reopen();
            CollectionAssert.AreEquivalent(Starters.Append("cold_cuts"), Unlocked());
            Assert.AreEqual(1, recipes.GetUnlockDay(Get("cold_cuts")));
            Assert.IsTrue(recipes.IsNew(Get("cold_cuts")), "Its page was not opened yet");
            Assert.IsFalse(recipes.IsOnMenu(Get("cold_cuts")));
            Assert.AreEqual(1, recipes.CompletedOrders);
            Assert.AreEqual(order, orders.CurrentOrder.Recipe.Id, "The same customer waits for the same sandwich");
            yield return new WaitForSeconds(0.5f);
            AssertNoPopup();

            recipes.MarkSeen(Get("cold_cuts"));
            yield return Reopen();
            Assert.IsFalse(recipes.IsNew(Get("cold_cuts")));
        }

        [UnityTest]
        public IEnumerator Test09b_UnconfirmedMessage_AppearsAfterLoading()
        {
            ReachReputation(50);
            yield return Reopen();
            yield return ConfirmPopup("Bánh mì thịt nguội");
            yield return Reopen();
            yield return new WaitForSeconds(0.3f);
            AssertNoPopup();
        }

        [UnityTest]
        public IEnumerator Test10_OldSave_KeepsItsProgress_AndIsCreditedOnce()
        {
            yield return null;
            yield return null;
            yield return null;
            File.WriteAllText(SaveFile.FilePath, @"{""version"":1,""money"":43300,""day"":4,""customersServed"":1,""phase"":1,
                ""orderIndex"":12,""rescuesUsed"":0,""tutorialStage"":3,
                ""inventory"":[{""id"":""baguette"",""quantity"":3},{""id"":""pork"",""quantity"":7}],
                ""unlockedIngredients"":[],""unlockedRecipes"":[""classic"",""grilled_pork"",""spicy""],""upgrades"":[],
                ""reputation"":{""points"":60,""highestLevel"":2,""claimedLevels"":[2]}}");
            yield return LoadGame();
            FindSystems();
            Assert.AreEqual(43300, Money.Balance);
            Assert.AreEqual(60, reputation.Points);
            Assert.AreEqual(12, recipes.CompletedOrders);
            CollectionAssert.AreEqual(Starters.Concat(new[] { "cold_cuts", "egg", "meatball" }), Unlocked());
            CollectionAssert.Contains(Starters, orders.CurrentOrder.Recipe.Id);
            yield return ConfirmPopup("Bánh mì thịt nguội");
            yield return ConfirmPopup("Bánh mì trứng");
            yield return ConfirmPopup("Bánh mì xíu mại");
            yield return Reopen();
            Assert.AreEqual(6, Unlocked().Length);
            Assert.AreEqual(3, recipes.Records.Count);
            yield return new WaitForSeconds(0.3f);
            AssertNoPopup();
        }

        [UnityTest]
        public IEnumerator Test11_LosingReputation_LocksNothing()
        {
            ReachReputation(50);
            ReachReputation(10, 20);
            Assert.IsTrue(recipes.IsUnlocked(Get("cold_cuts")));
            yield return Reopen();
            Assert.AreEqual(10, reputation.Points);
            Assert.IsTrue(recipes.IsUnlocked(Get("cold_cuts")));
        }

        [UnityTest]
        public IEnumerator Test12_Book_ShowsProgress_AndUpdatesAtOnce()
        {
            RecipeCardUI Card(string id) => Object.FindObjectsByType<RecipeCardUI>(FindObjectsSortMode.None).Single(card => card.Recipe.Id == id);
            string Status(string id) => Card(id).transform.Find("RecipeStatus").GetComponent<TMPro.TMP_Text>().text;
            bool IsLocked(string id) => Card(id).transform.Find("Lock").gameObject.activeSelf;

            RecipeData selected = null;
            Object.FindFirstObjectByType<RecipeBookUI>().RecipeSelected += recipe => selected = recipe;
            yield return Tap("RecipeBookButton");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual("Đã mở 3/8 món", TextOf("BookCount"));
            Assert.IsTrue(IsLocked("cold_cuts"));
            Assert.IsFalse(IsLocked("classic"));
            Assert.AreEqual("Đạt 50 danh tiếng", Status("cold_cuts"));

            ReachReputation(50);
            Assert.AreEqual("Đã mở 4/8 món", TextOf("BookCount"));
            Assert.IsFalse(IsLocked("cold_cuts"), "The open book changes immediately");
            Assert.AreEqual("Đã mở, bán từ ngày mai", Status("cold_cuts"));
            yield return ConfirmPopup("Bánh mì thịt nguội");
            Assert.AreEqual("1", TextOf("RecipeBookButton/NewRecipesBadge/Count"));

            yield return Pointer.Tap(Center(Card("cold_cuts")));
            yield return null;
            Assert.AreEqual("cold_cuts", selected.Id);
            Assert.AreEqual("Bánh mì thịt nguội", TextOf("RecipePageName"));
            StringAssert.Contains("34.000đ", TextOf("RecipePageFacts"));
            StringAssert.Contains("1. Nướng bánh mì", TextOf("RecipeSteps"));
            Assert.AreEqual(7, Object.FindObjectsByType<RecipeIngredientUI>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(0, recipes.NewCount, "Looking at the page removes the mark");

            yield return Tap("BookBackButton");
            yield return Pointer.Tap(Center(Card("chicken")));
            yield return null;
            StringAssert.Contains("Đạt 150 danh tiếng (50/150)", TextOf("UnlockRequirements"));
            yield return Tap("BookBackButton");
            yield return Tap("BookBackButton");
            yield return null;
            Assert.IsNull(GameObject.Find("BookTitle"));
            yield return PrepareBread();
            yield return DropOnBread("pork");
            Assert.AreEqual(1, Cooking.Sandwich.FillingCount, "Cooking goes on after closing the book");
        }

        [UnityTest]
        public IEnumerator NewIngredients_FitTheirPanel_AndCanBeCookedByHand()
        {
            foreach (string id in new[] { "egg", "meatball", "chicken" }) progression.UnlockRecipe(Get(id));
            foreach (string id in new[] { "Bánh mì trứng", "Bánh mì xíu mại", "Bánh mì gà" }) yield return ConfirmPopup(id);
            foreach (string id in new[] { "egg", "meatball", "chicken" }) Inventory.Add(Ingredient(id), 5);
            yield return new WaitForSeconds(0.2f);
            IngredientButtonUI[] buttons = Object.FindObjectsByType<IngredientButtonUI>(FindObjectsSortMode.None);
            Assert.AreEqual(13, buttons.Length);
            Assert.AreEqual(2, buttons.Select(button => Mathf.RoundToInt(Center(button).y)).Distinct().Count(), "Still two rows");
            yield return PrepareBread();
            yield return DropOnBread("egg", -150);
            yield return DropOnBread("meatball");
            yield return DropOnBread("chicken", 150);
            Assert.AreEqual(3, Cooking.Sandwich.FillingCount);
        }
    }
}
