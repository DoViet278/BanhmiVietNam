using System;
using System.Collections.Generic;

namespace BanhMi
{
    public enum UpgradeRequirementType
    {
        Reputation,
        BusinessDay,
        ShopLevel,
        Upgrade,
        Recipe
    }

    /// <summary>One requirement and how much of it is done.</summary>
    public readonly struct UpgradeRequirement
    {
        public readonly UpgradeRequirementType Type;
        public readonly int Current;
        public readonly int Required;
        /// <summary>Only for <see cref="UpgradeRequirementType.Upgrade"/>.</summary>
        public readonly UpgradeData Upgrade;
        /// <summary>Only for <see cref="UpgradeRequirementType.Recipe"/>.</summary>
        public readonly RecipeData Recipe;

        public bool IsMet => Current >= Required;
        public float Progress => Required <= 0 || IsMet ? 1f : Math.Max(0f, Current / (float)Required);

        public UpgradeRequirement(UpgradeRequirementType type, int current, int required, UpgradeData upgrade = null,
            RecipeData recipe = null)
        {
            Type = type;
            Current = current;
            Required = required;
            Upgrade = upgrade;
            Recipe = recipe;
        }
    }

    /// <summary>The state of the business, as far as upgrades care about it.</summary>
    public struct UpgradeConditions
    {
        public int Reputation;
        public int Day;
        public int ShopLevel;
        public Func<UpgradeData, int> GetLevel;
        public Func<RecipeData, bool> IsRecipeUnlocked;
    }

    /// <summary>Requirements and statistics without scene access, so they can be unit tested.</summary>
    public static class UpgradeRules
    {
        public static List<UpgradeRequirement> GetRequirements(UpgradeRequirements needed, UpgradeConditions now)
        {
            var result = new List<UpgradeRequirement>();
            if (needed == null) return result;

            void Add(UpgradeRequirementType type, int current, int required)
            {
                if (required > 0) result.Add(new UpgradeRequirement(type, current, required));
            }
            Add(UpgradeRequirementType.Reputation, now.Reputation, needed.reputation);
            Add(UpgradeRequirementType.BusinessDay, now.Day, needed.businessDay);
            Add(UpgradeRequirementType.ShopLevel, now.ShopLevel, needed.shopLevel);
            foreach (RequiredUpgrade item in needed.upgrades)
            {
                if (item.upgrade == null) continue;
                result.Add(new UpgradeRequirement(UpgradeRequirementType.Upgrade, now.GetLevel(item.upgrade), Math.Max(1, item.level), item.upgrade));
            }
            foreach (RecipeData recipe in needed.recipes)
            {
                if (recipe == null) continue;
                result.Add(new UpgradeRequirement(UpgradeRequirementType.Recipe, now.IsRecipeUnlocked(recipe) ? 1 : 0, 1, null, recipe));
            }
            return result;
        }

        /// <summary>
        /// Sum of all bought levels. Always counted from the levels and never added up over time, so
        /// loading a game or asking twice cannot apply an upgrade twice.
        /// </summary>
        public static float GetBonus(ShopStat stat, IEnumerable<UpgradeData> upgrades, Func<UpgradeData, int> getLevel)
        {
            // Decimal, so that 0.1 + 0.2 stays 0.3 on the upgrade screen.
            decimal sum = 0;
            foreach (UpgradeData upgrade in upgrades)
            {
                if (upgrade == null) continue;
                int level = getLevel(upgrade);
                for (int i = 1; i <= level && i <= upgrade.MaxLevel; i++) sum += (decimal)GetBonus(stat, upgrade.GetLevel(i));
            }
            return (float)sum;
        }

        /// <summary>What one level adds.</summary>
        public static float GetBonus(ShopStat stat, UpgradeLevelData level)
        {
            float sum = 0f;
            if (level != null) foreach (ShopStatBonus bonus in level.bonuses) if (bonus.stat == stat) sum += bonus.amount;
            return sum;
        }
    }
}
