using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace BanhMi.Tests
{
    /// <summary>The upgrade rules, and whether the upgrade assets of the game make sense.</summary>
    public class UpgradeTests
    {
        private static ProgressionData Data() => AssetDatabase.LoadAssetAtPath<ProgressionData>(
            AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:ProgressionData").Single()));

        private static UpgradeData Get(string id) => Data().Upgrades.Single(item => item.Id == id);

        private static float Bonus(ShopStat stat, params (string id, int level)[] owned) => UpgradeRules.GetBonus(stat, Data().Upgrades,
            upgrade => owned.Where(item => item.id == upgrade.Id).Select(item => item.level).FirstOrDefault());

        [Test]
        public void Bonuses_AreTheSumOfAllBoughtLevels()
        {
            Assert.AreEqual(0f, Bonus(ShopStat.CustomersPerDay));
            Assert.AreEqual(2f, Bonus(ShopStat.CustomersPerDay, ("bigger_sign", 1)));
            Assert.AreEqual(2f, Bonus(ShopStat.CustomersPerDay, ("bigger_sign", 3)), "Higher levels bring attraction instead");
            Assert.AreEqual(0.1f, Bonus(ShopStat.CustomerAttraction, ("bigger_sign", 3)), 0.0001f);
            Assert.AreEqual(0.3f, Bonus(ShopStat.CuttingTolerance, ("chef_knife", 2)), 0.0001f);
            Assert.AreEqual(25f + 35f, Bonus(ShopStat.StorageCapacity, ("storage", 2), ("shop_stage", 2)));
            Assert.AreEqual(0.2f, Bonus(ShopStat.CustomerPatience, ("waiting_area", 1), ("shop_stage", 1)), 0.0001f);
        }

        [Test]
        public void Bonus_IgnoresLevelsThatDoNotExist() =>
            Assert.AreEqual(1f, Bonus(ShopStat.ToastingSpeed, ("faster_oven", 99)), 0.0001f);

        [Test]
        public void Requirements_CoverEveryType()
        {
            UpgradeRequirements needed = Get("shop_stage").GetLevel(3).requirements;
            var now = new UpgradeConditions
            {
                Reputation = 300, Day = 10, ShopLevel = 3, GetLevel = _ => 2, IsRecipeUnlocked = _ => true
            };
            List<UpgradeRequirement> all = UpgradeRules.GetRequirements(needed, now);
            CollectionAssert.AreEquivalent(new[]
            {
                UpgradeRequirementType.Reputation, UpgradeRequirementType.BusinessDay, UpgradeRequirementType.Upgrade,
                UpgradeRequirementType.Recipe
            }, all.Select(item => item.Type));
            Assert.IsTrue(all.All(item => item.IsMet));

            now.Reputation = 299;
            now.IsRecipeUnlocked = _ => false;
            Assert.AreEqual(2, UpgradeRules.GetRequirements(needed, now).Count(item => !item.IsMet));
            Assert.AreEqual(0, UpgradeRules.GetRequirements(null, now).Count);
        }

        [Test]
        public void Assets_AreComplete()
        {
            ProgressionData data = Data();
            CollectionAssert.AllItemsAreUnique(data.Upgrades.Select(item => item.Id));
            foreach (UpgradeData upgrade in data.Upgrades)
            {
                Assert.IsNotEmpty(upgrade.DisplayName, upgrade.Id);
                Assert.IsNotNull(upgrade.Icon, upgrade.Id);
                Assert.IsTrue(upgrade.Available, upgrade.Id);
                for (int level = 1; level <= upgrade.MaxLevel; level++)
                {
                    UpgradeLevelData item = upgrade.GetLevel(level);
                    Assert.Greater(item.price, 0, upgrade.Id);
                    Assert.IsNotEmpty(item.bonuses, upgrade.Id + ": every level must do something");
                    Assert.IsTrue(item.bonuses.All(bonus => bonus.stat != ShopStat.None && bonus.amount > 0), upgrade.Id);
                    if (level > 1) Assert.Greater(item.price, upgrade.GetLevel(level - 1).price, upgrade.Id);
                }
            }
            Assert.AreEqual(5, data.Stages.Count);
            Assert.AreEqual(4, data.StageUpgrade.MaxLevel);
            CollectionAssert.Contains(data.Upgrades, data.StageUpgrade);
            CollectionAssert.AreEqual(new[] { ShopType.BasicCart, ShopType.UpgradedCart, ShopType.Stall, ShopType.Shop, ShopType.Brand },
                data.Stages.Select(stage => stage.Type));
            foreach (ShopStageData stage in data.Stages.Skip(1))
            {
                Assert.IsNotNull(stage.PreviewImage, stage.name);
                Assert.IsNotNull(stage.Background, stage.name);
                Assert.IsNotNull(stage.Counter, stage.name);
                Assert.IsNotEmpty(stage.Features, stage.name);
            }
        }

        /// <summary>Buys everything whose requirements are met, with unlimited money, reputation, time and recipes.</summary>
        [Test]
        public void EveryUpgrade_CanBeReached()
        {
            ProgressionData data = Data();
            var levels = data.Upgrades.ToDictionary(item => item, _ => 0);
            bool bought = true;
            while (bought)
            {
                bought = false;
                foreach (UpgradeData upgrade in data.Upgrades)
                {
                    UpgradeLevelData next = upgrade.GetLevel(levels[upgrade] + 1);
                    if (next == null || !UpgradeRules.GetRequirements(next.requirements, new UpgradeConditions
                    {
                        Reputation = 500, Day = 99, ShopLevel = 1 + levels[data.StageUpgrade], GetLevel = item => levels[item],
                        IsRecipeUnlocked = _ => true
                    }).All(item => item.IsMet)) continue;
                    levels[upgrade]++;
                    bought = true;
                }
            }
            foreach (UpgradeData upgrade in data.Upgrades) Assert.AreEqual(upgrade.MaxLevel, levels[upgrade], upgrade.Id);
        }

        [Test]
        public void Wording_ShowsNumbersInVietnamese()
        {
            Assert.AreEqual("+2 khách mỗi ngày", UpgradeFormat.Benefits(Get("bigger_sign").GetLevel(1)));
            Assert.AreEqual("+25% tốc độ nướng bánh\n+25% thời gian bánh vàng giòn", UpgradeFormat.Benefits(Get("faster_oven").GetLevel(2)));
            Assert.AreEqual("+100% tốc độ nướng bánh\n+50% thời gian bánh vàng giòn", UpgradeFormat.TotalBenefits(Get("faster_oven"), 3));
        }

        [Test]
        public void Cart_NeverHoldsMoreThanFits()
        {
            var cart = new ShoppingCart { SpaceFor = _ => 5 };
            IngredientData pate = AssetDatabase.FindAssets("t:IngredientData")
                .Select(guid => AssetDatabase.LoadAssetAtPath<IngredientData>(AssetDatabase.GUIDToAssetPath(guid))).First(item => item.Id == "pate");
            cart.Add(pate, 9);
            Assert.AreEqual(5, cart.GetQuantity(pate));
            cart.Add(pate, 1);
            Assert.AreEqual(5, cart.GetQuantity(pate));
            cart.Add(pate, -2);
            Assert.AreEqual(3, cart.GetQuantity(pate));
        }
    }
}
