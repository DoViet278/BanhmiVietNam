using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Starts the game, either from the save file or from the beginning, and saves after every
    /// important step. It copies state between the systems and <see cref="SaveData"/> and has no rules
    /// of its own.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        [SerializeField] private IngredientCatalog catalog;
        [SerializeField] private GameManager game;
        [SerializeField] private MoneyManager money;
        [SerializeField] private InventoryManager inventory;
        [SerializeField] private GameProgress progress;
        [SerializeField] private DailyReportManager accounts;
        [SerializeField] private OrderManager orders;
        [SerializeField] private CookingManager cooking;
        [SerializeField] private CucumberCuttingController cutting;
        [SerializeField] private IngredientShopManager shop;
        [SerializeField] private BusinessProgressionManager progression;
        [SerializeField] private BankruptcyManager bankruptcy;
        [SerializeField] private TutorialManager tutorial;
        [SerializeField] private OrderEvaluator evaluator;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private ReputationEffects reputationEffects;
        [SerializeField] private RecipeUnlockManager recipes;
        [SerializeField] private ShopUpgradeManager upgrades;
        [SerializeField] private DailyMissionManager missions;
        [SerializeField] private RegularCustomerManager regulars;
        [SerializeField] private CustomerVisitPlanner visits;
        [SerializeField] private DailyEventManager events;

        private Coroutine pending;
        private bool started;

        private void OnEnable()
        {
            game.PhaseChanged += HandlePhaseChanged;
            game.NewGameStarted += HandleNewGameStarted;
            orders.OrderCompleted += HandleOrderCompleted;
            shop.Purchased += HandlePurchased;
            progression.Changed += RequestSave;
            reputation.Changed += RequestSave;
            recipes.BookUpdated += RequestSave;
            upgrades.Changed += RequestSave;
            missions.Changed += RequestSave;
            regulars.Changed += RequestSave;
            events.Changed += RequestSave;
            tutorial.StageChanged += HandleStageChanged;
        }

        private void OnDisable()
        {
            game.PhaseChanged -= HandlePhaseChanged;
            game.NewGameStarted -= HandleNewGameStarted;
            orders.OrderCompleted -= HandleOrderCompleted;
            shop.Purchased -= HandlePurchased;
            progression.Changed -= RequestSave;
            reputation.Changed -= RequestSave;
            recipes.BookUpdated -= RequestSave;
            upgrades.Changed -= RequestSave;
            missions.Changed -= RequestSave;
            regulars.Changed -= RequestSave;
            events.Changed -= RequestSave;
            tutorial.StageChanged -= HandleStageChanged;
            pending = null;
        }

        // Every listener subscribed in OnEnable, so by Start the whole scene is ready.
        private void Start()
        {
            SaveData data = SaveFile.Read();
            started = true;
            if (data != null) Apply(data);
            else game.StartNewGame();
        }

        // Android may end a paused app without any further notice.
        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        private void OnApplicationQuit() => SaveNow();

        public void SaveNow()
        {
            if (started) SaveFile.Write(Capture());
        }

        /// <summary>Several systems change together, so wait for all of them and write once.</summary>
        private void RequestSave()
        {
            if (started && pending == null) pending = StartCoroutine(SaveAtEndOfFrame());
        }

        private IEnumerator SaveAtEndOfFrame()
        {
            yield return null;
            pending = null;
            SaveNow();
        }

        private SaveData Capture()
        {
            var data = new SaveData
            {
                money = money.Balance,
                day = progress.CurrentDay,
                customersServed = progress.CustomersServed,
                phase = game.Phase,
                orderIndex = orders.ResumeIndex,
                rescuesUsed = bankruptcy.RescuesUsed,
                tutorialStage = tutorial.Stage,
                report = accounts.Today,
                unlockedIngredients = progression.UnlockedIngredients.Select(item => item.Id).ToList(),
                unlockedRecipes = progression.UnlockedRecipes.Select(item => item.Id).ToList(),
                upgrades = upgrades.States.Where(item => item.level > 0).Select(item => item.upgradeId).ToList(),
                shopUpgrades = upgrades.States.ToList(),
                dailyMissions = missions.Data,
                customers = regulars.Data,
                visitPlan = visits.Plan,
                dailyEvents = events.Data,
                evaluations = evaluator.History.ToList(),
                reputation = reputation.Data,
                extraCustomers = reputationEffects.ExtraCustomersToday,
                recipes = recipes.Records.ToList(),
                completedOrders = recipes.CompletedOrders,
                currentRecipe = orders.CurrentOrder != null ? orders.CurrentOrder.Recipe.Id : string.Empty
            };
            foreach (IngredientData ingredient in catalog.Ingredients)
            {
                AddStock(data, ingredient);
                if (ingredient.PreparedForm != null) AddStock(data, ingredient.PreparedForm);
            }
            return data;
        }

        /// <summary>An unfinished sandwich is not saved; its ingredients are, so nothing is lost.</summary>
        private void AddStock(SaveData data, IngredientData ingredient)
        {
            int quantity = inventory.GetQuantity(ingredient);
            bool unsold = game.Phase == GamePhase.Open && orders.CurrentOrder != null;
            if (unsold) quantity += cooking.Sandwich.GetCount(ingredient);
            if (ingredient.Handling == IngredientHandling.CutFirst && cutting.HasUncutCucumber) quantity++;
            data.inventory.Add(new StockEntry { id = ingredient.Id, quantity = quantity });
        }

        private void Apply(SaveData data)
        {
            progression.Restore(data.unlockedIngredients, data.unlockedRecipes);
            upgrades.Restore(data.shopUpgrades, data.upgrades);
            // Older files did not count served orders, but the order number is almost the same.
            recipes.Restore(data.recipes, data.completedOrders >= 0 ? data.completedOrders : data.orderIndex);
            money.Restore(data.money);
            var stock = new Dictionary<string, int>();
            foreach (StockEntry entry in data.inventory) stock[entry.id] = entry.quantity;
            inventory.Restore(catalog, stock);
            // Before the day: the number of customers depends on it.
            reputation.Restore(data.reputation);
            reputationEffects.RestorePlan(data.extraCustomers);
            events.Restore(data.dailyEvents, data.day);
            progress.Restore(data.day, data.customersServed);
            accounts.Restore(data.report);
            regulars.Restore(data.customers);
            visits.Restore(data.visitPlan);
            orders.ResetSequence(data.orderIndex, data.currentRecipe);
            bankruptcy.Restore(data.rescuesUsed);
            evaluator.RestoreHistory(data.evaluations);
            missions.Restore(data.dailyMissions);
            game.Resume(Enum.IsDefined(typeof(GamePhase), data.phase) ? data.phase : GamePhase.Preparing);
            // Requirements may be met already, for example by the reputation of an older file.
            recipes.CheckRequirements();
            upgrades.CheckRequirements();
            // Only does something when the saved day has no missions yet.
            missions.EnsureMissions();
            tutorial.Begin(Enum.IsDefined(typeof(TutorialStage), data.tutorialStage) ? data.tutorialStage : TutorialStage.Done);
        }

        private void HandlePhaseChanged(GamePhase phase) => RequestSave();

        private void HandleOrderCompleted(OrderData order, QualityEvaluationResult result) => RequestSave();

        private void HandleNewGameStarted() => evaluator.RestoreHistory(null);

        private void HandlePurchased(int amount) => RequestSave();

        private void HandleStageChanged(TutorialStage stage) => RequestSave();
    }
}
