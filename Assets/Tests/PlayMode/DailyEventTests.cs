using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    /// <summary>The scenarios of the daily events, played in the real scene.</summary>
    public class DailyEventTests : GameplayTestBase
    {
        private DailyEventManager events;
        private DailyEventEffects effects;
        private IngredientShopManager shop;
        private OrderManager orders;
        private OrderEvaluator evaluator;
        private ReputationManager reputation;
        private CustomerVisitPlanner planner;
        private readonly List<string> news = new List<string>();

        protected override IEnumerator StartState()
        {
            yield return base.StartState();
            FindSystems();
        }

        private void FindSystems()
        {
            events = Object.FindFirstObjectByType<DailyEventManager>();
            effects = Object.FindFirstObjectByType<DailyEventEffects>();
            shop = Object.FindFirstObjectByType<IngredientShopManager>();
            orders = Object.FindFirstObjectByType<OrderManager>();
            evaluator = Object.FindFirstObjectByType<OrderEvaluator>();
            reputation = Object.FindFirstObjectByType<ReputationManager>();
            planner = Object.FindFirstObjectByType<CustomerVisitPlanner>();
            news.Clear();
            events.EventScheduled += (data, _) => news.Add("scheduled " + data.Id);
            events.EventActivated += (data, _) => news.Add("activated " + data.Id);
            events.EventExpired += (data, _) => news.Add("expired " + data.Id);
            events.EventProgressChanged += (data, item) => news.Add("progress " + item.objective.current);
            events.EventCompleted += (data, _) => news.Add("completed " + data.Id);
            events.EventRewardGranted += (data, _) => news.Add("reward " + data.Id);
        }

        private DailyEventData Data(string id) => events.Config.Find(id);
        private DailyEventRuntimeData Active(string id) => events.ActiveEvents.FirstOrDefault(item => item.eventId == id);
        private static List<RecipeData> Menu()
        {
            var menu = new List<RecipeData>();
            Object.FindFirstObjectByType<RecipeUnlockManager>().CollectMenu(menu);
            return menu;
        }

        private int Count(string text) => news.Count(item => item == text);

        private void NextDay()
        {
            if (Game.Phase == GamePhase.Preparing) Assert.IsTrue(Game.OpenForBusiness());
            Game.CloseEarly();
            Assert.AreEqual(GamePhase.Report, Game.Phase);
            Game.StartNextDay();
        }

        /// <summary>Jumps to the first morning on which the event may begin, and begins it like a planned one.</summary>
        private void Begin(string id, bool confirm = true)
        {
            DailyEventData data = Data(id);
            int day = Mathf.Max(Progress.CurrentDay + 1, data.MinimumDay);
            Progress.Restore(day - 1, Progress.CustomersServed);
            Assert.IsTrue(events.Schedule(data, day));
            NextDay();
            Assert.IsNotNull(Active(id), id);
            if (confirm) events.MarkAnnounced(Active(id));
        }

        /// <summary>Days that were skipped can bring new recipes, which are announced first.</summary>
        private IEnumerator CloseMessages()
        {
            yield return new WaitForSeconds(0.6f);
            while (GameObject.Find("NewRecipeButton") != null)
            {
                yield return Tap("NewRecipeButton");
                yield return new WaitForSeconds(0.6f);
            }
        }

        private IEnumerator Open()
        {
            yield return CloseMessages();
            Game.OpenForBusiness();
            yield return WaitUntil(() => orders.CurrentOrder != null);
            yield return new WaitForSeconds(0.5f);
        }

        private OrderData Visit(string guest, string recipe)
        {
            int next = orders.CurrentOrder != null ? orders.ResumeIndex + 1 : orders.ResumeIndex;
            planner.Restore(new VisitPlan
            {
                day = Progress.CurrentDay, firstIndex = next, visits = { new PlannedVisit { customerId = guest, recipeId = recipe } }
            });
            orders.StartNextOrder();
            return orders.CurrentOrder;
        }

        private void Finish(int score = 85)
        {
            OrderData order = orders.CurrentOrder;
            order.SetEvaluation(new QualityEvaluationResult
            {
                orderId = order.Id, score = score, rating = QualityRating.Good, reward = new OrderReward { price = 20000, basePayment = 20000 }
            });
            Assert.IsTrue(orders.CompleteOrder(order));
        }

        private IEnumerator Reopen()
        {
            for (int i = 0; i < 3; i++) yield return null;
            yield return LoadGame();
            FindSystems();
        }

        [UnityTest]
        public IEnumerator Test01and05_ANewDay_GetsItsEvents_ExactlyOnce()
        {
            events.PickEvents = true;
            Assert.IsEmpty(events.Data.events, "The first day is calm");
            Progress.Restore(5, 0);
            NextDay();
            Assert.AreEqual(1, events.ActiveEvents.Count());
            Assert.AreEqual(6, events.Data.day);
            string id = events.ActiveEvents.Single().eventId;
            Assert.AreEqual(1, Count("activated " + id));
            for (int i = 0; i < 20; i++) events.BeginDay(6);
            Assert.AreEqual(id, events.ActiveEvents.Single().eventId);
            Assert.AreEqual(1, news.Count(item => item.StartsWith("activated")));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test02_WithoutAValidEvent_TheDayIsNormal()
        {
            events.PickEvents = true;
            events.Data.history.AddRange(events.Config.Events.Select(item => new DailyEventRuntimeData
            {
                eventId = item.Id, startDay = 15, endDay = 15, status = DailyEventStatus.Expired
            }));
            Progress.Restore(15, 0);
            int customers = Game.RegularCustomers + Object.FindFirstObjectByType<ReputationEffects>().ExtraCustomersToday;
            NextDay();
            Assert.IsEmpty(events.ActiveEvents);
            Assert.AreEqual(customers, Game.CustomersPerDay);
            yield return Open();
            yield return ServeOrder();
            yield return ContinueToNext();
        }

        [UnityTest]
        public IEnumerator Test03and04and06_ManyDays_FollowTheRules()
        {
            events.PickEvents = true;
            Progress.Restore(1, 0);
            var lastEnd = new Dictionary<string, int>();
            for (int day = 2; day <= 40; day++)
            {
                NextDay();
                List<DailyEventRuntimeData> active = events.ActiveEvents.ToList();
                Assert.LessOrEqual(active.Count, events.Config.GetFrequency(day).maximum + (day % 7 == 0 ? 1 : 0), "Day " + day);
                CollectionAssert.AllItemsAreUnique(active.Select(item => item.eventId));
                foreach (DailyEventRuntimeData item in active.Where(item => item.startDay == day))
                {
                    DailyEventData data = events.GetData(item);
                    Assert.GreaterOrEqual(day, data.MinimumDay);
                    if (lastEnd.TryGetValue(data.Id, out int end)) Assert.Greater(day, end + data.CooldownDays, data.Id);
                    lastEnd[data.Id] = item.endDay;
                    Assert.IsTrue(data.Effects.All(effect => !effect.target.HasRecipes || effect.target.recipes.Count == 0
                        || effect.target.recipes.Any(recipe => Menu().Contains(recipe))));
                }
                Assert.GreaterOrEqual(Game.CustomersPerDay, 1);
            }
            Assert.GreaterOrEqual(lastEnd.Count, 4);
            Assert.LessOrEqual(events.History.Count, events.Config.HistoryLength);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test07_ADiscount_IsShown_Checked_AndPaid()
        {
            IngredientData cucumber = Ingredient("cucumber"), pork = Ingredient("pork");
            int normal = cucumber.PurchasePrice, porkPrice = pork.PurchasePrice;
            Begin("fresh_market");
            Assert.AreEqual(Mathf.RoundToInt(normal * 0.8f), shop.GetPrice(cucumber));
            Assert.AreEqual(porkPrice, shop.GetPrice(pork));
            Assert.AreEqual(normal, cucumber.PurchasePrice, "The asset stays as it is");
            yield return new WaitForSeconds(0.5f);
            ShopItemUI row = Object.FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None).Single(item => item.Ingredient == cucumber);
            string shown = string.Join(" ", row.GetComponentsInChildren<TMPro.TMP_Text>().Select(item => item.text));
            StringAssert.Contains(MoneyFormat.Vnd(shop.GetPrice(cucumber)) + "/phần", shown);

            // Exactly enough money for the discounted price, not for the normal one.
            Money.Restore(shop.GetPrice(cucumber) * 2);
            Inventory.TryConsume(cucumber, 10);
            shop.Cart.Add(cucumber, 2);
            Assert.AreEqual(shop.GetPrice(cucumber) * 2, shop.Cart.Total);
            int owned = Inventory.GetQuantity(cucumber);
            Assert.AreEqual(PurchaseResult.Success, shop.Purchase());
            Assert.AreEqual(0, Money.Balance);
            Assert.AreEqual(owned + 2, Inventory.GetQuantity(cucumber));
        }

        [UnityTest]
        public IEnumerator Test08_ABusyStreet_BringsMoreCustomers()
        {
            Begin("busy_street");
            int usual = Game.RegularCustomers + Object.FindFirstObjectByType<ReputationEffects>().ExtraCustomersToday;
            Assert.AreEqual(Mathf.RoundToInt(usual * 1.5f), Game.CustomersPerDay);
            Assert.AreEqual(Game.CustomersPerDay, orders.GetUpcomingVisits(Game.RemainingCustomers).Count);
            NextDay();
            Assert.AreEqual(0, effects.ExtraCustomersToday);
            Begin("quiet_day");
            Assert.Less(effects.ExtraCustomersToday, 0);
            Assert.GreaterOrEqual(Game.CustomersPerDay, 1);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test09_PatientCustomers_WaitLonger()
        {
            CustomerData guest = orders.CurrentOrder.Customer;
            float before = evaluator.GetPatience(guest);
            Begin("patient_customers");
            Assert.AreEqual(before * 1.3f, evaluator.GetPatience(guest), 0.001f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test10_RecipeDemand_NeverAsksForLockedRecipes()
        {
            Progress.Restore(10, 0);
            events.StartEvent(Data("egg_day"));
            var menu = Menu();
            Assert.IsFalse(menu.Any(item => item.Id == "egg"));
            for (int i = 0; i < 20; i++)
            {
                planner.Clear();
                CollectionAssert.IsSubsetOf(orders.GetUpcoming(6).Distinct(), menu);
            }
            NextDay();
            events.StartEvent(Data("grilled_pork_festival"));
            int wanted = 0, all = 0;
            for (int i = 0; i < 60; i++)
            {
                planner.Clear();
                foreach (RecipeData recipe in orders.GetUpcoming(6))
                {
                    all++;
                    if (recipe.Id == "grilled_pork" || recipe.Id == "spicy") wanted++;
                    CollectionAssert.Contains(Menu(), recipe);
                }
            }
            menu = Menu();
            float usual = menu.Count(item => item.Id == "grilled_pork" || item.Id == "spicy") / (float)menu.Count;
            Assert.Greater(wanted / (float)all, usual);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test11_FestivalOrders_PayABonus_OnceAndOnTopOfThePrice()
        {
            Begin("grilled_pork_festival");
            // The goal follows today's guests. Keep its reward out of this order.
            Active("grilled_pork_festival").objective.target = 2;
            yield return Open();
            AddSlices(20);
            OrderData order = Visit("worker", "grilled_pork");
            yield return new WaitForSeconds(0.6f);
            int before = Money.Balance;
            yield return ServeOrder();
            OrderReward reward = order.Evaluation.reward;
            Assert.AreEqual(Mathf.RoundToInt(reward.price * 0.25f / 100f) * 100, reward.eventBonus);
            Assert.AreEqual(reward.basePayment + reward.qualityBonus + reward.specialBonus + reward.loyaltyBonus + reward.eventBonus, reward.Total);
            Assert.AreEqual(before + reward.Total, Money.Balance);
            yield return WaitUntil(() => Game.IsShowingResult);
            yield return new WaitForSeconds(0.3f);
            StringAssert.Contains("Thưởng sự kiện: +" + MoneyFormat.Vnd(reward.eventBonus), TextOf("RewardDetails"));
            yield return ContinueToNext();
            // Another recipe gets nothing extra.
            Assert.AreEqual(0, effects.GetOrderBonus(Visit("worker", "classic"), 100, new OrderReward { price = 20000, basePayment = 20000 }));
        }

        [UnityTest]
        public IEnumerator Test12_CommunityDay_AddsReputation()
        {
            Begin("community_day");
            yield return Open();
            AddSlices(20);
            OrderData order = Visit("worker", "classic");
            yield return new WaitForSeconds(0.6f);
            int before = reputation.Points;
            yield return ServeOrder();
            int bonus = reputation.GetEventBonus(order.Id);
            int change = reputation.GetChange(order.Id).Value;
            Assert.AreEqual(before + change, reputation.Points);
            if (change > 0) Assert.Greater(bonus, 0);
            Assert.AreEqual(1, effects.GetReputationBonus(order, 90, 4));
            Assert.AreEqual(0, effects.GetReputationBonus(order, 10, -2), "Losses stay as they are");
            Assert.IsFalse(reputation.RegisterOrder(order, order.Evaluation));
        }

        [UnityTest]
        public IEnumerator Test13and14_EffectsCombine_AndLeaveNothingBehind()
        {
            IngredientData chili = Ingredient("coriander");
            CustomerData guest = orders.CurrentOrder.Customer;
            float patience = evaluator.GetPatience(guest);
            int price = shop.GetPrice(chili);
            events.StartEvent(Data("patient_customers"));
            events.StartEvent(Data("quiet_day"));
            events.StartEvent(Data("fresh_market"));
            Assert.AreEqual(patience * 1.3f * 1.2f, evaluator.GetPatience(guest), 0.001f);
            Assert.AreEqual(Mathf.RoundToInt(price * 0.8f * 0.9f / 10f) * 10, shop.GetPrice(chili));
            NextDay();
            Assert.IsEmpty(events.ActiveEvents);
            Assert.AreEqual(3, events.History.Count(item => item.status == DailyEventStatus.Expired));
            Assert.AreEqual(1, Count("expired quiet_day"));
            Assert.AreEqual(patience, evaluator.GetPatience(guest));
            Assert.AreEqual(price, shop.GetPrice(chili));
            Assert.AreEqual(price, chili.PurchasePrice);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test15and16and17_Loading_KeepsEvents_AndNeverPaysTwice()
        {
            Begin("neighborhood_festival");
            DailyEventRuntimeData item = Active("neighborhood_festival");
            Assert.AreEqual(8, item.objective.target);
            int first = Progress.CurrentDay, customers = Game.CustomersPerDay;
            yield return Open();
            for (int i = 0; i < 3; i++)
            {
                Finish();
                Visit("worker", "classic");
            }
            Assert.AreEqual(3, item.objective.current);
            yield return Reopen();
            item = Active("neighborhood_festival");
            Assert.AreEqual(3, item.objective.current);
            Assert.AreEqual(first, item.startDay);
            Assert.AreEqual(first + 1, item.endDay);
            Assert.IsTrue(item.isAnnounced);
            Assert.AreEqual(customers, Game.CustomersPerDay);
            Assert.IsEmpty(news, "Loading is not news");
            yield return new WaitForSeconds(0.5f);
            Assert.IsNull(GameObject.Find("EventContinueButton"));

            while (!item.isCompleted)
            {
                Visit("worker", "classic");
                Finish();
            }
            int balance = Money.Balance;
            Assert.AreEqual(1, Count("reward neighborhood_festival"));
            Visit("worker", "classic");
            Finish();
            Assert.AreEqual(1, Count("reward neighborhood_festival"));
            Assert.AreEqual(1, Count("completed neighborhood_festival"));
            yield return Reopen();
            item = Active("neighborhood_festival");
            Assert.IsTrue(item.isRewardGranted);
            Assert.AreEqual(balance, Money.Balance);
            Visit("worker", "classic");
            Finish();
            Assert.AreEqual(0, Count("reward neighborhood_festival"));
        }

        [UnityTest]
        public IEnumerator Test17b_ACompletedOrder_IsCountedOnce()
        {
            events.StartEvent(Data("neighborhood_festival"));
            events.PrepareObjectives(4);
            OrderData order = orders.CurrentOrder;
            Finish();
            Assert.AreEqual(1, Active("neighborhood_festival").objective.current);
            Assert.AreEqual(order.Id, events.Data.lastOrderId);
            Assert.IsFalse(orders.CompleteOrder(order));
            Assert.AreEqual(1, Active("neighborhood_festival").objective.current);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test18_ExpiredEvents_StayExpired()
        {
            Begin("busy_street");
            NextDay();
            Assert.IsNull(Active("busy_street"));
            yield return Reopen();
            Assert.IsNull(Active("busy_street"));
            Assert.AreEqual(DailyEventStatus.Expired, events.History.Single().status);
            Assert.AreEqual(0, effects.ExtraCustomersToday);
            events.BeginDay(Progress.CurrentDay);
            Assert.IsEmpty(news);

            // A file that was closed for a long time, and one with unknown and doubled events.
            events.Restore(new DailyEventSaveData
            {
                events = new List<DailyEventRuntimeData>
                {
                    new DailyEventRuntimeData { eventId = "busy_street", startDay = 1, endDay = 1, status = DailyEventStatus.Active }, null,
                    new DailyEventRuntimeData { eventId = "gone", startDay = 9, endDay = 9, status = DailyEventStatus.Active },
                    new DailyEventRuntimeData { eventId = "fresh_market", startDay = 9, endDay = 9, status = DailyEventStatus.Active, objective = null },
                    new DailyEventRuntimeData { eventId = "fresh_market", startDay = 9, endDay = 9, status = DailyEventStatus.Active }
                },
                history = null, finishedIds = null
            }, 9);
            Assert.AreEqual("fresh_market", events.ActiveEvents.Single().eventId);
            Assert.AreEqual("busy_street", events.History.Single().eventId);
        }

        [UnityTest]
        public IEnumerator Test19_OlderSaves_ContinueWithoutEvents()
        {
            for (int i = 0; i < 3; i++) yield return null;
            int balance = Money.Balance;
            SaveData old = JsonUtility.FromJson<SaveData>(File.ReadAllText(SaveFile.FilePath));
            string text = JsonUtility.ToJson(old), part = "\"dailyEvents\":" + JsonUtility.ToJson(old.dailyEvents);
            Assert.IsTrue(text.Contains(part));
            Object.DestroyImmediate(Object.FindFirstObjectByType<SaveManager>());
            File.WriteAllText(SaveFile.FilePath, text.Replace(part, "\"_old\":0"));
            yield return LoadGame();
            FindSystems();
            Assert.AreEqual(balance, Money.Balance);
            Assert.AreEqual(GamePhase.Open, Game.Phase);
            Assert.IsEmpty(events.Data.events);
            events.PickEvents = true;
            events.BeginDay(Progress.CurrentDay);
            Assert.IsEmpty(events.Data.events, "Not in the middle of a day");
            Progress.Restore(5, Progress.CustomersServed);
            NextDay();
            Assert.AreEqual(1, events.ActiveEvents.Count());
        }

        [UnityTest]
        public IEnumerator Test20and23_TheAnnouncement_IsRight_AndTheGameGoesOn()
        {
            Begin("neighborhood_festival", false);
            yield return CloseMessages();
            yield return WaitUntil(() => GameObject.Find("EventContinueButton") != null);
            DailyEventData data = Data("neighborhood_festival");
            Assert.AreEqual(data.DisplayName, TextOf("EventName"));
            Assert.AreEqual(data.Description, TextOf("EventDescription"));
            StringAssert.Contains("còn 2 ngày", TextOf("EventTime"));
            StringAssert.Contains("Khách đông hơn 20%", TextOf("EventEffects"));
            StringAssert.Contains("0/8", TextOf("EventObjective"));
            yield return new WaitForSeconds(0.4f);
            yield return Tap("EventContinueButton");
            yield return null;
            Assert.IsNull(GameObject.Find("EventContinueButton"));
            Assert.IsTrue(Active(data.Id).isAnnounced);

            yield return Open();
            AddSlices(20);
            yield return ServeOrder();
            yield return ContinueToNext();
            yield return Reopen();
            yield return new WaitForSeconds(0.5f);
            Assert.IsNull(GameObject.Find("EventContinueButton"));
        }

        [UnityTest]
        public IEnumerator Test20b_SeveralEvents_ShareOneAnnouncement()
        {
            events.StartEvent(Data("fresh_market"));
            events.StartEvent(Data("patient_customers"));
            yield return WaitUntil(() => GameObject.Find("EventContinueButton") != null);
            Assert.AreEqual(2, Object.FindObjectsByType<EventCardUI>(FindObjectsSortMode.None).Length);
            yield return new WaitForSeconds(0.4f);
            yield return Tap("EventContinueButton");
            yield return new WaitForSeconds(0.3f);
            Assert.IsNull(GameObject.Find("EventContinueButton"));
            Assert.IsTrue(events.ActiveEvents.All(item => item.isAnnounced));
        }

        [UnityTest]
        public IEnumerator Test21and22_TheIndicator_AndTheDetails_ShowLiveData()
        {
            Assert.IsNull(GameObject.Find("EventButton"), "Nothing to tell yet");
            Begin("neighborhood_festival");
            yield return Open();
            StringAssert.Contains("Lễ hội xóm · còn 2 ngày", TextOf("EventIndicatorName"));
            Finish();
            yield return Tap("EventButton");
            yield return new WaitForSeconds(0.4f);
            StringAssert.Contains("1/8", TextOf("EventObjective"));
            Assert.AreEqual("Đang diễn ra", TextOf("EventStatus"));
            Visit("worker", "classic");
            Finish();
            StringAssert.Contains("2/8", TextOf("EventObjective"));
            yield return Tap("CloseEventsButton");
            yield return null;
            Assert.IsNull(GameObject.Find("CloseEventsButton"));
            Visit("worker", "classic");
            NextDay();
            StringAssert.Contains("hết hôm nay", TextOf("EventIndicatorName"));
            Game.OpenForBusiness();
            NextDay();
            Assert.AreEqual("Hôm nay bán như thường", TextOf("EventIndicatorName"));
            Game.OpenForBusiness();
            yield return new WaitForSeconds(0.5f);
            yield return Tap("EventButton");
            yield return new WaitForSeconds(0.4f);
            StringAssert.Contains("Lễ hội xóm · Đã kết thúc", TextOf("EventHistory"));
            Assert.IsNotNull(GameObject.Find("NoEvents"));
        }

        [UnityTest]
        public IEnumerator Test22b_PlannedEvents_AreKnownTheDayBefore()
        {
            events.PickEvents = true;
            Progress.Restore(5, 0);
            NextDay();
            Assert.AreEqual("weekend_market", events.ScheduledEvents.Single().eventId);
            Assert.AreEqual(1, Count("scheduled weekend_market"));
            Assert.AreEqual(1f, effects.Apply(EventEffectType.OrderReward, 1f, new EventSubject { Recipe = Menu()[0] }),
                events.ActiveEvents.Any(item => item.eventId.EndsWith("festival")) ? 1f : 0.001f, "Not active yet");
            yield return Reopen();
            events.PickEvents = true;
            Assert.AreEqual(7, events.ScheduledEvents.Single().startDay);
            Game.OpenForBusiness();
            NextDay();
            Assert.IsNotNull(Active("weekend_market"));
        }

        [UnityTest]
        public IEnumerator Test24_AWholeEventDay_KeepsTheBooksRight()
        {
            Begin("busy_street");
            yield return Open();
            int served = 0, customers = Game.CustomersPerDay;
            while (Game.Phase == GamePhase.Open)
            {
                AddSlices(6);
                int before = Money.Balance;
                OrderData order = orders.CurrentOrder;
                yield return ServeOrder();
                Assert.AreEqual(before + order.Evaluation.reward.Total, Money.Balance);
                served++;
                yield return ContinueToNext();
                yield return new WaitForSeconds(0.6f);
            }
            Assert.AreEqual(customers, served);
            Assert.AreEqual(GamePhase.Report, Game.Phase);
        }

        [UnityTest]
        public IEnumerator Test25_ABlogger_ComesOnlyWhenAllowed_AndNeverTwice()
        {
            CustomerData critic = Data("food_blogger").Effects[0].target.customers[0];
            Progress.Restore(10, 0);
            events.StartEvent(Data("food_blogger"));
            for (int i = 0; i < 20; i++)
            {
                planner.Clear();
                CollectionAssert.DoesNotContain(orders.GetUpcomingCustomers(6), critic, "Too little known for a critic");
            }
            reputation.AddReward(1000);
            NextDay();
            events.StartEvent(Data("food_blogger"));
            int visits = 0;
            for (int i = 0; i < 40; i++)
            {
                planner.Clear();
                List<CustomerData> guests = orders.GetUpcomingCustomers(6);
                Assert.LessOrEqual(guests.Count(item => item == critic), 1);
                CollectionAssert.AllItemsAreUnique(guests.Where(item => item.IsPersistent));
                if (guests.Contains(critic)) visits++;
            }
            Assert.Greater(visits, 20);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test26_ANewGame_ForgetsTheEvents()
        {
            Begin("busy_street");
            Game.StartNewGame();
            Assert.IsEmpty(events.Data.events);
            Assert.IsEmpty(events.History);
            Assert.AreEqual(1, events.Data.day);
            Assert.AreEqual(Game.RegularCustomers, Game.CustomersPerDay);
            yield return null;
        }
    }
}
