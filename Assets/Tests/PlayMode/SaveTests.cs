using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    /// <summary>Closing the game is simulated by loading the scene again; only the file survives.</summary>
    public class SaveTests : GameplayTestBase
    {
        private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>();

        /// <summary>Waits for the automatic save, never saves by hand.</summary>
        private IEnumerator Reopen()
        {
            yield return null;
            yield return null;
            yield return null;
            yield return LoadGame();
        }

        [UnityTest]
        public IEnumerator Progress_SurvivesReopening_DuringTheDay()
        {
            AddSlices(6);
            yield return ServeOrder();
            yield return ContinueToNext();
            yield return new WaitForSeconds(0.2f);
            string order = TextOf("OrderLine");
            int money = Money.Balance;
            int pork = Inventory.GetQuantity(Ingredient("pork"));
            yield return Reopen();

            Assert.AreEqual(money, Money.Balance);
            Assert.AreEqual(1, Progress.CustomersServed);
            Assert.AreEqual(GamePhase.Open, Game.Phase);
            Assert.AreEqual(pork, Inventory.GetQuantity(Ingredient("pork")));
            Assert.AreEqual(2, Inventory.GetQuantity(Ingredient("cucumber").PreparedForm));
            Assert.AreEqual(order, TextOf("OrderLine"), "The same customer is still waiting");
            Assert.AreEqual(TutorialStage.Done, Tutorial.Stage);
            Assert.IsNull(GameObject.Find("WelcomePage"));
            Assert.AreEqual(money, Money.Balance);
            yield return PrepareBread();
            yield return DropOnBread("pork");
            Assert.AreEqual(1, Cooking.Sandwich.FillingCount, "The loaded game must be playable");
        }

        [UnityTest]
        public IEnumerator UnfinishedSandwich_ReturnsToStock()
        {
            Cooking.AddIngredient(Ingredient("pork"));
            Cooking.AddIngredient(Ingredient("pork"));
            Find<SaveManager>().SaveNow();
            yield return LoadGame();
            Assert.AreEqual(TestStock, Inventory.GetQuantity(Ingredient("pork")));
            Assert.AreEqual(TestStock - 1, Inventory.GetQuantity(Ingredient("baguette")), "One is on the board again");
        }

        [UnityTest]
        public IEnumerator Report_IsShownAgain_WithoutPayingTheFeeTwice()
        {
            Game.CloseEarly();
            int money = Money.Balance;
            yield return Reopen();
            Assert.AreEqual(GamePhase.Report, Game.Phase);
            Assert.AreEqual(money, Money.Balance);
            Assert.AreEqual("Kết quả ngày 1", TextOf("ReportTitle"));
            Assert.Greater(Find<DailyReportManager>().Today.stallFee, 0);

            yield return new WaitForSeconds(0.4f);
            yield return Tap("NextDayButton");
            yield return Reopen();
            Assert.AreEqual(2, Progress.CurrentDay);
            Assert.AreEqual(GamePhase.Preparing, Game.Phase);
            Assert.IsNotNull(GameObject.Find("ShopTitle"));
        }

        [UnityTest]
        public IEnumerator Tutorial_ContinuesAtItsCheckpoint()
        {
            Game.StartNewGame();
            Tutorial.Begin(TutorialStage.Shopping);
            yield return Reopen();
            Assert.AreEqual(TutorialStage.Shopping, Tutorial.Stage);
            Assert.IsTrue(Tutorial.IsRunning);
            Assert.IsNull(GameObject.Find("WelcomePage"));
            Assert.IsTrue(Find<DialogueUI>().IsOpen);
        }

        [UnityTest]
        public IEnumerator Upgrade_CostsMoney_BringsCustomers_AndIsSaved()
        {
            int customers = Game.CustomersPerDay;
            Game.CloseEarly();
            yield return new WaitForSeconds(0.4f);
            int money = Money.Balance;
            yield return Tap("ReportUpgradesButton");
            yield return new WaitForSeconds(0.4f);
            UpgradeItemUI sign = Object.FindObjectsByType<UpgradeItemUI>(FindObjectsSortMode.None)
                .Single(item => item.Upgrade.Id == "bigger_sign");
            int price = sign.Upgrade.GetLevel(1).price;
            yield return Pointer.Tap(Center(sign.transform.Find("BuyUpgradeButton")));
            yield return new WaitForSeconds(0.4f);
            yield return Tap("ConfirmButton");
            yield return null;
            Assert.AreEqual(money - price, Money.Balance);
            Assert.AreEqual(customers + 2, Game.CustomersPerDay);
            Assert.AreEqual(price, Find<DailyReportManager>().Today.upgradeExpenses);
            Assert.IsFalse(Find<ShopUpgradeManager>().TryPurchase(sign.Upgrade, 1), "Only once");

            yield return Reopen();
            Assert.AreEqual(customers + 2, Game.CustomersPerDay);
            Assert.AreEqual(3, Find<BusinessProgressionManager>().UnlockedRecipes.Count);
            Assert.AreEqual(10, Find<BusinessProgressionManager>().UnlockedIngredients.Count);
        }

        [UnityTest]
        public IEnumerator SaveFromBeforeTheEvaluation_StillLoads()
        {
            yield return null;
            yield return null;
            System.IO.File.WriteAllText(SaveFile.FilePath, @"{""version"":1,""money"":43300,""day"":2,""customersServed"":1,""phase"":1,
                ""orderIndex"":2,""rescuesUsed"":0,""tutorialStage"":3,""report"":{""day"":2,""customersServed"":1,""sandwichesSold"":1,
                ""revenue"":25000,""ingredientExpenses"":0,""stallFee"":0,""upgradeExpenses"":0,""gifts"":0},
                ""inventory"":[{""id"":""baguette"",""quantity"":3},{""id"":""pork"",""quantity"":7}],
                ""unlockedIngredients"":[],""unlockedRecipes"":[],""upgrades"":[]}");
            yield return LoadGame();
            Assert.AreEqual(43300, Money.Balance);
            Assert.AreEqual(GamePhase.Open, Game.Phase);
            Assert.AreEqual(0, Find<OrderEvaluator>().History.Count);
            Assert.AreEqual(0, Find<DailyReportManager>().Today.AverageScore);
            yield return ServeSomething();
            Assert.AreEqual(1, Find<OrderEvaluator>().History.Count);
        }

        private IEnumerator ServeSomething()
        {
            Assert.AreEqual(CookingResult.Success, Cooking.AddIngredient(Ingredient("pork")));
            Assert.AreEqual(CookingResult.Success, Cooking.CompleteOrder());
            yield return ContinueToNext();
        }

        [UnityTest]
        public IEnumerator DamagedSave_StartsANewGame()
        {
            yield return null;
            yield return null;
            SaveFile.Delete();
            System.IO.File.WriteAllText(SaveFile.FilePath, "not json");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unreadable save"));
            yield return LoadGame();
            Assert.AreEqual(TutorialStage.Welcome, Tutorial.Stage);
            Assert.AreEqual(1, Progress.CurrentDay);
            Assert.AreEqual(0, Inventory.GetQuantity(Find<IngredientShopManager>().Ingredients[0]));
        }
    }
}
