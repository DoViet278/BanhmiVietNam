using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    /// <summary>The reputation inside the real game: orders, rewards, customers, windows and saving.</summary>
    public class ReputationTests : GameplayTestBase
    {
        private const int SecondLevelGift = 20000;

        private ReputationManager reputation;
        private ReputationRewardManager rewards;
        private OrderManager orders;
        private int nextId;

        protected override IEnumerator StartState()
        {
            yield return base.StartState();
            FindSystems();
            nextId = 1000;
        }

        private void FindSystems()
        {
            reputation = Object.FindFirstObjectByType<ReputationManager>();
            rewards = Object.FindFirstObjectByType<ReputationRewardManager>();
            orders = Object.FindFirstObjectByType<OrderManager>();
        }

        private IEnumerator Reopen()
        {
            for (int i = 0; i < 3; i++) yield return null;
            yield return LoadGame();
            FindSystems();
        }

        /// <summary>Counts an order with a given score, as if it had just been judged and paid.</summary>
        private OrderData Rate(int score, CustomerData customer = null)
        {
            var order = new OrderData(nextId++, customer != null ? customer : orders.CurrentOrder.Customer, orders.CurrentOrder.Recipe);
            QualityRating rating = score >= 90 ? QualityRating.Excellent : score >= 75 ? QualityRating.Good
                : score >= 50 ? QualityRating.Average : QualityRating.Poor;
            order.SetEvaluation(new QualityEvaluationResult { orderId = order.Id, score = score, rating = rating });
            Assert.IsTrue(reputation.RegisterOrder(order, order.Evaluation));
            return order;
        }

        private void StartWith(int points) => reputation.Restore(new ReputationData { points = points });

        [UnityTest]
        public IEnumerator Test01to03_Points_FollowTheRating()
        {
            yield return null;
            StartWith(10);
            Rate(95);
            Assert.AreEqual(15, reputation.Points);
            Rate(80);
            Assert.AreEqual(18, reputation.Points);
            Rate(60);
            Assert.AreEqual(19, reputation.Points);
            Rate(20);
            Assert.AreEqual(17, reputation.Points);
            Assert.AreEqual(19, reputation.Data.lifetimeEarned, "Losses do not reduce what was earned");
            StartWith(1);
            Rate(20);
            Assert.AreEqual(0, reputation.Points, "Never below zero");
        }

        [UnityTest]
        public IEnumerator Test04and05_Milestone_RaisesTheLevel_AndPaysOnce()
        {
            StartWith(48);
            var log = new List<string>();
            reputation.LevelChanged += change => log.Add($"level {change.OldLevel}>{change.NewLevel}");
            reputation.MilestoneReached += (level, data) => log.Add("milestone " + level);
            rewards.RewardClaimed += (level, data) => log.Add("reward " + level);
            rewards.ContentUnlocked += unlock => log.Add(unlock.id);
            int balance = Money.Balance;
            Assert.IsFalse(rewards.IsUnlocked("customer_office"));
            Rate(95);
            Assert.AreEqual(2, reputation.Level);
            Assert.AreEqual(balance + SecondLevelGift, Money.Balance);
            Assert.IsTrue(rewards.IsUnlocked("customer_office"));
            Assert.IsTrue(rewards.IsUnlocked("recipe_cold_cuts"));
            Assert.IsFalse(rewards.IsUnlocked("recipe_chicken"));

            // Down and up again: the level follows the points, the reward does not come back.
            Rate(20);
            Rate(20);
            Assert.AreEqual(1, reputation.Level);
            Assert.AreEqual(2, reputation.HighestLevel);
            Assert.IsTrue(rewards.IsUnlocked("customer_office"), "Unlocked things stay");
            Rate(95);
            Assert.AreEqual(2, reputation.Level);
            Assert.AreEqual(balance + SecondLevelGift, Money.Balance);
            CollectionAssert.AreEqual(new[] { "level 1>2", "reward 2", "customer_office", "recipe_cold_cuts", "milestone 2", "level 2>1", "level 1>2" }, log);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test06_TheSameOrder_CountsOnce_AlsoAfterLoading()
        {
            AddSlices(4);
            OrderData served = orders.CurrentOrder;
            yield return ServeOrder();
            int points = reputation.Points;
            Assert.Greater(points, 0, "A real order went through the real event");
            Assert.AreEqual(points, reputation.GetChange(served.Id));
            Assert.IsFalse(reputation.RegisterOrder(served, served.Evaluation));
            Assert.AreEqual(points, reputation.Points);
            yield return Reopen();
            Assert.IsFalse(reputation.RegisterOrder(served, served.Evaluation));
            Assert.AreEqual(points, reputation.Points);
            Assert.AreEqual(1, reputation.Data.history.Count);
        }

        [UnityTest]
        public IEnumerator Test07_Reopening_KeepsEverything_AndPaysNothingAgain()
        {
            StartWith(148);
            reputation.Data.highestLevel = 2;
            reputation.TryClaim(2);
            Rate(95);
            int balance = Money.Balance;
            Rate(20);
            string before = JsonUtility.ToJson(reputation.Data);
            yield return Reopen();
            Assert.AreEqual(before, JsonUtility.ToJson(reputation.Data));
            Assert.AreEqual(151, reputation.Points);
            Assert.AreEqual(3, reputation.Level);
            Assert.AreEqual(balance, Money.Balance);
            Assert.IsNull(GameObject.Find("LevelUpTitle"));
            Assert.AreEqual("151/300", TextOf("ReputationPoints"));
            Assert.AreEqual("Quán Đông Khách", TextOf("ReputationLevel"));
            Rate(95);
            Assert.AreEqual(balance, Money.Balance);
        }

        [UnityTest]
        public IEnumerator Test08_OldSave_StartsAtZero_AndStaysPlayable()
        {
            for (int i = 0; i < 3; i++) yield return null;
            System.IO.File.WriteAllText(SaveFile.FilePath, @"{""version"":1,""money"":43300,""day"":2,""customersServed"":1,""phase"":1,
                ""orderIndex"":5,""rescuesUsed"":0,""tutorialStage"":3,""report"":{""day"":2},
                ""inventory"":[{""id"":""baguette"",""quantity"":3},{""id"":""pork"",""quantity"":7}],
                ""unlockedIngredients"":[],""unlockedRecipes"":[],""upgrades"":[]}");
            yield return LoadGame();
            FindSystems();
            Assert.AreEqual(43300, Money.Balance);
            Assert.AreEqual(0, reputation.Points);
            Assert.AreEqual(1, reputation.Level);
            Assert.AreEqual("0/50", TextOf("ReputationPoints"));
            Assert.AreEqual(4, Game.CustomersPerDay);
            Cooking.AddIngredient(Ingredient("pork"));
            Cooking.CompleteOrder();
            yield return ContinueToNext();
            Assert.AreEqual(6, reputation.Data.lastOrderId, "The first order after the update is counted");
        }

        [UnityTest]
        public IEnumerator Test09_SkippingLevels_PaysEveryReward()
        {
            CustomerData star = Object.Instantiate(orders.CurrentOrder.Customer);
            typeof(CustomerData).GetField("reputationInfluence", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(star, 62f);
            int balance = Money.Balance;
            Rate(95, star);
            Assert.AreEqual(310, reputation.Points);
            Assert.AreEqual(4, reputation.Level);
            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, reputation.Data.claimedLevels);
            Assert.AreEqual(balance + 20000 + 40000 + 60000, Money.Balance);

            // One screen tells about all of them.
            Game.CloseEarly();
            yield return new WaitForSeconds(3f);
            Assert.AreEqual("Quán Ruột Khu Phố", TextOf("NewLevel"));
            Assert.AreEqual("Từ Quán Mới Mở", TextOf("OldLevel"));
            string text = TextOf("LevelUpRewardText");
            foreach (string part in new[] { "20.000đ", "40.000đ", "60.000đ", "Chị Mai", "Anh Khoa", "Công thức: Bánh mì gà" }) StringAssert.Contains(part, text);
        }

        [UnityTest]
        public IEnumerator Test10_Bar_AndNote_FollowTheOrder()
        {
            Assert.AreEqual("0/50", TextOf("ReputationPoints"));
            Rate(95);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual("5/50", TextOf("ReputationPoints"));
            Assert.AreEqual("Xuất sắc: +5 danh tiếng", TextOf("ReputationNoteText"));
            Assert.AreEqual(1f, GameObject.Find("ReputationNote").GetComponent<CanvasGroup>().alpha, 0.01f);
            Assert.AreEqual(0.1f, ((RectTransform)GameObject.Find("ReputationProgress").transform).anchorMax.x, 0.001f);
            Rate(10);
            Assert.AreEqual("Chưa đạt: -2 danh tiếng", TextOf("ReputationNoteText"));
            yield return new WaitForSeconds(2.8f);
            Assert.AreEqual(0f, GameObject.Find("ReputationNote").GetComponent<CanvasGroup>().alpha);
        }

        [UnityTest]
        public IEnumerator Test11_HighestLevel_ShowsNoFurtherGoal()
        {
            StartWith(498);
            Rate(95);
            Assert.AreEqual(5, reputation.Level);
            Assert.IsNull(reputation.NextLevelData);
            Rate(95);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual("508 điểm", TextOf("ReputationPoints"));
            Assert.AreEqual(1f, ((RectTransform)GameObject.Find("ReputationProgress").transform).anchorMax.x);
            // The second message waits behind the level-up screen, which follows the result of a real order.
            yield return CloseNewRecipes(1);
            yield return Tap("ReputationButton");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual("Tối đa", TextOf("DetailsPercent"));
            Assert.AreEqual("Quán đã đạt cấp cao nhất!", TextOf("DetailsNext"));
        }

        [UnityTest]
        public IEnumerator Test12_MoreCustomers_ComeFromTheNextDay_AndTheQueueStaysStable()
        {
            // Closing early costs a point, which must not cost the level here.
            StartWith(510);
            Assert.AreEqual(4, Game.CustomersPerDay, "Today was already planned");
            Game.CloseEarly();
            Game.StartNextDay();
            Assert.AreEqual(6, Game.CustomersPerDay);
            Assert.AreEqual("0/6", TextOf("CustomersServed/Value"));
            yield return CloseNewRecipes(2);
            foreach (IngredientData item in Object.FindFirstObjectByType<IngredientShopManager>().Ingredients) Inventory.Add(item, 10);
            Game.OpenForBusiness();
            StartWith(0);
            Assert.AreEqual(6, Game.CustomersPerDay, "Losing the level sends nobody away");
            yield return Reopen();
            Assert.AreEqual(6, Game.CustomersPerDay);

            Time.timeScale = 4f;
            for (int i = 0; i < 6; i++)
            {
                Assert.AreEqual(GamePhase.Open, Game.Phase, "Customer " + (i + 1));
                AddSlices(4);
                yield return ServeOrder();
                yield return ContinueToNext();
            }
            Time.timeScale = 1f;
            Assert.AreEqual(GamePhase.Report, Game.Phase);
            Game.StartNextDay();
            Assert.AreEqual(4, Game.CustomersPerDay);
        }

        [UnityTest]
        public IEnumerator LevelUp_IsShownAfterTheResult_AndTheGameGoesOn()
        {
            StartWith(49);
            AddSlices(8);
            yield return ServeOrder();
            Assert.AreEqual(2, reputation.Level);
            yield return WaitUntil(() => Game.IsShowingResult);
            Assert.IsNull(GameObject.Find("LevelUpTitle"), "One window after the other");
            StringAssert.Contains("Danh tiếng: +", TextOf("RewardDetails"));
            yield return new WaitForSeconds(0.3f);
            yield return Tap("ContinueButton");
            yield return new WaitForSeconds(1f);
            Assert.AreEqual("Quán Được Chú Ý", TextOf("NewLevel"));
            float waited = orders.CurrentOrder.PreparationSeconds;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(waited, orders.CurrentOrder.PreparationSeconds, "The next customer does not lose patience meanwhile");

            yield return Tap("LevelUpContinueButton");
            yield return new WaitForSeconds(0.3f);
            Assert.IsNull(GameObject.Find("LevelUpTitle"));
            Assert.AreEqual(waited, orders.CurrentOrder.PreparationSeconds, "The new recipe of this level comes next");
            yield return CloseNewRecipes(1);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(orders.CurrentOrder.PreparationSeconds, waited);
            yield return PrepareBread();
        }

        [UnityTest]
        public IEnumerator LevelUp_WithTheLastCustomer_LeavesTheReportUsable()
        {
            StartWith(49);
            Progress.Restore(1, 3);
            AddSlices(4);
            yield return ServeOrder();
            yield return ContinueToNext();
            Assert.AreEqual(GamePhase.Report, Game.Phase);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(SecondLevelGift, Object.FindFirstObjectByType<DailyReportManager>().Today.gifts, "A gift, not profit");
            yield return Tap("LevelUpContinueButton");
            yield return CloseNewRecipes(1);
            yield return Tap("NextDayButton");
            yield return null;
            Assert.AreEqual(2, Progress.CurrentDay);
        }

        [UnityTest]
        public IEnumerator NewCustomers_ComeOnlyAfterTheirLevel()
        {
            HashSet<string> Visitors()
            {
                // Plan the day again, as every morning does. Nobody who was here today comes twice.
                Object.FindFirstObjectByType<CustomerVisitPlanner>().Clear();
                var seen = new HashSet<string>();
                for (int i = 0; i < 10; i++)
                {
                    orders.StartNextOrder();
                    if (orders.CurrentOrder.Customer.IsPersistent) seen.Add(orders.CurrentOrder.Customer.Id);
                }
                return seen;
            }
            Object.FindFirstObjectByType<RegularCustomerManager>().ResetProgress();
            orders.ResetSequence();
            CollectionAssert.AreEquivalent(new[] { "student", "worker", "auntie" }, Visitors());
            StartWith(50);
            CollectionAssert.AreEquivalent(new[] { "office" }, Visitors());
            StartWith(300);
            CollectionAssert.AreEquivalent(new[] { "reviewer" }, Visitors());
            yield return null;
        }

        [UnityTest]
        public IEnumerator Remarks_FollowTheRealReputation()
        {
            var effects = Object.FindFirstObjectByType<ReputationEffects>();
            OrderData Visitor(int id) => new OrderData(id, orders.CurrentOrder.Customer, orders.CurrentOrder.Recipe);
            Assert.IsNull(effects.GetRemark(Visitor(2)), "Nobody knows a new shop");
            StartWith(160);
            Assert.IsNull(effects.GetRemark(Visitor(3)), "Not everybody mentions it");
            CollectionAssert.Contains(reputation.LevelData.customerRemarks, effects.GetRemark(Visitor(2)));
            Rate(20);
            CollectionAssert.Contains(reputation.Config.DoubtfulRemarks.ToArray(), effects.GetRemark(Visitor(2)));
            Rate(95);
            CollectionAssert.Contains(reputation.LevelData.customerRemarks, effects.GetRemark(Visitor(2)), "Good work repairs the name");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SendingACustomerAway_CostsALittle_Once()
        {
            StartWith(10);
            yield return Tap("SettingsButton");
            yield return new WaitForSeconds(0.4f);
            yield return Tap("CloseStallButton");
            yield return new WaitForSeconds(0.4f);
            StringAssert.Contains("-1 danh tiếng", TextOf("QuestionText"));
            yield return Tap("ConfirmButton");
            yield return null;
            Assert.AreEqual(9, reputation.Points);
            Assert.AreEqual(ReputationReason.OrderCancelled, reputation.Data.history[0].reason);
            Game.CloseEarly();
            Assert.AreEqual(9, reputation.Points);
        }

        [UnityTest]
        public IEnumerator Details_ShowLockedRewardsAsLocked_AndRestartingClearsEverything()
        {
            StartWith(48);
            Rate(95);
            yield return CloseNewRecipes(1);
            yield return Tap("ReputationButton");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual("53/150", TextOf("DetailsPoints"));
            Assert.AreEqual("35%", TextOf("DetailsPercent"));
            Assert.AreEqual("Còn 97 điểm nữa để thành Quán Đông Khách", TextOf("DetailsNext"));
            Assert.IsNull(GameObject.Find("Level2/Lock"));
            Assert.IsNotNull(GameObject.Find("Level2/Done"));
            Assert.IsNotNull(GameObject.Find("Level3/Lock"));
            Assert.IsNull(GameObject.Find("Level3/Done"));
            StringAssert.StartsWith("Đã mở: ", TextOf("Level2/LevelReward"));
            StringAssert.StartsWith("Phần thưởng: ", TextOf("Level3/LevelReward"));
            yield return Tap("CloseReputationButton");
            yield return null;
            Assert.IsNull(GameObject.Find("DetailsPoints"));

            Game.StartNewGame();
            yield return null;
            Assert.AreEqual(0, reputation.Points);
            Assert.IsEmpty(reputation.Data.claimedLevels);
            Assert.AreEqual("0/50", TextOf("ReputationPoints"));
        }
    }
}
