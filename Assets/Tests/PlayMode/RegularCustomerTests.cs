using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    /// <summary>The twenty scenarios of the regular customers, played in the real scene.</summary>
    public class RegularCustomerTests : GameplayTestBase
    {
        private RegularCustomerManager regulars;
        private CustomerVisitPlanner planner;
        private OrderManager orders;
        private BusinessProgressionManager progression;
        private MissionRewardManager rewards;
        private readonly List<string> news = new List<string>();

        protected override IEnumerator StartState()
        {
            yield return base.StartState();
            FindSystems();
        }

        private void FindSystems()
        {
            regulars = Object.FindFirstObjectByType<RegularCustomerManager>();
            planner = Object.FindFirstObjectByType<CustomerVisitPlanner>();
            orders = Object.FindFirstObjectByType<OrderManager>();
            progression = Object.FindFirstObjectByType<BusinessProgressionManager>();
            rewards = Object.FindFirstObjectByType<MissionRewardManager>();
            news.Clear();
            regulars.CustomerDiscovered += customer => news.Add("new " + customer.Id);
            regulars.CustomerReturned += customer => news.Add("back " + customer.Id);
            regulars.LevelChanged += change => news.Add($"level {change.OldLevel}-{change.NewLevel}");
            regulars.RewardClaimed += (_, level) => news.Add("reward " + level);
            regulars.FavoriteDiscovered += (_, recipe) => news.Add("favorite " + recipe.Id);
            regulars.PreferenceDiscovered += (_, taste) => news.Add("taste " + taste.ingredient.Id);
        }

        private IEnumerator Reopen()
        {
            for (int i = 0; i < 3; i++) yield return null;
            yield return LoadGame();
            FindSystems();
        }

        private CustomerData Guest(string id) => regulars.Config.Find(id);
        private CustomerRuntimeData Record(string id) => regulars.GetRecord(Guest(id));

        /// <summary>Lets one customer order right now, like the plan of a day would.</summary>
        private OrderData Visit(string guest, string recipe = "classic", params string[] requests)
        {
            int next = orders.CurrentOrder != null ? orders.ResumeIndex + 1 : orders.ResumeIndex;
            planner.Restore(new VisitPlan
            {
                day = Progress.CurrentDay, firstIndex = next,
                visits = { new PlannedVisit { customerId = guest, recipeId = recipe, requests = requests.ToList() } }
            });
            orders.StartNextOrder();
            return orders.CurrentOrder;
        }

        private OrderData Finish(QualityRating rating)
        {
            OrderData order = orders.CurrentOrder;
            int[] scores = { 20, 60, 80, 95 };
            order.SetEvaluation(new QualityEvaluationResult
            {
                orderId = order.Id, score = scores[(int)rating], rating = rating, reward = new OrderReward { price = 20000, basePayment = 20000 }
            });
            Assert.IsTrue(orders.CompleteOrder(order));
            return order;
        }

        private void Meet(string guest, int visits, QualityRating rating = QualityRating.Good, string recipe = "spicy")
        {
            for (int i = 0; i < visits; i++)
            {
                Visit(guest, recipe);
                Finish(rating);
            }
        }

        private void SetPoints(string guest, int points)
        {
            if (Record(guest) == null) Visit(guest);
            Record(guest).points = points;
            Record(guest).highestLevel = Mathf.Max(Record(guest).highestLevel, regulars.Config.GetLevelFor(points));
        }

        private CustomerCardUI Card(string id) => Object.FindObjectsByType<CustomerCardUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(card => card.Customer != null && card.Customer.Id == id);

        private IEnumerator OpenPage(string id)
        {
            yield return Tap("CustomerBookButton");
            yield return new WaitForSeconds(0.3f);
            yield return Pointer.Tap(Center(Card(id)));
            yield return null;
            Assert.IsNotNull(GameObject.Find("CustomerPageName"));
        }

        [UnityTest]
        public IEnumerator Test01_FirstVisit_DiscoversTheCustomerOnce()
        {
            // The first customer of the game already stands at the counter.
            Assert.AreEqual("student", orders.CurrentOrder.Customer.Id);
            CustomerRuntimeData record = Record("student");
            Assert.AreEqual(1, record.totalVisits);
            Assert.AreEqual(1, record.firstVisitDay);
            Assert.AreEqual(1, regulars.DiscoveredCount);
            Assert.IsNull(Record("worker"));
            Visit("worker");
            CollectionAssert.AreEqual(new[] { "new worker" }, news);
            Assert.AreEqual(2, regulars.DiscoveredCount);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test02and03_ReturningCustomers_KeepTheirIdentity_AndVisitsAreCounted()
        {
            CustomerRuntimeData record = Record("student");
            Meet("student", 2);
            Assert.AreSame(record, Record("student"));
            Assert.AreEqual(3, record.totalVisits);
            Assert.AreEqual(2, record.completedOrders);
            Assert.AreEqual(2, record.satisfiedOrders);
            Assert.AreEqual(40000, record.moneySpent);
            Assert.AreEqual(1, regulars.DiscoveredCount);
            CollectionAssert.AreEqual(new[] { "back student", "back student" }, news.Where(item => item.EndsWith("student")));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test04and08_KnownWishes_AreInTheOrder_AndCanBeCooked()
        {
            OrderData order = Visit("student", "spicy", "cucumber_slice", "chili");
            Assert.AreEqual(2, order.Requests.Count);
            Assert.IsFalse(order.Ingredients.Any(item => item.ingredient.Id == "chili"));
            Assert.IsTrue(order.Recipe.Ingredients.Any(item => item.ingredient.Id == "chili"), "The recipe stays as it is");
            int Slices(IEnumerable<RecipeIngredient> content) => content.Where(item => item.ingredient.Id == "cucumber_slice").Sum(item => item.quantity);
            Assert.AreEqual(Slices(order.Recipe.Ingredients) + 1, Slices(order.Ingredients));
            StringAssert.Contains("nhớ khỏi bỏ ớt, thêm", regulars.GetOrderLine(order), "The refusal comes first");
            StringAssert.Contains("khỏi bỏ ớt", TextOf("OrderLine"));

            AddSlices(12);
            yield return ServeOrder();
            QualityEvaluationResult result = order.Evaluation;
            Assert.AreEqual(0, result.mistakes.Count(item => item.criterion == QualityCriterionId.IngredientAccuracy
                || item.criterion == QualityCriterionId.Quantity), "Exactly what was asked for");
            Assert.IsTrue(RelationshipRules.RespectsRequests(order, result));
        }

        [UnityTest]
        public IEnumerator Test04b_IgnoringAWish_IsNoticed()
        {
            OrderData order = Visit("student", "spicy", "chili");
            AddSlices(12);
            foreach (RecipeIngredient item in order.Recipe.Ingredients)
            {
                for (int i = 0; i < item.quantity; i++) Cooking.AddIngredient(item.ingredient);
            }
            Cooking.CompleteOrder();
            yield return WaitUntil(() => Game.IsShowingResult);
            Assert.IsFalse(RelationshipRules.RespectsRequests(order, order.Evaluation));
            Assert.IsTrue(order.Evaluation.mistakes.Any(item => item.code == FeedbackCode.IngredientUnwanted && item.ingredientId == "chili"));
        }

        [UnityTest]
        public IEnumerator Test05_UnknownPreferences_StayHidden()
        {
            Meet("student", 1);
            yield return OpenPage("student");
            StringAssert.Contains("???", GameObject.Find("CustomerTaste0").GetComponentInChildren<TMPro.TMP_Text>().text);
            StringAssert.Contains("???", GameObject.Find("CustomerTaste1").GetComponentInChildren<TMPro.TMP_Text>().text);
            Meet("student", 2);
            yield return null;
            Assert.AreEqual("egg", Record("student").favoriteRecipeId);
            Assert.AreEqual(2, regulars.GetLevel(Guest("student")));
            CollectionAssert.AreEqual(new[] { "cucumber_slice" }, Record("student").knownIngredients);
            CollectionAssert.IsSubsetOf(new[] { "favorite egg", "taste cucumber_slice" }, news);
            StringAssert.StartsWith("Món ruột: bánh mì", GameObject.Find("CustomerTaste0").GetComponentInChildren<TMPro.TMP_Text>().text);
            StringAssert.DoesNotContain("???", GameObject.Find("CustomerTaste0").GetComponentInChildren<TMPro.TMP_Text>().text);
            StringAssert.DoesNotContain("???", GameObject.Find("CustomerTaste1").GetComponentInChildren<TMPro.TMP_Text>().text);
            StringAssert.Contains("???", GameObject.Find("CustomerTaste2").GetComponentInChildren<TMPro.TMP_Text>().text);
        }

        /// <summary>The orders of returning customers on many mornings.</summary>
        private List<CustomerVisit> PlanDays(int count, int firstDay = 10)
        {
            var visits = new List<CustomerVisit>();
            for (int i = 0; i < count; i++)
            {
                Progress.Restore(firstDay + i, 0);
                visits.AddRange(orders.GetUpcomingVisits(Game.CustomersPerDay));
            }
            return visits;
        }

        [UnityTest]
        public IEnumerator Test06and07_FavoriteRecipe_IsPreferred_ButNeverWhileLocked()
        {
            foreach (CustomerData customer in regulars.Config.Regulars) Visit(customer.Id);
            Finish(QualityRating.Good);
            foreach (CustomerRuntimeData record in regulars.Data.records)
            {
                record.knownIngredients = Guest(record.customerId).Profile.IngredientPreferences.Select(item => item.ingredient.Id).ToList();
            }
            List<CustomerVisit> visits = PlanDays(150);
            string[] menu = progression.UnlockedRecipes.Select(item => item.Id).ToArray();
            Assert.IsTrue(visits.All(item => menu.Contains(item.Recipe.Id)), "Only what is unlocked");
            Assert.IsTrue(visits.SelectMany(item => item.Ingredients).All(item => progression.IsSupplied(item.ingredient)), "Only what can be bought");
            Assert.Greater(visits.Count(item => item.Requests.Count > 0), 20);
            foreach (CustomerVisit item in visits.Where(item => item.Customer.IsPersistent))
            {
                IEnumerable<string> refused = item.Customer.Profile.IngredientPreferences
                    .Where(taste => taste.kind == PreferenceKind.Without).Select(taste => taste.ingredient.Id);
                CollectionAssert.IsEmpty(item.Ingredients.Select(part => part.ingredient.Id).Intersect(refused), item.Customer.Id);
            }

            CustomerVisit[] worker = visits.Where(item => item.Customer.Id == "worker").ToArray();
            Assert.Greater(worker.Length, 50);
            Assert.Greater(worker.Count(item => item.Recipe.Id == "grilled_pork"), worker.Length * 0.6f);
            Assert.Less(worker.Count(item => item.Recipe.Id == "grilled_pork"), worker.Length, "Not every time");
            CustomerVisit[] student = visits.Where(item => item.Customer.Id == "student").ToArray();
            Assert.Greater(student.Count(item => item.Recipe.Id == "classic"), student.Length * 0.5f, "Egg is locked, so the second choice");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test09to11_Service_ChangesPointsAndLevel()
        {
            Visit("worker", "classic");
            Finish(QualityRating.Excellent);
            Assert.AreEqual(10, Record("worker").points);
            Visit("worker", "classic");
            OrderData poor = Finish(QualityRating.Poor);
            Assert.AreEqual(5, Record("worker").points);
            Assert.AreEqual(-5, regulars.GetChange(poor));
            Assert.AreEqual(1, Record("worker").dissatisfiedOrders);

            SetPoints("worker", 19);
            Visit("worker", "classic");
            Finish(QualityRating.Average);
            Assert.AreEqual(2, regulars.GetLevel(Guest("worker")));
            CollectionAssert.Contains(news, "level 1-2");
            Visit("worker", "classic");
            Finish(QualityRating.Poor);
            Assert.AreEqual(1, regulars.GetLevel(Guest("worker")), "The level follows the points");
            CollectionAssert.Contains(news, "level 2-1");

            Visit("worker", "classic");
            int before = Record("worker").points;
            orders.CancelOrder();
            Assert.AreEqual(before + regulars.Config.CancelledPenalty, Record("worker").points);
            Assert.AreEqual(-1, Record("worker").LastResult.score);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test12_Rewards_ArePaidOnlyOnce()
        {
            var accounts = Object.FindFirstObjectByType<DailyReportManager>();
            SetPoints("worker", 99);
            Record("worker").claimedLevels.AddRange(new[] { 2, 3 });
            news.Clear();
            int gifts = accounts.Today.gifts;
            int balance = Money.Balance;
            int gift = regulars.Config.GetLevel(4).reward.money;
            Assert.Greater(gift, 0);
            Meet("worker", 1);
            Assert.AreEqual(gifts + gift, accounts.Today.gifts);
            Assert.AreEqual(balance + gift, Money.Balance);
            Assert.AreEqual(1, news.Count(item => item == "reward 4"));

            // Down below the level and up again.
            Record("worker").points = 101;
            Meet("worker", 1, QualityRating.Poor);
            Assert.AreEqual(3, regulars.GetLevel(Guest("worker")));
            Meet("worker", 2);
            Assert.AreEqual(4, regulars.GetLevel(Guest("worker")));
            Assert.AreEqual(1, news.Count(item => item == "reward 4"));
            Assert.AreEqual(gifts + gift, accounts.Today.gifts);
            Assert.IsNotNull(rewards);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test13_AnOrder_CountsOnce()
        {
            AddSlices(6);
            OrderData order = orders.CurrentOrder;
            yield return ServeOrder();
            int points = Record("student").points;
            Assert.AreEqual(regulars.GetChange(order), points);
            Assert.AreEqual(1, Record("student").completedOrders);
            Assert.IsFalse(orders.CompleteOrder(order));
            Assert.AreEqual(points, Record("student").points);

            yield return Reopen();
            Assert.AreEqual(points, Record("student").points);
            Assert.AreEqual(1, Record("student").completedOrders);
        }

        [UnityTest]
        public IEnumerator Test14_and_15_Customers_ReturnOnOtherDays_NeverTwiceADay()
        {
            foreach (CustomerData customer in regulars.Config.Regulars) Visit(customer.Id);
            Finish(QualityRating.Good);
            planner.Clear();
            Assert.IsFalse(orders.GetUpcomingCustomers(12).Any(item => item.IsPersistent), "All of them were here today");

            var returned = new HashSet<string>();
            for (int day = 2; day < 40; day++)
            {
                Progress.Restore(day, 0);
                List<CustomerData> today = orders.GetUpcomingCustomers(Game.CustomersPerDay);
                string[] ids = today.Where(item => item.IsPersistent).Select(item => item.Id).ToArray();
                CollectionAssert.AllItemsAreUnique(ids);
                foreach (string id in ids)
                {
                    Assert.GreaterOrEqual(day - Record(id).lastVisitDay, Guest(id).Profile.MinimumDaysBetweenVisits, id);
                    Record(id).lastVisitDay = day;
                    returned.Add(id);
                }
            }
            CollectionAssert.IsSubsetOf(new[] { "student", "worker", "auntie", "uncle" }, returned);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test16and17_Passersby_StillCome_AndTheDayHasItsLength()
        {
            var seen = new List<string>();
            int places = Game.CustomersPerDay;
            for (int i = 0; i < places; i++)
            {
                seen.Add(orders.CurrentOrder.Customer.Id);
                Assert.AreEqual(1, Object.FindObjectsByType<CustomerController>(FindObjectsSortMode.None).Length);
                AddSlices(6);
                yield return ServeOrder();
                yield return ContinueToNext();
            }
            Assert.AreEqual(GamePhase.Report, Game.Phase);
            CollectionAssert.AreEqual(new[] { "student", "worker", "auntie" }, seen.Take(3));
            Assert.IsFalse(Guest(seen[3]).IsPersistent);
            Assert.AreEqual(3, regulars.DiscoveredCount, "Passers-by are not remembered");
        }

        [UnityTest]
        public IEnumerator Test18_SaveAndLoad_KeepEverything()
        {
            Meet("worker", 4);
            Visit("student", "classic", "cucumber_slice");
            string plan = JsonUtility.ToJson(planner.Plan);
            string before = JsonUtility.ToJson(regulars.Data);
            Assert.AreEqual(1, orders.CurrentOrder.Requests.Count);
            // Something has to ask for a save after the last change; every visit does.
            yield return Reopen();
            Assert.AreEqual(before, JsonUtility.ToJson(regulars.Data));
            Assert.AreEqual(plan, JsonUtility.ToJson(planner.Plan));
            Assert.AreEqual("student", orders.CurrentOrder.Customer.Id);
            Assert.AreEqual(1, orders.CurrentOrder.Requests.Count, "The same wish");
            Assert.IsEmpty(news, "Nothing is announced again");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, Object.FindFirstObjectByType<CustomerNoticeUI>().GetComponent<CanvasGroup>().alpha);
        }

        [UnityTest]
        public IEnumerator Test18b_ANewGame_ForgetsEverybody()
        {
            Meet("worker", 4);
            Game.StartNewGame();
            Assert.AreEqual(0, regulars.DiscoveredCount);
            Assert.AreEqual(0, regulars.Data.lastResultOrderId);
            CollectionAssert.AreEqual(new[] { "student", "worker", "auntie" }, orders.GetUpcomingCustomers(3).Select(item => item.Id));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test19_OlderSaves_StartWithoutAcquaintances()
        {
            for (int i = 0; i < 3; i++) yield return null;
            int balance = Money.Balance;
            string text = File.ReadAllText(SaveFile.FilePath);
            int start = text.IndexOf("\"customers\"");
            Assert.Greater(start, 0);
            // Exactly what a version before the regular customers wrote.
            SaveData old = JsonUtility.FromJson<SaveData>(text);
            string customers = "\"customers\":" + JsonUtility.ToJson(old.customers);
            string plan = "\"visitPlan\":" + JsonUtility.ToJson(old.visitPlan);
            string compact = JsonUtility.ToJson(old);
            Assert.IsTrue(compact.Contains(customers) && compact.Contains(plan));
            compact = compact.Replace(customers, "\"_a\":0").Replace(plan, "\"_b\":0");
            Object.DestroyImmediate(Object.FindFirstObjectByType<SaveManager>());
            File.WriteAllText(SaveFile.FilePath, compact);
            yield return LoadGame();
            FindSystems();
            Assert.AreEqual(balance, Money.Balance);
            Assert.AreEqual(GamePhase.Open, Game.Phase);
            Assert.AreEqual(1, regulars.DiscoveredCount, "Only the one who is standing there");
            AddSlices(6);
            yield return new WaitForSeconds(0.5f);
            yield return ServeOrder();
            yield return ContinueToNext();
        }

        [UnityTest]
        public IEnumerator Test19b_DamagedRecords_AreRepaired()
        {
            regulars.Restore(new CustomerSaveData
            {
                records = new List<CustomerRuntimeData>
                {
                    null, new CustomerRuntimeData { customerId = "worker", points = 9999, history = null, knownIngredients = null },
                    new CustomerRuntimeData { customerId = "worker" }, new CustomerRuntimeData { customerId = "gone" },
                    new CustomerRuntimeData { customerId = "market" }
                }
            });
            Assert.AreEqual(1, regulars.DiscoveredCount);
            Assert.AreEqual(regulars.Config.MaximumPoints, Record("worker").points);
            Visit("worker");
            Finish(QualityRating.Good);
            planner.Restore(new VisitPlan { day = 1, firstIndex = orders.ResumeIndex, visits = { new PlannedVisit { customerId = "gone", recipeId = "gone" } } });
            Assert.IsNotNull(orders.GetUpcomingVisits(1)[0].Customer);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test20_Displays_FollowTheEvents()
        {
            yield return Tap("CustomerBookButton");
            yield return new WaitForSeconds(0.3f);
            StringAssert.Contains("1/6", TextOf("CustomerBookCount"));
            SetPoints("worker", 99);
            Record("worker").claimedLevels.AddRange(new[] { 2, 3 });
            Meet("worker", 1);
            yield return null;
            StringAssert.Contains("2/6", TextOf("CustomerBookCount"));
            StringAssert.Contains("1 khách quen", TextOf("CustomerBookCount"));
            yield return Tap("CustomerTab_Regular");
            yield return null;
            Assert.IsTrue(Card("worker").gameObject.activeSelf);
            Assert.IsFalse(Card("student").gameObject.activeSelf);
            yield return Tap("CustomerTab_Loyal");
            yield return null;
            Assert.IsNotNull(GameObject.Find("NoCustomers"));
            yield return Tap("CustomerTab_All");
            yield return null;
            yield return Pointer.Tap(Center(Card("uncle")));
            yield return null;
            Assert.IsNull(GameObject.Find("CustomerPageName"), "Nobody knows this one yet");
            yield return Pointer.Tap(Center(Card("worker")));
            yield return null;
            Assert.AreEqual(Guest("worker").DisplayName, TextOf("CustomerPageName"));
            Assert.AreEqual("Khách Quen", TextOf("CustomerPageLevel"));
            Meet("worker", 1);
            yield return null;
            Assert.AreEqual($"{Record("worker").points}/200", TextOf("CustomerPageBarPoints"));
            yield return Tap("CustomerBookBackButton");
            yield return null;
            yield return Tap("CustomerBookBackButton");
            yield return null;
            Assert.IsNull(GameObject.Find("CustomerBookWindow"));
        }

        [UnityTest]
        public IEnumerator LoyalCustomers_TipForTheirFavorite_ThroughTheRealPayment()
        {
            SetPoints("worker", 210);
            OrderData order = Visit("worker", "grilled_pork");
            AddSlices(12);
            int balance = Money.Balance;
            yield return PrepareBread();
            yield return SpreadEvenly("pate");
            foreach (RecipeIngredient item in order.Ingredients.Where(item => !item.ingredient.IsSpread))
            {
                for (int i = 0; i < item.quantity; i++) Cooking.AddIngredient(item.ingredient);
            }
            Cooking.CompleteOrder();
            yield return WaitUntil(() => Game.IsShowingResult);
            OrderReward reward = order.Evaluation.reward;
            Assert.AreEqual(regulars.GetTip(order, order.Evaluation), reward.loyaltyBonus);
            Assert.AreEqual(balance + reward.Total, Money.Balance);
            Assert.AreEqual(order.Evaluation.rating >= QualityRating.Good && reward.basePayment >= reward.price, reward.loyaltyBonus > 0);
        }
    }
}
