using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BanhMi.Tests
{
    /// <summary>The seventeen scenarios of the daily missions, played in the real scene.</summary>
    public class DailyMissionTests : GameplayTestBase
    {
        private DailyMissionManager missions;
        private OrderManager orders;
        private ReputationManager reputation;
        private ShopUpgradeManager upgrades;
        private DailyReportManager accounts;
        private readonly List<string> completed = new List<string>();
        private readonly List<string> claimed = new List<string>();
        private int generated;

        protected override IEnumerator StartState()
        {
            yield return base.StartState();
            FindSystems();
        }

        private void FindSystems()
        {
            missions = Object.FindFirstObjectByType<DailyMissionManager>();
            orders = Object.FindFirstObjectByType<OrderManager>();
            reputation = Object.FindFirstObjectByType<ReputationManager>();
            upgrades = Object.FindFirstObjectByType<ShopUpgradeManager>();
            accounts = Object.FindFirstObjectByType<DailyReportManager>();
            completed.Clear();
            claimed.Clear();
            generated = 0;
            missions.MissionCompleted += item => completed.Add(item.missionId);
            missions.MissionRewardClaimed += item => claimed.Add(item.missionId);
            missions.MissionsGenerated += day => generated++;
        }

        /// <summary>Waits for the automatic save, then starts the game again.</summary>
        private IEnumerator Reopen()
        {
            for (int i = 0; i < 3; i++) yield return null;
            yield return LoadGame();
            FindSystems();
        }

        private DailyMissionData DataOf(string id) => missions.GetData(new DailyMissionRuntimeData { missionId = id });

        /// <summary>Replaces today's random missions by known ones.</summary>
        private void Give(params string[] ids)
        {
            missions.Restore(new DailyMissionSaveData
            {
                day = Progress.CurrentDay,
                missions = ids.Select(id => new DailyMissionRuntimeData
                {
                    missionId = id, assignedDay = Progress.CurrentDay,
                    objectives = DataOf(id).Objectives.Select(item => new MissionObjectiveProgress { target = item.target }).ToList()
                }).ToList()
            });
            Assert.AreEqual(ids.Length, missions.Missions.Count);
        }

        private DailyMissionRuntimeData Get(string id) => missions.Missions.Single(item => item.missionId == id);

        private int Current(string id, int objective = 0) => Get(id).objectives[objective].current;

        private void Complete(string id)
        {
            foreach (MissionObjectiveProgress item in Get(id).objectives) item.current = item.target;
            Get(id).isCompleted = true;
        }

        private IEnumerator OpenScreen()
        {
            yield return Tap(Game.Phase == GamePhase.Open ? "MissionsButton" : "ReportMissionsButton");
            yield return new WaitForSeconds(0.3f);
        }

        private Transform Card(string id, int day = 1) => GameObject.Find($"Mission_{day}_{id}").transform;

        private static string CardText(Transform card, string field) =>
            card.GetComponentsInChildren<TMP_Text>().Single(item => item.name == field).text;

        // ---- generation

        [UnityTest]
        public IEnumerator Test01_ANewDay_GetsTheConfiguredMissions()
        {
            Assert.AreEqual(3, missions.Missions.Count);
            CollectionAssert.AreEqual(new[] { MissionDifficulty.Easy, MissionDifficulty.Medium, MissionDifficulty.Hard },
                missions.Missions.Select(item => missions.GetData(item).Difficulty));
            Assert.IsTrue(missions.Missions.All(item => item.assignedDay == 1 && !item.isCompleted && item.Progress == 0f));

            yield return OpenScreen();
            Assert.AreEqual("Ngày 1", TextOf("MissionsDay"));
            Assert.AreEqual("Đã xong 0/3 nhiệm vụ", TextOf("MissionsSummary"));
            Assert.AreEqual(3, Object.FindObjectsByType<MissionCardUI>(FindObjectsSortMode.None).Length);
            Assert.IsNull(GameObject.Find("MissionRewardsNote"));
            yield return Tap("CloseMissionsButton");
            yield return null;
            Assert.IsNull(GameObject.Find("MissionWindow"));
        }

        [UnityTest]
        public IEnumerator Test02_Reloading_KeepsTheMissions()
        {
            string[] before = missions.Missions.Select(item => item.missionId).ToArray();
            for (int i = 0; i < 2; i++)
            {
                yield return Reopen();
                CollectionAssert.AreEqual(before, missions.Missions.Select(item => item.missionId));
            }
            yield return OpenScreen();
            yield return Tap("CloseMissionsButton");
            missions.EnsureMissions();
            CollectionAssert.AreEqual(before, missions.Missions.Select(item => item.missionId));
            Assert.AreEqual(0, generated);
        }

        // ---- progress

        [UnityTest]
        public IEnumerator Test03_AServedOrder_MovesTheMission()
        {
            Give("first_customers");
            AddSlices(8);
            yield return ServeOrder();
            Assert.AreEqual(1, Current("first_customers"));
            yield return ContinueToNext();
            yield return OpenScreen();
            Assert.AreEqual("1/3 đơn đã xong", CardText(Card("first_customers"), "MissionProgressText"));
            Assert.AreEqual("Đang làm", CardText(Card("first_customers"), "MissionStatus"));
            yield return Tap("CloseMissionsButton");
            // Sending the next guest away is not a completed order.
            orders.CancelOrder();
            Assert.AreEqual(1, Current("first_customers"));
        }

        [UnityTest]
        public IEnumerator Test04and05_OnlyRealSales_CountAsEarnedMoney()
        {
            Give("daily_earnings");
            AddSlices(8);
            yield return ServeOrder();
            int paid = orders.CurrentOrder == null ? Game.LastPayment : 0;
            Assert.Greater(paid, 0);
            Assert.AreEqual(paid, Current("daily_earnings"));

            // Neither spending nor gifts nor a changed balance are sales.
            Assert.IsTrue(accounts.TryPayIngredients(5000));
            Assert.IsTrue(upgrades.TryPurchase(upgrades.Upgrades.Single(item => item.Id == "bigger_sign"), 1));
            accounts.ReceiveGift(30000);
            Money.Restore(500000);
            Assert.AreEqual(paid, Current("daily_earnings"));
        }

        [UnityTest]
        public IEnumerator Test06_Quality_IsTakenFromTheRealEvaluation()
        {
            Give("quality_matters", "perfect_sandwich", "no_complaints");
            // By hand, like a careful player.
            yield return ToastFor(4.3f);
            yield return SpreadEvenly("butter");
            yield return SpreadEvenly("pate");
            for (int i = 0; i < 3; i++) yield return DropOnBread("cha_lua", -220 + i * 200, 20);
            yield return CutSlices(42f);
            for (int i = 0; i < 4; i++) yield return Pointer.Drag(Center(GameObject.Find("SliceBowl")), OnBread(-240 + i * 160, -40));
            for (int i = 0; i < 2; i++) yield return DropOnBread("coriander", -120 + i * 240, 0);
            OrderData order = orders.CurrentOrder;
            yield return Tap("CompleteOrderButton");
            yield return WaitUntil(() => Progress.CustomersServed == 1);
            Assert.AreEqual(QualityRating.Excellent, order.Evaluation.rating);
            Assert.AreEqual(1, Current("quality_matters"));
            Assert.AreEqual(1, Current("perfect_sandwich"));
            CollectionAssert.AreEqual(new[] { "no_complaints" }, completed);

            yield return ContinueToNext();
            // Nothing toasted and nothing spread: a poor sandwich.
            yield return ServeOrder(false);
            Assert.AreEqual(1, Current("quality_matters"));
            Assert.AreEqual(1, Current("perfect_sandwich"));
        }

        [UnityTest]
        public IEnumerator Test07and08_RecipeAndCustomer_AreTakenFromTheOrder()
        {
            Give("grilled_pork_fans", "serve_worker", "recipe_variety");
            AddSlices(12);
            Assert.AreEqual("classic", orders.CurrentOrder.Recipe.Id);
            Assert.AreEqual("student", orders.CurrentOrder.Customer.Id);
            yield return ServeOrder();
            Assert.AreEqual(0, Current("grilled_pork_fans"));
            Assert.AreEqual(0, Current("serve_worker"));
            Assert.AreEqual(1, Current("recipe_variety"));
            yield return ContinueToNext();

            Assert.AreEqual("grilled_pork", orders.CurrentOrder.Recipe.Id);
            Assert.AreEqual("worker", orders.CurrentOrder.Customer.Id);
            Assert.AreEqual(0, Current("grilled_pork_fans"), "An order that is still open does not count");
            yield return ServeOrder();
            Assert.AreEqual(1, Current("grilled_pork_fans"));
            CollectionAssert.AreEquivalent(new[] { "serve_worker", "recipe_variety" }, completed);
        }

        [UnityTest]
        public IEnumerator Test09_BuyingAnUpgrade_CompletesItsMission()
        {
            Give("new_gear");
            UpgradeData sign = upgrades.Upgrades.Single(item => item.Id == "bigger_sign");
            Money.Restore(1000);
            Assert.IsFalse(upgrades.TryPurchase(sign, 1));
            Assert.AreEqual(0, Current("new_gear"), "A refused purchase does not count");
            Money.Restore(100000);
            Assert.IsTrue(upgrades.TryPurchase(sign, 1));
            CollectionAssert.AreEqual(new[] { "new_gear" }, completed);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SeveralObjectives_AreAllNeeded_AndTheLevelMissionFollowsTheReputation()
        {
            Give("full_day");
            AddSlices(4);
            yield return ServeOrder();
            Assert.AreEqual(1, Current("full_day"));
            Assert.AreEqual(Game.LastPayment, Current("full_day", 1));
            Assert.AreEqual(0, Current("full_day", 2), "Raw bread is not excellent");
            Assert.That(Get("full_day").Progress, Is.GreaterThan(0f).And.LessThan(1f));
            Assert.IsFalse(missions.TryClaim(Get("full_day")));

            Give("rising_star");
            Get("rising_star").objectives[0].target = 50;
            reputation.AddReward(48 - reputation.Points);
            Assert.AreEqual(48, Current("rising_star"));
            CollectionAssert.IsEmpty(completed);
            reputation.AddReward(2);
            CollectionAssert.AreEqual(new[] { "rising_star" }, completed);
        }

        // ---- rewards

        [UnityTest]
        public IEnumerator Test10_AReward_IsPaidOnce()
        {
            Give("recipe_variety", "first_customers");
            Complete("recipe_variety");
            int money = Money.Balance;
            int points = reputation.Points;
            int bread = Inventory.GetQuantity(Ingredient("baguette"));
            int revenue = accounts.Today.revenue;

            yield return OpenScreen();
            Vector2 claim = Center(Card("recipe_variety").Find("ClaimButton"));
            yield return Pointer.Tap(claim);
            yield return Pointer.Tap(claim);
            yield return Pointer.Tap(claim);
            yield return null;
            Assert.IsFalse(missions.TryClaim(Get("recipe_variety")));
            CollectionAssert.AreEqual(new[] { "recipe_variety" }, claimed);
            Assert.AreEqual(money + 10000, Money.Balance);
            Assert.AreEqual(points + 1, reputation.Points);
            Assert.AreEqual(bread + 3, Inventory.GetQuantity(Ingredient("baguette")));
            Assert.AreEqual(10000, accounts.Today.gifts);
            Assert.AreEqual(revenue, accounts.Today.revenue, "A reward is not a sale");
            Assert.AreEqual("Đã nhận thưởng", CardText(Card("recipe_variety"), "MissionStatus"));
            Assert.IsFalse(Card("recipe_variety").Find("ClaimButton").GetComponent<Button>().interactable);

            yield return Reopen();
            Assert.IsTrue(Get("recipe_variety").isRewardClaimed);
            Assert.IsFalse(missions.TryClaim(Get("recipe_variety")));
            Assert.AreEqual(money + 10000, Money.Balance);
            Assert.AreEqual(points + 1, reputation.Points);
        }

        [UnityTest]
        public IEnumerator Test11_AnIncompleteMission_PaysNothing()
        {
            Give("first_customers");
            Get("first_customers").objectives[0].current = 2;
            int money = Money.Balance;
            Assert.IsFalse(missions.TryClaim(Get("first_customers")));
            Assert.IsFalse(missions.TryClaim(null));
            Assert.IsFalse(missions.TryClaim(new DailyMissionRuntimeData { missionId = "first_customers", isCompleted = true }), "Not a mission of this game");
            yield return OpenScreen();
            yield return Pointer.Tap(Center(Card("first_customers").Find("ClaimButton")));
            Assert.AreEqual(money, Money.Balance);
            CollectionAssert.IsEmpty(claimed);
        }

        [UnityTest]
        public IEnumerator AListenerThatFails_DoesNotCostTheRestOfTheReward()
        {
            Give("recipe_variety");
            Complete("recipe_variety");
            int money = Money.Balance;
            int bread = Inventory.GetQuantity(Ingredient("baguette"));
            Money.BalanceChanged += _ => throw new System.InvalidOperationException("test");
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: test");
            Assert.IsTrue(missions.TryClaim(Get("recipe_variety")));
            Assert.AreEqual(money + 10000, Money.Balance);
            Assert.AreEqual(bread + 3, Inventory.GetQuantity(Ingredient("baguette")));
            Assert.AreEqual(1, reputation.Points);
            Assert.IsFalse(missions.TryClaim(Get("recipe_variety")));
            yield return null;
        }

        [UnityTest]
        public IEnumerator RewardPoints_CanRaiseTheLevel_AndTheMessagesCanBeClosed()
        {
            reputation.Restore(new ReputationData { points = 49 });
            Give("recipe_variety");
            Complete("recipe_variety");
            yield return OpenScreen();
            yield return Pointer.Tap(Center(Card("recipe_variety").Find("ClaimButton")));
            Assert.AreEqual(50, reputation.Points);
            yield return CloseNewRecipes(1);
            yield return WaitUntil(() => GameObject.Find("LevelUpContinueButton") != null);
            yield return new WaitForSeconds(0.4f);
            yield return Tap("LevelUpContinueButton");
            yield return null;
            yield return Tap("CloseMissionsButton");
            yield return null;
            Assert.IsNull(GameObject.Find("MissionWindow"));
            Assert.AreEqual(GamePhase.Open, Game.Phase);
        }

        // ---- days

        [UnityTest]
        public IEnumerator Test12and13_TheNextDay_BringsNewMissions_AndKeepsWaitingRewards()
        {
            string[] first = missions.Missions.Select(item => item.missionId).ToArray();
            Complete(first[0]);
            Game.CloseEarly();
            yield return new WaitForSeconds(0.4f);
            CollectionAssert.AreEqual(first, missions.Missions.Select(item => item.missionId), "The evening changes nothing");

            // On the report it can be claimed as well; here the player forgets it.
            Game.StartNextDay();
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, generated);
            Assert.AreEqual(3, missions.TodaysMissions.Count());
            Assert.IsTrue(missions.TodaysMissions.All(item => item.assignedDay == 2 && !item.isCompleted));
            CollectionAssert.IsEmpty(missions.TodaysMissions.Select(item => item.missionId).Intersect(first), "Other missions than yesterday");
            Assert.AreEqual(4, missions.Missions.Count, "Unfinished missions are gone, the waiting reward is not");

            yield return Reopen();
            Assert.AreEqual(4, missions.Missions.Count);
            DailyMissionRuntimeData old = missions.Missions[0];
            Assert.AreEqual(first[0], old.missionId);
            Assert.AreEqual(1, old.assignedDay);
            int money = Money.Balance;
            Assert.IsTrue(missions.TryClaim(old));
            Assert.AreEqual(money + missions.GetData(old).Reward.money, Money.Balance);

            Game.OpenForBusiness();
            Game.CloseEarly();
            Game.StartNextDay();
            Assert.IsFalse(missions.Missions.Contains(old));
            Assert.AreEqual(3, missions.Missions.Count);
        }

        [UnityTest]
        public IEnumerator Report_OffersTheReward_AndANewGameStartsOver()
        {
            Give("first_customers");
            Complete("first_customers");
            Game.CloseEarly();
            yield return new WaitForSeconds(0.5f);
            yield return OpenScreen();
            Assert.AreEqual("1 phần thưởng đang chờ bạn nhận", TextOf("MissionRewardsText"));
            int money = Money.Balance;
            yield return Pointer.Tap(Center(Card("first_customers").Find("ClaimButton")));
            Assert.AreEqual(money + 5000, Money.Balance);
            yield return Tap("CloseMissionsButton");
            yield return null;

            Game.StartNewGame();
            Assert.AreEqual(1, missions.Data.day);
            Assert.AreEqual(0, missions.Data.lastOrderId);
            Assert.AreEqual(3, missions.Missions.Count);
            Assert.AreEqual(0, missions.ClaimableCount);
        }

        // ---- saving

        [UnityTest]
        public IEnumerator Test14_Progress_SurvivesReopening()
        {
            Give("first_customers", "recipe_variety", "daily_earnings");
            AddSlices(8);
            yield return ServeOrder();
            int sales = Current("daily_earnings");
            yield return Reopen();
            Assert.AreEqual(1, Current("first_customers"));
            Assert.AreEqual(sales, Current("daily_earnings"));
            CollectionAssert.AreEqual(new[] { "classic" }, Get("recipe_variety").objectives[0].counted);

            AddSlices(8);
            yield return ServeOrder();
            Assert.AreEqual(2, Current("first_customers"));
            CollectionAssert.Contains(completed, "recipe_variety");
            yield return Reopen();
            Assert.IsTrue(Get("recipe_variety").CanClaim);
            yield return null;
            CollectionAssert.IsEmpty(completed, "Loading does not announce it again");
            StringAssert.DoesNotContain("nhiệm vụ", TextOf("NoticeCaption"), "The sign may only announce the next customer");
        }

        [UnityTest]
        public IEnumerator Test15_OlderSaves_GetMissions_AndKeepEverythingElse()
        {
            // The next scene must not be overwritten by the running game.
            Object.DestroyImmediate(Object.FindFirstObjectByType<SaveManager>());
            File.WriteAllText(SaveFile.FilePath, @"{""version"":1,""money"":100500,""day"":4,""customersServed"":1,""phase"":1,
                ""orderIndex"":17,""tutorialStage"":3,""report"":{""day"":4},""completedOrders"":16,
                ""inventory"":[{""id"":""baguette"",""quantity"":3},{""id"":""pork"",""quantity"":12}],
                ""reputation"":{""points"":42,""lastOrderId"":16},""unlockedRecipes"":[""egg"",""meatball""],
                ""shopUpgrades"":[{""upgradeId"":""bigger_sign"",""level"":1,""moneySpent"":60000}]}");
            yield return LoadGame();
            FindSystems();
            Assert.AreEqual(4, missions.Data.day);
            Assert.AreEqual(3, missions.Missions.Count);
            Assert.AreEqual(100500, Money.Balance);
            Assert.AreEqual(42, reputation.Points);
            Assert.AreEqual(12, Inventory.GetQuantity(Ingredient("pork")));
            Assert.AreEqual(6, Game.CustomersPerDay);
            Assert.AreEqual(1, upgrades.TotalUpgrades);
            string[] ids = missions.Missions.Select(item => item.missionId).ToArray();
            yield return Reopen();
            CollectionAssert.AreEqual(ids, missions.Missions.Select(item => item.missionId));

            // A file from the evening waits for the morning.
            Object.DestroyImmediate(Object.FindFirstObjectByType<SaveManager>());
            File.WriteAllText(SaveFile.FilePath, @"{""version"":1,""money"":100500,""day"":4,""customersServed"":4,""phase"":2,
                ""orderIndex"":20,""tutorialStage"":3,""report"":{""day"":4}}");
            yield return LoadGame();
            FindSystems();
            Assert.AreEqual(GamePhase.Report, Game.Phase);
            Assert.AreEqual(0, missions.Missions.Count);
            // Egg and meatball follow from the day and the orders of that file.
            yield return CloseNewRecipes(2);
            yield return OpenScreen();
            Assert.IsNotNull(GameObject.Find("NoMissions"));
            Game.StartNextDay();
            Assert.AreEqual(3, missions.Missions.Count);
        }

        [UnityTest]
        public IEnumerator Test16_ARepeatedEvent_CountsOnce_AlsoAfterLoading()
        {
            Give("first_customers", "daily_earnings");
            OrderData order = orders.CurrentOrder;
            AddSlices(4);
            yield return ServeOrder();
            int sales = Current("daily_earnings");
            void Repeat()
            {
                Assert.IsFalse(orders.CompleteOrder(order), "The order is closed");
                // Even when the event itself came twice.
                var method = typeof(DailyMissionManager).GetMethod("HandleOrderCompleted",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                method.Invoke(missions, new object[] { order, order.Evaluation });
                Assert.AreEqual(1, Current("first_customers"));
                Assert.AreEqual(sales, Current("daily_earnings"));
            }
            Repeat();
            yield return Reopen();
            Repeat();
        }

        [UnityTest]
        public IEnumerator Test17_ImpossibleMissions_AreNeverGiven()
        {
            string[] locked = { "egg", "meatball", "cold_cuts", "chicken", "special" };
            for (int i = 0; i < 60; i++)
            {
                Money.Restore(1000);
                Progress.Restore(20 + i, 0);
                missions.EnsureMissions();
                Assert.AreEqual(3, missions.Missions.Count);
                foreach (MissionObjective objective in missions.Missions.SelectMany(item => missions.GetData(item).Objectives))
                {
                    CollectionAssert.DoesNotContain(locked, objective.RequiredRecipeId);
                    CollectionAssert.DoesNotContain(new[] { "office", "reviewer" }, objective.RequiredCustomerId);
                    Assert.AreNotEqual(MissionObjectiveType.PurchaseUpgrades, objective.type, "No money for upgrades");
                    if (objective.type == MissionObjectiveType.CompleteOrders) Assert.LessOrEqual(objective.target, Game.RemainingCustomers);
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Notice_AppearsOnce_AndDoesNotBlockTheKitchen()
        {
            Give("serve_student");
            AddSlices(4);
            var notice = Object.FindFirstObjectByType<MissionNoticeUI>().GetComponent<CanvasGroup>();
            Assert.AreEqual(0f, notice.alpha);
            Assert.IsNull(GameObject.Find("MissionRewardsBadge"));
            yield return ServeOrder();
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(1f, notice.alpha, 0.01f);
            Assert.AreEqual("Bữa sáng cho Linh", TextOf("NoticeName"));
            Assert.IsFalse(notice.blocksRaycasts);
            Assert.IsNotNull(GameObject.Find("MissionRewardsBadge"));
            yield return ContinueToNext();
            // The next customer is news too, and waits for the first sign to leave.
            yield return WaitUntil(() => TextOf("NoticeName") == "Anh Tuấn");
            yield return new WaitForSeconds(0.5f);
            yield return WaitUntil(() => notice.alpha == 0f);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, notice.alpha);
        }
    }
}
