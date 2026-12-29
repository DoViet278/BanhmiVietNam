using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Unlocks recipes as soon as their requirements are met and remembers when that happened. Nothing here
    /// ever locks a recipe again, so losing reputation later does no harm. The UI only listens.
    /// </summary>
    public class RecipeUnlockManager : MonoBehaviour
    {
        [SerializeField] private BusinessProgressionManager progression;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private OrderManager orders;
        [SerializeField] private GameManager game;
        [SerializeField] private GameProgress progress;
        [SerializeField] private MoneyManager money;
        [SerializeField] private ShopUpgradeManager upgrades;

        private readonly List<RecipeRuntimeData> records = new List<RecipeRuntimeData>();

        /// <summary>For saving.</summary>
        public IReadOnlyList<RecipeRuntimeData> Records => records;
        public IReadOnlyList<RecipeData> AllRecipes => progression.AllRecipes;
        /// <summary>Orders served since the business was founded.</summary>
        public int CompletedOrders { get; private set; }
        /// <summary>Unlocked recipes the player has not looked at yet.</summary>
        public int NewCount => records.FindAll(item => item.isNew).Count;

        /// <summary>Raised once per recipe, when it is already usable.</summary>
        public event Action<RecipeData> RecipeUnlocked;
        /// <summary>The player came closer to a locked recipe.</summary>
        public event Action ProgressChanged;
        /// <summary>The content of the recipe book changed, also after loading.</summary>
        public event Action BookUpdated;

        private void OnEnable()
        {
            progression.RecipeUnlocked += HandleRecipeUnlocked;
            // Not the general Changed event: that one is also raised while a game is being loaded or reset.
            reputation.ReputationChanged += HandleReputationChanged;
            orders.OrderCompleted += HandleOrderCompleted;
            upgrades.UpgradePurchased += HandleUpgradePurchased;
            game.DayStarted += HandleDayStarted;
            game.DayEnded += HandleDayEnded;
            game.NewGameStarted += HandleNewGameStarted;
        }

        private void OnDisable()
        {
            progression.RecipeUnlocked -= HandleRecipeUnlocked;
            reputation.ReputationChanged -= HandleReputationChanged;
            orders.OrderCompleted -= HandleOrderCompleted;
            upgrades.UpgradePurchased -= HandleUpgradePurchased;
            game.DayStarted -= HandleDayStarted;
            game.DayEnded -= HandleDayEnded;
            game.NewGameStarted -= HandleNewGameStarted;
        }

        public bool IsUnlocked(RecipeData recipe) => progression.IsUnlocked(recipe);

        public bool IsNew(RecipeData recipe) => Find(recipe)?.isNew ?? false;

        /// <summary>Recipes that are known from the start count as unlocked on day 1.</summary>
        public int GetUnlockDay(RecipeData recipe) => Find(recipe)?.unlockedDay ?? 1;

        /// <summary>
        /// Whether customers may ask for it today. A recipe that opens while the stall is selling waits
        /// until the next morning, because its ingredients could not be bought in time.
        /// </summary>
        public bool IsOnMenu(RecipeData recipe) =>
            IsUnlocked(recipe) && (Find(recipe)?.menuDay ?? 1) <= progress.CurrentDay;

        public void CollectMenu(List<RecipeData> target)
        {
            target.Clear();
            foreach (RecipeData recipe in progression.UnlockedRecipes) if (IsOnMenu(recipe)) target.Add(recipe);
        }

        public List<RecipeRequirement> GetRequirements(RecipeData recipe) =>
            RecipeUnlockRules.GetRequirements(recipe.Unlock, GetStatus());

        /// <summary>The next recipe whose unlock message was not confirmed yet, or null.</summary>
        public RecipeData GetUnannounced()
        {
            RecipeRuntimeData record = records.Find(item => !item.announced);
            return record != null ? progression.FindRecipe(record.recipeId) : null;
        }

        public void MarkAnnounced(RecipeData recipe)
        {
            RecipeRuntimeData record = Find(recipe);
            if (record == null || record.announced) return;
            record.announced = true;
            BookUpdated?.Invoke();
        }

        public void MarkSeen(RecipeData recipe)
        {
            RecipeRuntimeData record = Find(recipe);
            if (record == null || !record.isNew) return;
            record.isNew = false;
            BookUpdated?.Invoke();
        }

        /// <summary>Unlocks everything whose requirements are met. Safe to call at any time.</summary>
        public void CheckRequirements()
        {
            // One recipe can be the requirement of another, so repeat until nothing changes.
            bool changed;
            do
            {
                changed = false;
                foreach (RecipeData recipe in progression.AllRecipes)
                {
                    if (recipe == null || IsUnlocked(recipe) || !RecipeUnlockRules.CanUnlock(recipe.Unlock, GetStatus())) continue;
                    changed |= progression.UnlockRecipe(recipe);
                }
            } while (changed);
        }

        /// <summary>
        /// Continues with saved progress. Call it after <see cref="BusinessProgressionManager.Restore"/>, and
        /// <see cref="CheckRequirements"/> once every other system is restored.
        /// </summary>
        public void Restore(IEnumerable<RecipeRuntimeData> saved, int completedOrders)
        {
            records.Clear();
            CompletedOrders = Mathf.Max(0, completedOrders);
            if (saved != null)
            {
                foreach (RecipeRuntimeData item in saved)
                {
                    // Skip recipes that were removed from the game, and duplicates.
                    bool valid = item != null && progression.IsUnlocked(progression.FindRecipe(item.recipeId))
                        && !records.Exists(other => other.recipeId == item.recipeId);
                    if (valid) records.Add(item);
                }
            }
            BookUpdated?.Invoke();
        }

        private RecipeRuntimeData Find(RecipeData recipe) =>
            recipe != null ? records.Find(item => item.recipeId == recipe.Id) : null;

        private BusinessStatus GetStatus() => new BusinessStatus
        {
            Reputation = reputation.Points,
            Day = progress.CurrentDay,
            CompletedOrders = CompletedOrders,
            Money = money.Balance,
            ShopLevel = upgrades.ShopLevel,
            IsUnlocked = IsUnlocked
        };

        // Also covers recipes that come with an upgrade.
        private void HandleRecipeUnlocked(RecipeData recipe)
        {
            if (Find(recipe) != null) return;
            int day = progress.CurrentDay;
            records.Add(new RecipeRuntimeData
            {
                recipeId = recipe.Id,
                unlockedDay = day,
                menuDay = game.Phase == GamePhase.Preparing ? day : day + 1,
                isNew = true
            });
            RecipeUnlocked?.Invoke(recipe);
            BookUpdated?.Invoke();
        }

        private void HandleOrderCompleted(OrderData order, QualityEvaluationResult result)
        {
            CompletedOrders++;
            ReportProgress();
        }

        private void HandleReputationChanged(ReputationChange change) => ReportProgress();

        private void HandleUpgradePurchased(UpgradeData upgrade, int level) => ReportProgress();

        private void HandleDayStarted(int day) => ReportProgress();

        private void HandleDayEnded(DailyReport report) => ReportProgress();

        private void HandleNewGameStarted() => Restore(null, 0);

        private void ReportProgress()
        {
            CheckRequirements();
            ProgressChanged?.Invoke();
        }
    }
}
