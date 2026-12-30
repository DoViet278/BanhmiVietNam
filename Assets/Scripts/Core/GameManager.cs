using System;
using System.Collections;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Sequences the game: prepare the stall, serve the day's customers, show the report, next day.
    /// Rules live in the other managers; this class only decides what happens in which order.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private const int TargetFrameRate = 60;

        [Header("Data")]
        [SerializeField] private IngredientCatalog catalog;
        [SerializeField] private BusinessSettings settings;

        [Header("Systems")]
        [SerializeField] private InventoryManager inventory;
        [SerializeField] private MoneyManager money;
        [SerializeField] private DailyReportManager accounts;
        [SerializeField] private GameProgress progress;
        [SerializeField] private BusinessProgressionManager progression;
        [SerializeField] private OrderManager orders;
        [SerializeField] private CookingManager cooking;
        [SerializeField] private OrderEvaluator evaluator;
        [SerializeField] private IngredientShopManager shop;
        [SerializeField] private ReputationEffects reputation;
        [SerializeField] private ShopUpgradeManager upgrades;
        [SerializeField] private RegularCustomerManager regulars;
        [SerializeField] private CustomerVisitPlanner visits;
        [SerializeField] private DailyEventManager events;
        [SerializeField] private DailyEventEffects eventEffects;

        [Header("Presentation")]
        [SerializeField] private CustomerManager customers;
        [SerializeField] private SandwichView sandwichView;

        [SerializeField, Min(0f), Tooltip("How long the customer reacts before the result is shown.")]
        private float reactionDuration = 0.6f;

        private Coroutine serveRoutine;

        public GamePhase Phase { get; private set; }
        public int CustomersPerDay => Mathf.Max(1, RegularCustomers + reputation.ExtraCustomersToday + eventEffects.ExtraCustomersToday);
        public int RegularCustomers => upgrades.GetWholeStat(ShopStat.CustomersPerDay);
        /// <summary>Customers still to be served today, including the one at the counter.</summary>
        public int RemainingCustomers => Mathf.Max(0, CustomersPerDay - progress.CustomersServed);
        /// <summary>What the last customer paid, including any bonus.</summary>
        public int LastPayment { get; private set; }
        /// <summary>True from handing over the sandwich until the customer has left.</summary>
        public bool IsServing => serveRoutine != null;
        /// <summary>True while the game waits for <see cref="ContinueAfterResult"/>.</summary>
        public bool IsShowingResult { get; private set; }

        /// <summary>The order was paid and its result should be shown to the player.</summary>
        public event Action<OrderData, QualityEvaluationResult> ResultReady;
        /// <summary>The player has closed the result. The kitchen may still be busy with the next customer.</summary>
        public event Action ResultClosed;
        /// <summary>A new day begins, with its number. Not raised when a saved day is continued.</summary>
        public event Action<int> DayStarted;
        /// <summary>The day is over and its accounts are final.</summary>
        public event Action<DailyReport> DayEnded;
        /// <summary>Raised after everything was reset, before the first day is prepared.</summary>
        public event Action NewGameStarted;
        public event Action<GamePhase> PhaseChanged;

        private void Awake()
        {
            // Mobile platforms default to 30 FPS.
            Application.targetFrameRate = TargetFrameRate;
        }

        private void OnEnable() => cooking.SandwichCompleted += HandleSandwichCompleted;

        private void OnDisable() => cooking.SandwichCompleted -= HandleSandwichCompleted;

        public void StartNewGame()
        {
            CancelServe();
            ClearCounter();
            progression.ResetProgress();
            upgrades.ResetProgress();
            regulars.ResetProgress();
            visits.Clear();
            events.ResetProgress();
            inventory.ResetToStartingStock(catalog);
            money.Restore(settings.StartingMoney);
            reputation.RestorePlan(0);
            progress.Restore(1, 0);
            accounts.BeginDay(1);
            orders.ResetSequence();
            BeginEvents();
            SetPhase(GamePhase.Preparing);
            NewGameStarted?.Invoke();
            AnnounceDay();
        }

        /// <summary>Continues a saved game after <see cref="SaveManager"/> restored every system.</summary>
        public void Resume(GamePhase phase)
        {
            SetPhase(phase);
            if (phase == GamePhase.Open) BeginNextOrderOrEndDay();
        }

        /// <summary>Ends the preparation and lets the first customer in. Refused without anything to sell.</summary>
        public bool OpenForBusiness()
        {
            if (Phase != GamePhase.Preparing || !shop.CanMakeSandwich()) return false;
            SetPhase(GamePhase.Open);
            BeginNextOrder();
            return true;
        }

        /// <summary>Sends the waiting customer away and ends the day. The unsold sandwich goes back into stock.</summary>
        public void CloseEarly()
        {
            if (Phase != GamePhase.Open) return;
            bool alreadySold = orders.CurrentOrder == null;
            CancelServe();
            if (!alreadySold) cooking.ReturnPortions();
            orders.CancelOrder();
            EndDay();
        }

        /// <summary>The player has seen the result: the customer leaves and the next one comes.</summary>
        public void ContinueAfterResult()
        {
            if (!IsShowingResult) return;
            IsShowingResult = false;
            ResultClosed?.Invoke();
        }

        public void StartNextDay()
        {
            if (Phase != GamePhase.Report) return;
            reputation.PlanDay(progress.CurrentDay + 1, RegularCustomers);
            progress.AdvanceDay();
            accounts.BeginDay(progress.CurrentDay);
            BeginEvents();
            SetPhase(GamePhase.Preparing);
            AnnounceDay();
        }

        // After the day has changed, because the menu depends on it, and before the shop opens with today's prices.
        private void BeginEvents()
        {
            events.BeginDay(progress.CurrentDay);
            events.PlanCustomers(RegularCustomers + reputation.ExtraCustomersToday);
        }

        // New recipes of the day are added by listeners, so the customers are only certain after them.
        private void AnnounceDay()
        {
            DayStarted?.Invoke(progress.CurrentDay);
            events.PrepareObjectives(RemainingCustomers);
        }

        private void EndDay()
        {
            ClearCounter();
            accounts.PayStallFee(settings.StallFee);
            SetPhase(GamePhase.Report);
            DayEnded?.Invoke(accounts.Today);
        }

        private void ClearCounter()
        {
            cooking.DiscardSandwich();
            sandwichView.ResetPresentation();
        }

        private void SetPhase(GamePhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }

        private void BeginNextOrder()
        {
            sandwichView.ResetPresentation();
            orders.StartNextOrder(shop.CanSupply);
            cooking.BeginSandwich();
        }

        private void HandleSandwichCompleted()
        {
            CancelServe();
            OrderData order = orders.CurrentOrder;
            // Judge at once, before the animation moves anything.
            if (order != null) evaluator.Evaluate(order);
            serveRoutine = StartCoroutine(ServeRoutine(order));
        }

        private IEnumerator ServeRoutine(OrderData order)
        {
            yield return sandwichView.PlayServeRoutine();

            if (TryCollectPayment(order))
            {
                QualityEvaluationResult result = order.Evaluation;
                yield return customers.PlayReactionRoutine(order, result, reactionDuration);

                IsShowingResult = true;
                ResultReady?.Invoke(order, result);
                while (IsShowingResult) yield return null;

                yield return customers.PlayLeaveRoutine();
            }
            serveRoutine = null;
            BeginNextOrderOrEndDay();
        }

        /// <summary>The only place where an order turns into money. Ingredients were already paid in the shop.</summary>
        private bool TryCollectPayment(OrderData order)
        {
            if (order == null || order != orders.CurrentOrder) return false;
            LastPayment = order.Evaluation.reward.Total;
            accounts.RecordSale(order.Evaluation.reward, order.Evaluation.score);
            progress.RegisterCustomerServed();
            return orders.CompleteOrder(order);
        }

        // Without stock and money nobody else can be served, so waiting for them would be a dead end.
        private void BeginNextOrderOrEndDay()
        {
            if (RemainingCustomers > 0 && shop.CanContinue()) BeginNextOrder();
            else EndDay();
        }

        private void CancelServe()
        {
            IsShowingResult = false;
            if (serveRoutine == null) return;
            StopCoroutine(serveRoutine);
            serveRoutine = null;
        }
    }
}
