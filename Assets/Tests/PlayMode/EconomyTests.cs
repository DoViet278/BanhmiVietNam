using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    /// <summary>The loop from purchase to sale, day end and the next day.</summary>
    public class EconomyTests : GameplayTestBase
    {
        private DailyReportManager accounts;
        private OrderManager orders;

        protected override IEnumerator StartState()
        {
            accounts = Object.FindFirstObjectByType<DailyReportManager>();
            orders = Object.FindFirstObjectByType<OrderManager>();
            yield return base.StartState();
            AddSlices(20);
            Time.timeScale = 3f;
        }

        [TearDown]
        public void RestoreTime() => Time.timeScale = 1f;

        [UnityTest]
        public IEnumerator CorrectOrder_PaysTheFullPrice_AndNoIngredientsAreChargedAgain()
        {
            int balance = Money.Balance;
            int price = orders.CurrentOrder.Recipe.SellPrice;
            yield return ServeOrder();

            Assert.AreEqual(price, Game.LastPayment);
            Assert.AreEqual(balance + price, Money.Balance, "Only the sale changes the balance");
            Assert.AreEqual(price, accounts.Today.revenue);
            Assert.AreEqual(0, accounts.Today.ingredientExpenses);
            Assert.AreEqual(TestStock - 3, Inventory.GetQuantity(Ingredient("cha_lua")));
        }

        [UnityTest]
        public IEnumerator WrongOrder_PaysLess()
        {
            int price = orders.CurrentOrder.Recipe.SellPrice;
            yield return ServeOrder(false);
            Assert.Greater(Game.LastPayment, 0);
            Assert.Less(Game.LastPayment, price);
            StringAssert.Contains("Chưa đúng", TextOf("Toast/Message"));
        }

        [UnityTest]
        public IEnumerator Day_EndsAfterTheLastCustomer_AndStockCarriesOver()
        {
            int start = Money.Balance;
            for (int i = 0; i < Game.CustomersPerDay; i++)
            {
                Assert.AreEqual(GamePhase.Open, Game.Phase);
                Assert.AreEqual(Game.CustomersPerDay - i, Game.RemainingCustomers);
                yield return ServeOrder();
                yield return ContinueToNext();
            }
            yield return WaitUntil(() => Game.Phase == GamePhase.Report);

            DailyReport report = accounts.Today;
            Assert.AreEqual(Game.CustomersPerDay, report.customersServed);
            Assert.AreEqual(Game.CustomersPerDay, report.sandwichesSold);
            Assert.Greater(report.stallFee, 0);
            Assert.AreEqual(report.revenue - report.stallFee, report.NetProfit);
            Assert.AreEqual(start + report.NetProfit, Money.Balance);

            int pork = Inventory.GetQuantity(Ingredient("pork"));
            Game.StartNextDay();
            Assert.AreEqual(2, Progress.CurrentDay);
            Assert.AreEqual(0, Progress.CustomersServed);
            Assert.AreEqual(0, accounts.Today.revenue);
            Assert.AreEqual(pork, Inventory.GetQuantity(Ingredient("pork")));
            Assert.AreEqual(GamePhase.Preparing, Game.Phase);
        }

        [UnityTest]
        public IEnumerator Report_ShowsTheDay_AndLeadsToTheShop()
        {
            var shop = Object.FindFirstObjectByType<IngredientShopManager>();
            // The test stock fills the storage, so make room first.
            Assert.IsTrue(Inventory.TryConsume(Ingredient("chili"), 10));
            shop.Cart.Add(Ingredient("chili"), 10);
            Assert.AreEqual(PurchaseResult.Success, shop.Purchase());
            int spent = 10 * Ingredient("chili").PurchasePrice;
            yield return ServeOrder();
            int earned = Game.LastPayment;
            Game.CloseEarly();
            yield return new WaitForSeconds(0.9f);

            Assert.AreEqual("Kết quả ngày 1", TextOf("ReportTitle"));
            string values = TextOf("ReportValues");
            StringAssert.Contains("1\n1\n", values);
            StringAssert.Contains(MoneyFormat.Signed(earned), values);
            StringAssert.Contains(MoneyFormat.Signed(-spent), values);
            Assert.AreEqual(MoneyFormat.Signed(earned - spent - accounts.Today.stallFee), TextOf("NetProfit"));
            Assert.AreEqual(MoneyFormat.Vnd(Money.Balance), TextOf("RemainingMoney"));
            StringAssert.Contains("Pate 29".Replace(' ', '\u00A0'), TextOf("StockList"));

            yield return Tap("NextDayButton");
            yield return null;
            Assert.IsNull(GameObject.Find("ReportTitle"));
            Assert.IsNotNull(GameObject.Find("ShopTitle"), "The next day starts with shopping");
            yield return Tap("LeaveShopButton");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("Ngày 2", TextOf("TopBar/Day/Value"));
            Assert.AreEqual(GamePhase.Open, Game.Phase);
            Assert.IsTrue(Cooking.Sandwich.HasBread);
        }

        [UnityTest]
        public IEnumerator Bankruptcy_IsHelpedOnce_ThenTheGameIsOver()
        {
            IngredientData baguette = Ingredient("baguette");
            IngredientData pate = Ingredient("pate");
            yield return GoBroke();
            Assert.Greater(Money.Balance, 0, "A friend helps the first time");
            Assert.AreEqual(Money.Balance, accounts.Today.gifts);
            Assert.AreEqual(0, accounts.Today.NetProfit, "A gift is not profit");
            var dialogue = Object.FindFirstObjectByType<DialogueUI>();
            Assert.IsTrue(dialogue.IsOpen);
            for (int taps = 0; dialogue.IsOpen && taps < 10; taps++) yield return Tap("TapArea");

            Inventory.Add(baguette);
            Inventory.Add(pate);
            Assert.IsTrue(Game.OpenForBusiness());
            yield return GoBroke();
            Assert.AreEqual(0, Money.Balance);
            yield return new WaitForSeconds(0.9f);
            StringAssert.Contains("Phá sản", TextOf("QuestionTitle"));
            Assert.IsNull(GameObject.Find("CancelButton"));
            yield return Tap("ConfirmButton");
            yield return null;
            Assert.AreEqual(1, Progress.CurrentDay);
            Assert.Greater(Money.Balance, 0);
        }

        private IEnumerator GoBroke()
        {
            Game.CloseEarly();
            foreach (IngredientData item in Object.FindFirstObjectByType<IngredientShopManager>().Ingredients)
            {
                Inventory.TryConsume(item, Inventory.GetQuantity(item));
                if (item.PreparedForm != null) Inventory.TryConsume(item.PreparedForm, Inventory.GetQuantity(item.PreparedForm));
            }
            Money.TrySpend(Money.Balance);
            Game.StartNextDay();
            yield return null;
        }

        [UnityTest]
        public IEnumerator WithoutStockAndMoney_TheDayEndsEarly()
        {
            foreach (IngredientData item in Object.FindFirstObjectByType<IngredientShopManager>().Ingredients)
            {
                int keep = item.Id == "coriander" ? 1 : 0;
                Inventory.TryConsume(item, Inventory.GetQuantity(item) - keep);
            }
            Money.TrySpend(Money.Balance);
            yield return ServeOrder(false);
            // The small payment buys bread again, so take it away: nothing is left.
            Money.TrySpend(Money.Balance);
            yield return ContinueToNext();
            yield return WaitUntil(() => Game.Phase == GamePhase.Report);
            Assert.AreEqual(0, Money.Balance, "The stall fee never makes debts");
            Assert.AreEqual(0, accounts.Today.stallFee);
        }

        [UnityTest]
        public IEnumerator ClosingEarly_ReturnsTheUnsoldSandwich()
        {
            Cooking.AddIngredient(Ingredient("pork"));
            yield return Tap("SettingsButton");
            yield return new WaitForSeconds(0.6f);
            yield return Tap("CloseStallButton");
            yield return new WaitForSeconds(0.6f);
            yield return Tap("ConfirmButton");
            yield return null;
            Assert.AreEqual(GamePhase.Report, Game.Phase);
            Assert.AreEqual(TestStock, Inventory.GetQuantity(Ingredient("pork")));
            Assert.AreEqual(TestStock, Inventory.GetQuantity(Ingredient("baguette")));
            Assert.AreEqual(0, accounts.Today.customersServed);
        }
    }
}
