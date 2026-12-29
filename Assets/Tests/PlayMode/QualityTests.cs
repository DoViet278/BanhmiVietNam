using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    /// <summary>Cooks with real gestures and checks how the result is judged, shown, paid and saved.</summary>
    public class QualityTests : GameplayTestBase
    {
        private CookingProgressEvaluator guide;
        private OrderManager orders;
        private QualityEvaluationResult result;

        private string NextStep => guide.NextStep;

        protected override IEnumerator StartState()
        {
            yield return base.StartState();
            guide = Object.FindFirstObjectByType<CookingProgressEvaluator>();
            orders = Object.FindFirstObjectByType<OrderManager>();
            result = null;
            Object.FindFirstObjectByType<OrderEvaluator>().OrderEvaluated += (order, evaluation) => result = evaluation;
        }

        private int Score(QualityCriterionId id)
        {
            Assert.IsTrue(result.GetCriterion(id).applicable, id + " should apply");
            return result.GetCriterion(id).score;
        }

        private void LogResult()
        {
            Debug.Log($"SCORE {result.score} in {result.completionSeconds:0}s: "
                + string.Join(", ", result.criteria.Where(item => item.applicable).Select(item => item.id + " " + item.score))
                + " | " + string.Join("; ", result.negativeFeedback));
        }

        [UnityTest]
        public IEnumerator WholeOrder_MadeCarefully_FollowsTheGuide_AndIsExcellent()
        {
            StringAssert.Contains("lò nướng", NextStep);
            yield return Pointer.Drag(Center(GameObject.Find("BreadWhole")), Center(GameObject.Find("Oven")));
            StringAssert.Contains("Đang nướng", NextStep);
            yield return new WaitForSeconds(4.3f);
            StringAssert.Contains("Vàng giòn", NextStep);
            yield return Pointer.Drag(Center(GameObject.Find("Oven")), Center(GameObject.Find("SandwichStation")));
            yield return new WaitForSeconds(0.3f);

            StringAssert.Contains("Phết bơ", NextStep);
            yield return SpreadEvenly("butter");
            StringAssert.Contains("Phết pate", NextStep, "One careful knife load must be enough");
            yield return SpreadEvenly("pate");
            foreach (SpreadLayer layer in Object.FindObjectsByType<SpreadLayer>(FindObjectsSortMode.None))
            {
                Debug.Log($"SPREAD {layer.Ingredient.Id} coverage {layer.Coverage:0.00} consistency {layer.Consistency:0.00} thickness {layer.Thickness:0.00}");
            }

            StringAssert.Contains("chả lụa: 0/3", NextStep);
            for (int i = 0; i < 3; i++) yield return DropOnBread("cha_lua", -220 + i * 200, 20);

            StringAssert.Contains("Cắt dưa leo", NextStep);
            yield return CutSlices(42f);
            for (int i = 0; i < 4; i++)
            {
                yield return Pointer.Drag(Center(GameObject.Find("SliceBowl")), OnBread(-240 + i * 160, -40));
            }
            for (int i = 0; i < 2; i++) yield return DropOnBread("coriander", -120 + i * 240, 0);
            StringAssert.Contains("Xong", NextStep);

            int balance = Money.Balance;
            int price = orders.CurrentOrder.Recipe.SellPrice;
            yield return Tap("CompleteOrderButton");
            LogResult();
            foreach (QualityCriterion criterion in result.criteria)
            {
                if (criterion.applicable) Assert.AreEqual(100, criterion.score, criterion.name);
            }
            Assert.AreEqual(QualityRating.Excellent, result.rating);
            yield return WaitUntil(() => Progress.CustomersServed == 1);
            Assert.AreEqual(5, Object.FindFirstObjectByType<ReputationManager>().Points);
            Assert.IsFalse(result.GetCriterion(QualityCriterionId.Sauce).applicable, "No mayonnaise was ordered");

            yield return WaitUntil(() => Game.IsShowingResult);
            yield return new WaitForSeconds(3f);
            Assert.AreEqual("100", TextOf("ResultScore"));
            Assert.AreEqual("Xuất sắc", TextOf("Rating"));
            Assert.AreEqual(MoneyFormat.Signed(result.reward.Total), TextOf("RewardTotal"));
            Assert.Greater(result.reward.Total, price);
            Assert.AreEqual(balance + result.reward.Total, Money.Balance);
            Assert.AreEqual(8, Object.FindObjectsByType<QualityCriterionRowUI>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(9, GameObject.Find("Preview_Pieces").transform.childCount, "The preview shows the real sandwich");
            Assert.IsTrue(Cooking.IsLocked, "The next customer waits until the player continues");

            yield return Tap("ContinueButton");
            yield return WaitUntil(() => !Cooking.IsLocked);
            Assert.IsNull(GameObject.Find("ResultScore"));
            StringAssert.Contains("lò nướng", NextStep);
        }

        [UnityTest]
        public IEnumerator CarelessSandwich_ScoresLow_AndTheReasonsAreShown()
        {
            yield return PrepareBread();
            yield return DropOnBread("chili");
            yield return Tap("CompleteOrderButton");
            LogResult();
            Assert.AreEqual(QualityRating.Poor, result.rating);
            Assert.AreEqual(0, Score(QualityCriterionId.Butter));
            Assert.AreEqual(0, Score(QualityCriterionId.Vegetables));
            Assert.AreEqual(0, result.reward.Bonus);
            Assert.Less(result.reward.Total, result.reward.price);

            yield return WaitUntil(() => Game.IsShowingResult);
            yield return new WaitForSeconds(2f);
            StringAssert.Contains("Thiếu", TextOf("NegativeFeedback"));
            StringAssert.Contains("ớt", TextOf("NegativeFeedback"));
            Assert.AreEqual(result.customerComment, TextOf("ResultComment"));
        }

        [UnityTest]
        public IEnumerator BurntBread_AndLittlePate_AndThickSlices_AreNoticed()
        {
            Time.timeScale = 3f;
            yield return ToastFor(9f);
            Time.timeScale = 1f;
            yield return SpreadEvenly("butter");
            yield return Pointer.Drag(Center(Button("pate")), OnBread(-60, 0), OnBread(60, 0));
            yield return CutSlices(80f);
            for (int i = 0; i < 4; i++)
            {
                yield return Pointer.Drag(Center(GameObject.Find("SliceBowl")), OnBread(-240 + i * 160, -40));
            }
            yield return Tap("CompleteOrderButton");
            LogResult();
            Assert.AreEqual(0, Score(QualityCriterionId.Toasting));
            Assert.AreEqual(100, Score(QualityCriterionId.Butter));
            Assert.Less(Score(QualityCriterionId.Pate), 60);
            Assert.AreEqual(40, Score(QualityCriterionId.Vegetables));
            CollectionAssert.Contains(result.mistakes.Select(item => item.code).ToArray(), FeedbackCode.BreadBurnt);
        }

        [UnityTest]
        public IEnumerator CompletingTwice_PaysOnce()
        {
            AddSlices(4);
            int balance = Money.Balance;
            int completed = 0;
            orders.OrderCompleted += (order, evaluation) => completed++;
            OrderData served = orders.CurrentOrder;
            yield return ServeOrder();
            Assert.AreEqual(CookingResult.Locked, Cooking.CompleteOrder());
            Assert.IsFalse(orders.CompleteOrder(served));
            QualityEvaluationResult first = result;
            Assert.AreSame(first, Object.FindFirstObjectByType<OrderEvaluator>().Evaluate(served));

            yield return WaitUntil(() => Game.IsShowingResult);
            yield return Tap("ContinueButton");
            Game.ContinueAfterResult();
            yield return WaitUntil(() => !Cooking.IsLocked);
            Assert.AreEqual(1, completed);
            Assert.AreEqual(1, Progress.CustomersServed);
            Assert.AreEqual(balance + first.reward.Total, Money.Balance);
            Assert.AreEqual(first.orderId + 1, orders.CurrentOrder.Id);
        }

        [UnityTest]
        public IEnumerator Result_IsSaved_AndClosingTheGameOnTheResultScreen_LosesNothing()
        {
            AddSlices(4);
            yield return ServeOrder();
            yield return WaitUntil(() => Game.IsShowingResult);
            int money = Money.Balance;
            QualityEvaluationResult before = result;
            yield return LoadGame();

            Assert.AreEqual(money, Money.Balance);
            Assert.AreEqual(1, Progress.CustomersServed);
            Assert.IsFalse(Game.IsShowingResult);
            Assert.IsFalse(Cooking.IsLocked, "The next customer is waiting");
            var evaluator = Object.FindFirstObjectByType<OrderEvaluator>();
            Assert.AreEqual(1, evaluator.History.Count);
            Assert.AreEqual(JsonUtility.ToJson(before), JsonUtility.ToJson(evaluator.History[0]));
            DailyReport report = Object.FindFirstObjectByType<DailyReportManager>().Today;
            Assert.AreEqual(before.score, report.AverageScore);
            Assert.AreEqual(before.orderId + 1, Object.FindFirstObjectByType<OrderManager>().CurrentOrder.Id);
        }

        [UnityTest]
        public IEnumerator Time_StandsStillWhileAWindowIsOpen()
        {
            OrderData order = orders.CurrentOrder;
            float start = order.PreparationSeconds;
            Assert.Greater(start, 0f);
            yield return Tap("SettingsButton");
            yield return null;
            float opened = order.PreparationSeconds;
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(opened, order.PreparationSeconds);
        }

        [UnityTest]
        public IEnumerator CancelledOrder_IsNeitherJudgedNorPaid()
        {
            int balance = Money.Balance;
            Cooking.AddIngredient(Ingredient("pork"));
            Game.CloseEarly();
            yield return null;
            Assert.IsNull(result);
            Assert.AreEqual(0, Object.FindFirstObjectByType<OrderEvaluator>().History.Count);
            Assert.Less(Money.Balance, balance, "Only the stall fee was paid");
        }

        [UnityTest]
        public IEnumerator Events_AreRaisedInOrder()
        {
            AddSlices(4);
            var log = new System.Collections.Generic.List<string>();
            var evaluator = Object.FindFirstObjectByType<OrderEvaluator>();
            evaluator.OrderEvaluated += (order, evaluation) => log.Add("evaluated");
            orders.OrderCompleted += (order, evaluation) => log.Add("completed " + (Money.Balance >= evaluation.reward.Total));
            orders.OrderStarted += order => log.Add("started");
            Game.DayEnded += report => log.Add("day ended " + report.customersServed);
            Game.DayStarted += day => log.Add("day " + day);
            Object.FindFirstObjectByType<CookingInteractionManager>().ActionCompleted += (action, item) => log.Add(action.ToString());

            yield return PrepareBread();
            yield return DropOnBread("pork");
            yield return Tap("CompleteOrderButton");
            yield return ContinueToNext();
            Game.CloseEarly();
            Game.StartNextDay();
            CollectionAssert.AreEqual(new[] { "Toast", "Place", "evaluated", "completed True", "started", "day ended 1", "day 2" }, log);
        }
    }
}
