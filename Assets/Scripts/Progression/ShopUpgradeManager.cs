using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>What the player can do with an upgrade right now.</summary>
    public enum UpgradeStatus
    {
        Available,
        NotEnoughMoney,
        RequirementsNotMet,
        MaxLevel,
        ComingSoon
    }

    /// <summary>
    /// Owns the levels of all shop upgrades, sells the next ones, and is the only source of
    /// <see cref="ShopStat"/> values. The stage of the shop is the level of one of these upgrades.
    /// It knows nothing about the UI.
    /// </summary>
    public class ShopUpgradeManager : MonoBehaviour
    {
        [SerializeField] private ProgressionData data;
        [SerializeField] private BusinessSettings settings;
        [SerializeField] private MoneyManager money;
        [SerializeField] private DailyReportManager accounts;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private GameProgress progress;
        [SerializeField] private BusinessProgressionManager progression;
        [SerializeField] private GameManager game;

        private readonly Dictionary<UpgradeData, ShopUpgradeRuntimeData> states = new Dictionary<UpgradeData, ShopUpgradeRuntimeData>();
        private bool purchasing;

        public IReadOnlyList<UpgradeData> Upgrades => data.Upgrades;
        public UpgradeData StageUpgrade => data.StageUpgrade;
        /// <summary>For saving. Contains only upgrades that were bought or opened.</summary>
        public IEnumerable<ShopUpgradeRuntimeData> States => states.Values;

        /// <summary>1 = the cart of the first day.</summary>
        public int ShopLevel => 1 + GetLevel(data.StageUpgrade);
        public int MaxShopLevel => data.Stages.Count;
        public ShopStageData Stage => GetStage(ShopLevel);
        /// <summary>Bought levels of all upgrades together.</summary>
        public int TotalUpgrades => states.Values.Sum(item => item.level);
        public int TotalMoneySpent => states.Values.Sum(item => item.moneySpent);

        /// <summary>Paid and applied, with the new level. Raised once per purchase, never while loading.</summary>
        public event Action<UpgradeData, int> UpgradePurchased;
        /// <summary>The shop reached a new stage. Raised after <see cref="UpgradePurchased"/>.</summary>
        public event Action<ShopStageData> StageChanged;
        /// <summary>The requirements of this level were met for the first time.</summary>
        public event Action<UpgradeData, int> LevelUnlocked;
        /// <summary>Levels or statistics may have changed, also after loading.</summary>
        public event Action Changed;

        private void OnEnable()
        {
            reputation.ReputationChanged += HandleReputationChanged;
            progression.RecipeUnlocked += HandleRecipeUnlocked;
            game.DayStarted += HandleDayStarted;
        }

        private void OnDisable()
        {
            reputation.ReputationChanged -= HandleReputationChanged;
            progression.RecipeUnlocked -= HandleRecipeUnlocked;
            game.DayStarted -= HandleDayStarted;
        }

        // ---- questions

        public int GetLevel(UpgradeData upgrade) => Find(upgrade)?.level ?? 0;

        /// <summary>The level that can be bought next, or null at the maximum.</summary>
        public UpgradeLevelData GetNextLevel(UpgradeData upgrade) => upgrade != null ? upgrade.GetLevel(GetLevel(upgrade) + 1) : null;

        /// <param name="level">Counts from 1.</param>
        public ShopStageData GetStage(int level) =>
            data.Stages.Count == 0 ? null : data.Stages[Mathf.Clamp(level, 1, data.Stages.Count) - 1];

        /// <summary>Current value: the normal value plus everything the player has bought.</summary>
        public float GetStat(ShopStat stat) => settings.GetBaseValue(stat) + UpgradeRules.GetBonus(stat, data.Upgrades, GetLevel);

        public int GetWholeStat(ShopStat stat) => Mathf.RoundToInt(GetStat(stat));

        /// <summary>What the next level still asks for, met ones included. Empty at the maximum level.</summary>
        public List<UpgradeRequirement> GetRequirements(UpgradeData upgrade) =>
            UpgradeRules.GetRequirements(GetNextLevel(upgrade)?.requirements, new UpgradeConditions
            {
                Reputation = reputation.Points,
                Day = progress.CurrentDay,
                ShopLevel = ShopLevel,
                GetLevel = GetLevel,
                IsRecipeUnlocked = progression.IsUnlocked
            });

        public UpgradeStatus GetStatus(UpgradeData upgrade)
        {
            if (upgrade == null || !upgrade.Available) return UpgradeStatus.ComingSoon;
            UpgradeLevelData next = GetNextLevel(upgrade);
            if (next == null) return UpgradeStatus.MaxLevel;
            if (!IsNextLevelUnlocked(upgrade)) return UpgradeStatus.RequirementsNotMet;
            return money.CanAfford(next.price) ? UpgradeStatus.Available : UpgradeStatus.NotEnoughMoney;
        }

        /// <summary>Requirements that were met once count forever.</summary>
        public bool IsNextLevelUnlocked(UpgradeData upgrade) =>
            (Find(upgrade)?.unlockedLevel ?? 0) > GetLevel(upgrade) || GetRequirements(upgrade).TrueForAll(item => item.IsMet);

        // ---- buying

        /// <summary>
        /// Pays for one level and applies it, or changes nothing at all.
        /// </summary>
        /// <param name="level">The level the player agreed to buy. A second tap on the same offer is refused,
        /// because that level is owned by then.</param>
        public bool TryPurchase(UpgradeData upgrade, int level)
        {
            if (purchasing || level != GetLevel(upgrade) + 1 || GetStatus(upgrade) != UpgradeStatus.Available) return false;

            purchasing = true;
            try
            {
                if (!PayAndRaiseLevel(upgrade)) return false;
            }
            finally
            {
                purchasing = false;
            }

            // Everything is final from here on; the rest only spreads the news.
            UpgradeLevelData bought = upgrade.GetLevel(level);
            progression.UnlockIngredients(bought.unlockedIngredients);
            foreach (RecipeData recipe in bought.unlockedRecipes) progression.UnlockRecipe(recipe);
            Changed?.Invoke();
            UpgradePurchased?.Invoke(upgrade, level);
            if (upgrade == data.StageUpgrade) StageChanged?.Invoke(Stage);
            CheckRequirements();
            return true;
        }

        /// <summary>
        /// The level is raised first and taken back when the money did not move. So the two can never
        /// disagree, not even when something that listens to the balance fails.
        /// </summary>
        private bool PayAndRaiseLevel(UpgradeData upgrade)
        {
            int price = GetNextLevel(upgrade).price;
            int balance = money.Balance;
            bool existed = states.ContainsKey(upgrade);
            ShopUpgradeRuntimeData state = GetOrAdd(upgrade);
            state.level++;
            state.moneySpent += price;
            bool paid = false;
            try
            {
                paid = accounts.TryPayUpgrade(price);
            }
            finally
            {
                if (!paid && money.Balance == balance)
                {
                    state.level--;
                    state.moneySpent -= price;
                    if (!existed) states.Remove(upgrade);
                }
            }
            return paid;
        }

        // ---- progress

        /// <summary>Remembers levels whose requirements are met now. Safe to call at any time.</summary>
        public void CheckRequirements()
        {
            var opened = new List<(UpgradeData upgrade, int level)>();
            foreach (UpgradeData upgrade in data.Upgrades)
            {
                if (upgrade == null || !upgrade.Available) continue;
                int next = GetLevel(upgrade) + 1;
                List<UpgradeRequirement> requirements = GetRequirements(upgrade);
                if (requirements.Count == 0 || (Find(upgrade)?.unlockedLevel ?? 0) >= next
                    || !requirements.TrueForAll(item => item.IsMet)) continue;
                GetOrAdd(upgrade).unlockedLevel = next;
                opened.Add((upgrade, next));
            }
            if (opened.Count == 0) return;
            Changed?.Invoke();
            foreach ((UpgradeData upgrade, int level) in opened) LevelUnlocked?.Invoke(upgrade, level);
        }

        public void ResetProgress() => Restore(null, null);

        /// <summary>Continues with saved levels. Nothing is paid and no purchase is announced.</summary>
        /// <param name="ownedIds">From files that were written when upgrades had no levels.</param>
        public void Restore(IEnumerable<ShopUpgradeRuntimeData> saved, ICollection<string> ownedIds)
        {
            states.Clear();
            List<ShopUpgradeRuntimeData> known = saved?.Where(item => item != null).ToList() ?? new List<ShopUpgradeRuntimeData>();
            foreach (UpgradeData upgrade in data.Upgrades)
            {
                if (upgrade == null || states.ContainsKey(upgrade)) continue;
                ShopUpgradeRuntimeData item = known.Find(entry => entry.upgradeId == upgrade.Id);
                if (item != null)
                {
                    // A level can disappear when the game is changed later.
                    ShopUpgradeRuntimeData state = GetOrAdd(upgrade);
                    state.level = Mathf.Clamp(item.level, 0, upgrade.MaxLevel);
                    state.moneySpent = Mathf.Max(0, item.moneySpent);
                    state.unlockedLevel = Mathf.Max(0, item.unlockedLevel);
                }
                else if (ownedIds != null && ownedIds.Contains(upgrade.Id) && upgrade.MaxLevel > 0)
                {
                    ShopUpgradeRuntimeData state = GetOrAdd(upgrade);
                    state.level = 1;
                    state.moneySpent = upgrade.GetLevel(1).price;
                }
            }
            Changed?.Invoke();
        }

        private ShopUpgradeRuntimeData Find(UpgradeData upgrade) =>
            upgrade != null && states.TryGetValue(upgrade, out ShopUpgradeRuntimeData state) ? state : null;

        private ShopUpgradeRuntimeData GetOrAdd(UpgradeData upgrade)
        {
            if (!states.TryGetValue(upgrade, out ShopUpgradeRuntimeData state))
            {
                state = new ShopUpgradeRuntimeData { upgradeId = upgrade.Id };
                states.Add(upgrade, state);
            }
            return state;
        }

        private void HandleReputationChanged(ReputationChange change) => CheckRequirements();

        private void HandleRecipeUnlocked(RecipeData recipe) => CheckRequirements();

        private void HandleDayStarted(int day) => CheckRequirements();
    }
}
