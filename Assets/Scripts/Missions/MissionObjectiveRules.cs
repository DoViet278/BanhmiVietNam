using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Something that happened in the game and may move a mission forward. Only one part is filled.</summary>
    public readonly struct MissionEvent
    {
        public readonly OrderData Order;
        public readonly QualityEvaluationResult Result;
        public readonly UpgradeData Upgrade;
        public readonly int UpgradeLevel;
        public readonly int ReputationPoints;

        private MissionEvent(OrderData order, QualityEvaluationResult result, UpgradeData upgrade, int level, int points)
        {
            Order = order;
            Result = result;
            Upgrade = upgrade;
            UpgradeLevel = level;
            ReputationPoints = points;
        }

        public bool IsReputation => ReputationPoints >= 0;

        public static MissionEvent OrderServed(OrderData order, QualityEvaluationResult result) => new MissionEvent(order, result, null, 0, -1);
        public static MissionEvent UpgradeBought(UpgradeData upgrade, int level) => new MissionEvent(null, null, upgrade, level, -1);
        public static MissionEvent ReputationNow(int points) => new MissionEvent(null, null, null, 0, Mathf.Max(0, points));
    }

    /// <summary>What the rest of the day offers. Decides which missions make sense today.</summary>
    public class MissionConditions
    {
        public int Day = 1;
        /// <summary>Expected orders until the evening. Both lists belong together, entry by entry.</summary>
        public IReadOnlyList<RecipeData> Recipes = Array.Empty<RecipeData>();
        public IReadOnlyList<CustomerData> Customers = Array.Empty<CustomerData>();
        /// <summary>Share of the menu prices that is expected to be earned.</summary>
        public float ExpectedSales = 1f;
        public int ReputationPoints;
        /// <summary>Counts from 1.</summary>
        public int ReputationLevel = 1;
        /// <summary>Points a level needs, or -1 when it does not exist.</summary>
        public Func<int, int> GetLevelPoints = _ => -1;
        /// <summary>The most reputation one order of this customer can bring.</summary>
        public Func<CustomerData, int> GetBestReputation = _ => 0;
        /// <summary>Upgrades that can be bought right now.</summary>
        public IReadOnlyList<UpgradeData> Upgrades = Array.Empty<UpgradeData>();
        public Func<UpgradeData, int> GetPrice = _ => 0;
        public int Money;
        public Func<IngredientData, bool> IsIngredientUnlocked = _ => true;
        public Func<DailyEventData, bool> IsEventActive = _ => false;

        public int CountOrders(MissionObjective objective)
        {
            int count = 0;
            for (int i = 0; i < Recipes.Count; i++) if (objective.Fits(Recipes[i], Customers[i])) count++;
            return count;
        }
    }

    /// <summary>How one type of objective works. Has no state, so one instance serves every mission.</summary>
    public abstract class MissionObjectiveRule
    {
        /// <summary>False when the asset misses something the type cannot do without.</summary>
        public virtual bool IsValid(MissionObjective objective) => objective.target > 0;

        public virtual int GetStart(MissionObjective objective, MissionConditions now) => 0;

        public virtual int GetTarget(MissionObjective objective, MissionConditions now) => objective.target;

        /// <summary>The highest value the player could still get to today.</summary>
        public abstract int GetReachable(MissionObjective objective, MissionConditions now);

        /// <summary>Counts an event, or ignores it.</summary>
        public abstract void Apply(MissionObjective objective, MissionObjectiveProgress progress, MissionEvent happened);
    }

    /// <summary>All types about finished orders: which orders count is written in the objective itself.</summary>
    public class CountOrdersRule : MissionObjectiveRule
    {
        private readonly Func<MissionObjective, bool> isComplete;

        public CountOrdersRule(Func<MissionObjective, bool> isComplete = null) => this.isComplete = isComplete;

        public override bool IsValid(MissionObjective objective) =>
            base.IsValid(objective) && (isComplete == null || isComplete(objective));

        public override int GetReachable(MissionObjective objective, MissionConditions now) => now.CountOrders(objective);

        public override void Apply(MissionObjective objective, MissionObjectiveProgress progress, MissionEvent happened)
        {
            if (happened.Order == null || !objective.Accepts(happened.Order, happened.Result)) return;
            progress.Add(GetAmount(happened.Result));
        }

        protected virtual int GetAmount(QualityEvaluationResult result) => 1;
    }

    /// <summary>What customers really paid. Gifts and rewards are not sales, and spending changes nothing.</summary>
    public class EarnMoneyRule : CountOrdersRule
    {
        public override int GetReachable(MissionObjective objective, MissionConditions now)
        {
            int sum = 0;
            for (int i = 0; i < now.Recipes.Count; i++)
            {
                if (objective.Fits(now.Recipes[i], now.Customers[i])) sum += now.Recipes[i].SellPrice;
            }
            return Mathf.FloorToInt(sum * now.ExpectedSales);
        }

        protected override int GetAmount(QualityEvaluationResult result) => result.reward.Total;
    }

    /// <summary>Orders the evaluation had nothing to criticise about.</summary>
    public class FlawlessOrdersRule : CountOrdersRule
    {
        protected override int GetAmount(QualityEvaluationResult result) => result.mistakes.Count == 0 ? 1 : 0;
    }

    public class DifferentRecipesRule : MissionObjectiveRule
    {
        public override int GetReachable(MissionObjective objective, MissionConditions now) =>
            now.Recipes.Where((recipe, i) => objective.Fits(recipe, now.Customers[i])).Distinct().Count();

        public override void Apply(MissionObjective objective, MissionObjectiveProgress progress, MissionEvent happened)
        {
            if (happened.Order != null && objective.Accepts(happened.Order, happened.Result)) progress.AddOnce(happened.Order.Recipe.Id);
        }
    }

    /// <summary>Counts in reputation points, so the bar shows how far the level still is.</summary>
    public class ReachReputationLevelRule : MissionObjectiveRule
    {
        public override bool IsValid(MissionObjective objective) => objective.target >= 0;

        public override int GetStart(MissionObjective objective, MissionConditions now) => now.ReputationPoints;

        public override int GetTarget(MissionObjective objective, MissionConditions now) =>
            now.GetLevelPoints(objective.target > 0 ? objective.target : now.ReputationLevel + 1);

        public override int GetReachable(MissionObjective objective, MissionConditions now) =>
            now.ReputationPoints + now.Customers.Sum(now.GetBestReputation);

        // Points can be lost again until the level was reached.
        public override void Apply(MissionObjective objective, MissionObjectiveProgress progress, MissionEvent happened)
        {
            if (happened.IsReputation) progress.current = Mathf.Min(progress.target, happened.ReputationPoints);
        }
    }

    public class PurchaseUpgradesRule : MissionObjectiveRule
    {
        /// <summary>As many of the cheapest upgrades as the money pays for.</summary>
        public override int GetReachable(MissionObjective objective, MissionConditions now)
        {
            int left = now.Money;
            return now.Upgrades.Where(item => Fits(objective, item)).Select(now.GetPrice).OrderBy(price => price)
                .TakeWhile(price => (left -= price) >= 0).Count();
        }

        public override void Apply(MissionObjective objective, MissionObjectiveProgress progress, MissionEvent happened)
        {
            // A level is bought only once in a game, so its name is a safe key.
            if (happened.Upgrade != null && Fits(objective, happened.Upgrade))
            {
                progress.AddOnce(happened.Upgrade.Id + ":" + happened.UpgradeLevel);
            }
        }

        private static bool Fits(MissionObjective objective, UpgradeData upgrade) =>
            objective.upgrade == null || objective.upgrade == upgrade;
    }

    /// <summary>The rule of every objective type. A new type needs an enum value, a rule and one line here.</summary>
    public static class MissionObjectiveRules
    {
        private static readonly Dictionary<MissionObjectiveType, MissionObjectiveRule> Rules =
            new Dictionary<MissionObjectiveType, MissionObjectiveRule>
            {
                { MissionObjectiveType.CompleteOrders, new CountOrdersRule() },
                { MissionObjectiveType.EarnMoney, new EarnMoneyRule() },
                { MissionObjectiveType.QualityOrders, new CountOrdersRule(objective => objective.HasQualityLimit) },
                { MissionObjectiveType.PrepareRecipe, new CountOrdersRule(objective => objective.recipe != null) },
                { MissionObjectiveType.DifferentRecipes, new DifferentRecipesRule() },
                { MissionObjectiveType.ServeCustomer, new CountOrdersRule(objective => objective.customer != null) },
                { MissionObjectiveType.FlawlessOrders, new FlawlessOrdersRule() },
                { MissionObjectiveType.ReachReputationLevel, new ReachReputationLevelRule() },
                { MissionObjectiveType.PurchaseUpgrades, new PurchaseUpgradesRule() }
            };

        /// <summary>Null when the type is not implemented. Such missions are never handed out.</summary>
        public static MissionObjectiveRule Get(MissionObjectiveType type) => Rules.TryGetValue(type, out MissionObjectiveRule rule) ? rule : null;
    }
}
