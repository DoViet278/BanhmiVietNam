using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BanhMi.Tests
{
    /// <summary>The fifteen scenarios of the shop upgrades, played in the real scene.</summary>
    public class ShopUpgradeTests : GameplayTestBase
    {
        private ShopUpgradeManager upgrades;
        private ReputationManager reputation;
        private BusinessProgressionManager progression;
        private DailyReportManager accounts;
        private readonly List<string> purchases = new List<string>();
        private int nextId = 7000;

        protected override IEnumerator StartState()
        {
            yield return base.StartState();
            FindSystems();
        }

        private void FindSystems()
        {
            upgrades = Object.FindFirstObjectByType<ShopUpgradeManager>();
            reputation = Object.FindFirstObjectByType<ReputationManager>();
            progression = Object.FindFirstObjectByType<BusinessProgressionManager>();
            accounts = Object.FindFirstObjectByType<DailyReportManager>();
            purchases.Clear();
            upgrades.UpgradePurchased += (upgrade, level) => purchases.Add(upgrade.Id + level);
        }

        private IEnumerator Reopen()
        {
            for (int i = 0; i < 3; i++) yield return null;
            yield return LoadGame();
            FindSystems();
        }

        private UpgradeData Get(string id) => upgrades.Upgrades.Single(item => item.Id == id);

        private bool Buy(string id) => upgrades.TryPurchase(Get(id), upgrades.GetLevel(Get(id)) + 1);

        /// <summary>Judges one order, so the reputation really changes and tells everyone.</summary>
        private void ReachReputation(int points, int score = 95)
        {
            var orders = Object.FindFirstObjectByType<OrderManager>();
            reputation.Restore(new ReputationData { points = points - (score >= 90 ? 5 : -2), highestLevel = 5, claimedLevels = { 1, 2, 3, 4, 5 } });
            var order = new OrderData(nextId++, orders.CurrentOrder.Customer, orders.CurrentOrder.Recipe);
            order.SetEvaluation(new QualityEvaluationResult
            {
                orderId = order.Id, score = score, rating = score >= 90 ? QualityRating.Excellent : QualityRating.Poor
            });
            Assert.IsTrue(reputation.RegisterOrder(order, order.Evaluation));
            Assert.AreEqual(points, reputation.Points);
        }

        /// <summary>Everything the second stage asks for.</summary>
        private void PrepareSecondStage()
        {
            Progress.Restore(3, 0);
            ReachReputation(50);
            Money.Restore(500000);
        }

        /// <summary>From the report of the day, like a player.</summary>
        private IEnumerator OpenScreen(UpgradeCategory tab)
        {
            if (Game.Phase == GamePhase.Open)
            {
                Game.CloseEarly();
                yield return new WaitForSeconds(0.4f);
            }
            yield return Tap("ReportUpgradesButton");
            yield return new WaitForSeconds(0.4f);
            yield return Tap("Tab_" + tab);
            yield return null;
        }

        private static Transform Card(string name) => GameObject.Find(name).transform;

        private static Vector2 BuyButton(string card) => Center(Card(card).Find("BuyUpgradeButton"));

        private static string CardText(string card, string field) => Card(card).Find(field).GetComponent<TMPro.TMP_Text>().text;

        [UnityTest]
        public IEnumerator Test01_BuyingWithEnoughMoney_Works()
        {
            int before = Money.Balance;
            Assert.AreEqual(UpgradeStatus.Available, upgrades.GetStatus(Get("bigger_sign")));
            Assert.IsTrue(Buy("bigger_sign"));
            Assert.AreEqual(1, upgrades.GetLevel(Get("bigger_sign")));
            Assert.AreEqual(before - 60000, Money.Balance);
            Assert.AreEqual(60000, upgrades.TotalMoneySpent);
            Assert.AreEqual(60000, accounts.Today.upgradeExpenses);
            CollectionAssert.AreEqual(new[] { "bigger_sign1" }, purchases);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test02_NotEnoughMoney_ChangesNothing()
        {
            Money.Restore(59999);
            Assert.AreEqual(UpgradeStatus.NotEnoughMoney, upgrades.GetStatus(Get("bigger_sign")));
            Assert.IsFalse(Buy("bigger_sign"));
            Assert.AreEqual(59999, Money.Balance);
            Assert.AreEqual(0, upgrades.GetLevel(Get("bigger_sign")));
            Assert.AreEqual(0, upgrades.TotalMoneySpent);
            Assert.AreEqual(0, accounts.Today.upgradeExpenses);
            CollectionAssert.IsEmpty(purchases);

            yield return OpenScreen(UpgradeCategory.Facilities);
            Money.Restore(1000);
            yield return Pointer.Tap(BuyButton("Upgrade_bigger_sign"));
            yield return null;
            Assert.IsNull(GameObject.Find("ConfirmButton"), "Only a hint, no question");
            Assert.AreEqual(1000, Money.Balance);
        }

        [UnityTest]
        public IEnumerator Test03_MaximumLevel_CannotBeExceeded()
        {
            Money.Restore(9000000);
            ReachReputation(100);
            Assert.IsTrue(Buy("chef_knife"));
            Assert.IsTrue(Buy("chef_knife"));
            int balance = Money.Balance;
            Assert.AreEqual(UpgradeStatus.MaxLevel, upgrades.GetStatus(Get("chef_knife")));
            Assert.IsFalse(Buy("chef_knife"));
            Assert.AreEqual(2, upgrades.GetLevel(Get("chef_knife")));
            Assert.AreEqual(balance, Money.Balance);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test04_MissingRequirements_BlockThePurchase()
        {
            Money.Restore(9000000);
            foreach (string id in new[] { "shop_stage", "decoration", "menu_board", "serving_counter" })
            {
                Assert.AreEqual(UpgradeStatus.RequirementsNotMet, upgrades.GetStatus(Get(id)), id);
                Assert.IsFalse(Buy(id), id);
            }
            Assert.IsTrue(Buy("faster_oven"));
            Assert.IsFalse(Buy("faster_oven"), "Level 2 needs a better shop");
            Assert.AreEqual(9000000 - 50000, Money.Balance);

            yield return OpenScreen(UpgradeCategory.Expansion);
            Assert.IsFalse(Card("Stage_2").Find("BuyUpgradeButton").GetComponent<Button>().interactable);
            StringAssert.Contains("50 danh tiếng", CardText("Stage_2", "UpgradeStatus"));
            StringAssert.Contains("ngày 3", CardText("Stage_2", "UpgradeStatus"));
        }

        [UnityTest]
        public IEnumerator Test05_RapidTaps_PayOnlyOnce()
        {
            Money.Restore(500000);
            yield return OpenScreen(UpgradeCategory.Equipment);
            int before = Money.Balance;
            yield return Pointer.Tap(BuyButton("Upgrade_chef_knife"));
            yield return new WaitForSeconds(0.4f);
            Button confirm = GameObject.Find("ConfirmButton").GetComponent<Button>();
            for (int i = 0; i < 5; i++) confirm.onClick.Invoke();
            yield return null;
            Assert.AreEqual(before - 45000, Money.Balance);
            CollectionAssert.AreEqual(new[] { "chef_knife1" }, purchases);

            // The same offer again, and a purchase started from inside another one.
            Assert.IsFalse(upgrades.TryPurchase(Get("chef_knife"), 1));
            bool nested = false;
            void BuyAgain(int balance) => nested |= upgrades.TryPurchase(Get("storage"), 1) || upgrades.TryPurchase(Get("waiting_area"), 1);
            Money.BalanceChanged += BuyAgain;
            Assert.IsTrue(Buy("storage"));
            Money.BalanceChanged -= BuyAgain;
            Assert.IsFalse(nested);
            Assert.AreEqual(before - 45000 - 40000, Money.Balance);
        }

        [UnityTest]
        public IEnumerator Test06_Effects_ReachTheGameplay()
        {
            Money.Restore(9000000);
            var shop = Object.FindFirstObjectByType<IngredientShopManager>();
            Assert.AreEqual(4, Game.CustomersPerDay);
            Assert.AreEqual(30, shop.StorageCapacity);
            Assert.IsTrue(Buy("bigger_sign"));
            Assert.IsTrue(Buy("storage"));
            Assert.AreEqual(6, Game.CustomersPerDay);
            Assert.AreEqual(45, shop.StorageCapacity);

            // The test stock is 30 of everything, so 15 more fit.
            shop.Cart.Add(Ingredient("pork"), 40);
            Assert.AreEqual(15, shop.Cart.GetQuantity(Ingredient("pork")));

            // Bread browns faster by exactly the shown amount.
            Assert.IsTrue(Buy("faster_oven"));
            yield return Pointer.Drag(Center(GameObject.Find("BreadWhole")), Center(GameObject.Find("Oven")));
            yield return new WaitForSeconds(0.3f);
            float heat = Toasting.HeatedSeconds;
            float start = Time.time;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(1.25f, (Toasting.HeatedSeconds - heat) / (Time.time - start), 0.06f);
        }

        [UnityTest]
        public IEnumerator Test07_SeveralUpgrades_AreAddedUp()
        {
            PrepareSecondStage();
            Assert.AreEqual(1f, upgrades.GetStat(ShopStat.CustomerPatience));
            Assert.IsTrue(Buy("waiting_area"));
            Assert.IsTrue(Buy("shop_stage"));
            Assert.IsTrue(Buy("waiting_area"));
            Assert.AreEqual(1.35f, upgrades.GetStat(ShopStat.CustomerPatience), 0.0001f);
            Assert.IsTrue(Buy("storage"));
            Assert.AreEqual(55, upgrades.GetWholeStat(ShopStat.StorageCapacity));

            // Asking and refreshing never adds anything.
            for (int i = 0; i < 5; i++) upgrades.CheckRequirements();
            Assert.AreEqual(55, upgrades.GetWholeStat(ShopStat.StorageCapacity));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test08_Loading_DoesNotApplyTwice()
        {
            Money.Restore(300000);
            Assert.IsTrue(Buy("bigger_sign"));
            Assert.IsTrue(Buy("storage"));
            int balance = Money.Balance;
            for (int i = 0; i < 2; i++)
            {
                yield return Reopen();
                Assert.AreEqual(balance, Money.Balance);
                Assert.AreEqual(6, upgrades.GetWholeStat(ShopStat.CustomersPerDay));
                Assert.AreEqual(45, upgrades.GetWholeStat(ShopStat.StorageCapacity));
                CollectionAssert.IsEmpty(purchases, "Loading is no purchase");
            }
            // The stock was not touched either.
            Assert.AreEqual(TestStock, Inventory.GetQuantity(Ingredient("pork")));
        }

        [UnityTest]
        public IEnumerator Test09_And_10_NewStage_ThroughTheUI_ChangesTheScene()
        {
            PrepareSecondStage();
            var background = GameObject.Find("StreetBackground").GetComponent<Image>();
            var counter = GameObject.Find("Counter").GetComponent<Image>();
            var stages = new List<ShopStageData>();
            upgrades.StageChanged += stages.Add;
            Assert.AreEqual("street_background", background.sprite.name);
            // Fifty points and the third day also bring two recipes.
            yield return CloseNewRecipes(2);

            yield return OpenScreen(UpgradeCategory.Expansion);
            int before = Money.Balance;
            Assert.AreEqual("Xe Bánh Mì Nhỏ", TextOf("ShopName"));
            yield return Pointer.Tap(BuyButton("Stage_2"));
            yield return new WaitForSeconds(0.4f);
            yield return Tap("ConfirmButton");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual("Xe Bánh Mì Mới", TextOf("SuccessName"));
            Assert.AreEqual(before - 120000, Money.Balance);
            Assert.AreEqual(2, upgrades.ShopLevel);
            Assert.AreEqual(ShopType.UpgradedCart, upgrades.Stage.Type);
            Assert.AreEqual(1, stages.Count);
            Assert.AreEqual("background_cart", background.sprite.name);
            Assert.AreEqual("counter_cart", counter.sprite.name);
            yield return Tap("SuccessContinueButton");
            yield return null;
            Assert.IsNull(GameObject.Find("SuccessName"));
            Assert.AreEqual("Xe Bánh Mì Mới", TextOf("ShopName"));

            var oven = Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(item => item.name == "Oven");
            Assert.IsTrue(Buy("faster_oven"));
            Assert.AreEqual("toaster_oven_2", oven.sprite.name);
            Assert.IsTrue(Buy("faster_oven"));
            Assert.AreEqual("toaster_oven_3", oven.sprite.name);
            var decoration = GameObject.Find("ShopDecoration").GetComponent<Image>();
            Assert.IsFalse(decoration.enabled);
            Assert.IsTrue(Buy("decoration"));
            Assert.IsTrue(decoration.enabled);

            // A new game starts with the old cart again.
            Game.StartNewGame();
            Assert.AreEqual("street_background", background.sprite.name);
            Assert.AreEqual("toaster_oven", oven.sprite.name);
            Assert.IsFalse(decoration.enabled);
        }

        [UnityTest]
        public IEnumerator Test11_Everything_IsSaved()
        {
            PrepareSecondStage();
            Assert.IsTrue(Buy("shop_stage"));
            Assert.IsTrue(Buy("faster_oven"));
            Assert.IsTrue(Buy("faster_oven"));
            int balance = Money.Balance;
            yield return Reopen();
            Assert.AreEqual(2, upgrades.ShopLevel);
            Assert.AreEqual(2, upgrades.GetLevel(Get("faster_oven")));
            Assert.AreEqual(120000 + 50000 + 120000, upgrades.TotalMoneySpent);
            Assert.AreEqual(3, upgrades.TotalUpgrades);
            Assert.AreEqual(balance, Money.Balance);
            Assert.AreEqual(50, reputation.Points);
            Assert.AreEqual(3, Progress.CurrentDay);
            Assert.AreEqual("background_cart", GameObject.Find("StreetBackground").GetComponent<Image>().sprite.name);
        }

        [UnityTest]
        public IEnumerator Test12_OlderSaves_KeepTheirUpgradeAndEverythingElse()
        {
            yield return null;
            yield return null;
            // As written by the recipe update: bought upgrades are only IDs. One of them no longer exists.
            File.WriteAllText(SaveFile.FilePath, @"{""version"":1,""money"":27800,""day"":3,""customersServed"":1,""phase"":1,
                ""orderIndex"":11,""tutorialStage"":3,""report"":{""day"":3},""completedOrders"":11,
                ""inventory"":[{""id"":""baguette"",""quantity"":3},{""id"":""pork"",""quantity"":64}],
                ""reputation"":{""points"":42},
                ""unlockedIngredients"":[""egg""],""unlockedRecipes"":[""egg""],""upgrades"":[""bigger_sign"",""better_cart""]}");
            yield return LoadGame();
            FindSystems();
            Assert.AreEqual(1, upgrades.GetLevel(Get("bigger_sign")));
            Assert.AreEqual(1, upgrades.TotalUpgrades);
            Assert.AreEqual(1, upgrades.ShopLevel);
            Assert.AreEqual(6, upgrades.GetWholeStat(ShopStat.CustomersPerDay));
            Assert.AreEqual(27800, Money.Balance);
            Assert.AreEqual(42, reputation.Points);
            Assert.IsTrue(progression.IsUnlocked(progression.FindRecipe("egg")));
            Assert.AreEqual(64, Inventory.GetQuantity(Ingredient("pork")), "More than fits, but nothing is thrown away");
            Assert.AreEqual(0, Object.FindFirstObjectByType<IngredientShopManager>().GetFreeSpace(Ingredient("pork")));
        }

        [UnityTest]
        public IEnumerator Test13_Reputation_OpensLevels_AndTheyStayOpen()
        {
            Money.Restore(9000000);
            var opened = new List<string>();
            upgrades.LevelUnlocked += (upgrade, level) => opened.Add(upgrade.Id + level);
            ReachReputation(29);
            Assert.AreEqual(UpgradeStatus.RequirementsNotMet, upgrades.GetStatus(Get("decoration")));
            ReachReputation(30);
            CollectionAssert.AreEqual(new[] { "decoration1" }, opened);
            ReachReputation(20, 40);
            Assert.AreEqual(UpgradeStatus.Available, upgrades.GetStatus(Get("decoration")), "Losing points does not lock it again");
            yield return Reopen();
            Assert.AreEqual(20, reputation.Points);
            Assert.AreEqual(UpgradeStatus.Available, upgrades.GetStatus(Get("decoration")));

            // The attraction works together with the reputation when the next day is planned.
            var effects = Object.FindFirstObjectByType<ReputationEffects>();
            int CountTwentyDays()
            {
                int sum = 0;
                for (int day = 1; day <= 20; day++)
                {
                    effects.PlanDay(day, 4);
                    sum += effects.ExtraCustomersToday;
                }
                return sum;
            }
            Assert.AreEqual(0, CountTwentyDays());
            Assert.IsTrue(Buy("decoration"));
            Assert.AreEqual(4, CountTwentyDays(), "5 % of 80 customers");
        }

        [UnityTest]
        public IEnumerator Test14_Recipes_OpenUpgrades()
        {
            Money.Restore(9000000);
            Assert.AreEqual(UpgradeStatus.RequirementsNotMet, upgrades.GetStatus(Get("menu_board")));
            Assert.IsTrue(progression.UnlockRecipe(progression.FindRecipe("egg")));
            Assert.AreEqual(UpgradeStatus.Available, upgrades.GetStatus(Get("menu_board")));
            Assert.IsTrue(Buy("menu_board"));
            Assert.AreEqual(1.05f, upgrades.GetStat(ShopStat.CustomerAttraction), 0.0001f);
            yield return CloseNewRecipes(1);
        }

        [UnityTest]
        public IEnumerator Test15_TheScreen_FollowsTheMoney()
        {
            yield return OpenScreen(UpgradeCategory.Facilities);
            Money.Restore(10000);
            Assert.AreEqual(MoneyFormat.Vnd(10000), TextOf("UpgradeBalance"));
            StringAssert.Contains("Còn thiếu " + MoneyFormat.Vnd(50000), CardText("Upgrade_bigger_sign", "UpgradeStatus"));
            Money.Add(60000);
            Assert.AreEqual(MoneyFormat.Vnd(70000), TextOf("UpgradeBalance"));
            Assert.AreEqual("Nâng cấp được rồi!", CardText("Upgrade_bigger_sign", "UpgradeStatus"));

            yield return Pointer.Tap(BuyButton("Upgrade_bigger_sign"));
            yield return new WaitForSeconds(0.4f);
            yield return Tap("CancelButton");
            yield return null;
            Assert.AreEqual(70000, Money.Balance, "Cancelled");
            yield return Tap("CloseUpgradesButton");
            yield return null;
            Assert.IsNull(GameObject.Find("ShopName"));
        }
    }
}
