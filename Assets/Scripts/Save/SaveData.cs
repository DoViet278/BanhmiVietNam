using System;
using System.Collections.Generic;

namespace BanhMi
{
    [Serializable]
    public class StockEntry
    {
        public string id;
        public int quantity;
    }

    /// <summary>Everything that survives closing the game. Written as JSON, so only public fields.</summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>Raise it when old files need converting, and convert them in <see cref="SaveFile"/>.</summary>
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int money;
        public int day = 1;
        public int customersServed;
        public GamePhase phase;
        public int orderIndex;
        public int rescuesUsed;
        public TutorialStage tutorialStage;
        public DailyReport report = new DailyReport();
        public List<StockEntry> inventory = new List<StockEntry>();
        public List<string> unlockedIngredients = new List<string>();
        public List<string> unlockedRecipes = new List<string>();
        public List<string> upgrades = new List<string>();
        /// <summary>The latest judged orders, oldest first. Empty in files from before the evaluation existed.</summary>
        public List<QualityEvaluationResult> evaluations = new List<QualityEvaluationResult>();
        /// <summary>Files from before the reputation existed keep these starting values.</summary>
        public ReputationData reputation = new ReputationData();
        /// <summary>Customers the reputation brings on the saved day.</summary>
        public int extraCustomers;
        /// <summary>When recipes were unlocked while playing. The unlocked ones are listed in <see cref="unlockedRecipes"/>.</summary>
        public List<RecipeRuntimeData> recipes = new List<RecipeRuntimeData>();
        /// <summary>All orders ever served. Files from before the recipe book keep the -1.</summary>
        public int completedOrders = -1;
        /// <summary>What the waiting customer has asked for. Empty without a customer.</summary>
        public string currentRecipe = string.Empty;
        /// <summary>
        /// Levels of the shop upgrades, the stage of the shop included. The older <see cref="upgrades"/> is
        /// still written, and read for files that do not have this list.
        /// </summary>
        public List<ShopUpgradeRuntimeData> shopUpgrades = new List<ShopUpgradeRuntimeData>();
        /// <summary>Files from before the missions existed keep day 0, so missions are handed out after loading.</summary>
        public DailyMissionSaveData dailyMissions = new DailyMissionSaveData();
        /// <summary>Files from before the regular customers existed start without any acquaintance.</summary>
        public CustomerSaveData customers = new CustomerSaveData();
        /// <summary>Who comes on the saved day. Day 0 in older files, so the rest of their day is planned again.</summary>
        public VisitPlan visitPlan = new VisitPlan();
        /// <summary>Files from before the events existed have none until the next morning.</summary>
        public DailyEventSaveData dailyEvents = new DailyEventSaveData();
    }
}
