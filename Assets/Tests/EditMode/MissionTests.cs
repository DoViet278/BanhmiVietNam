using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BanhMi.Tests
{
    /// <summary>The rules that pick and count missions, and whether the mission assets of the game make sense.</summary>
    public class MissionTests
    {
        private static T[] All<T>() where T : Object => AssetDatabase.FindAssets("t:" + typeof(T).Name)
            .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();

        private static DailyMissionConfig Config() => All<DailyMissionConfig>().Single();
        private static RecipeData Recipe(string id) => All<RecipeData>().Single(item => item.Id == id);
        private static CustomerData Guest(string id) => All<CustomerData>().Single(item => item.Id == id);
        private static DailyMissionData Get(string id) => Config().Find(id);

        private static readonly string[] StartRecipes = { "classic", "grilled_pork", "spicy" };
        private static readonly string[] StartGuests = { "student", "worker", "auntie" };

        /// <summary>A day like the game plans it: dishes and guests take turns.</summary>
        private static MissionConditions Day(int day, int customers, string[] recipes = null, string[] guests = null)
        {
            RecipeData[] menu = (recipes ?? StartRecipes).Select(Recipe).ToArray();
            CustomerData[] visitors = (guests ?? StartGuests).Select(Guest).ToArray();
            return new MissionConditions
            {
                Day = day,
                Recipes = Enumerable.Range(0, customers).Select(i => menu[i % menu.Length]).ToList(),
                Customers = Enumerable.Range(0, customers).Select(i => visitors[i % visitors.Length]).ToList(),
                ExpectedSales = Config().ExpectedSales,
                GetLevelPoints = level => level == 2 ? 50 : level == 3 ? 150 : -1,
                GetBestReputation = _ => 5
            };
        }

        private static List<DailyMissionData> Select(MissionConditions now, int seed, params string[] previous) =>
            DailyMissionSelector.Select(Config(), now, previous, new string[0], new System.Random(seed));

        private static bool IsPossible(string id, MissionConditions now) => DailyMissionSelector.IsPossible(Get(id), now, new string[0]);

        private static MissionObjectiveProgress Count(string id, params MissionEvent[] events)
        {
            MissionObjective objective = Get(id).Objectives[0];
            var progress = new MissionObjectiveProgress { target = objective.target };
            foreach (MissionEvent item in events) MissionObjectiveRules.Get(objective.type).Apply(objective, progress, item);
            return progress;
        }

        private static MissionEvent Order(int score, string recipe = "classic", string guest = "student", int paid = 25000, bool mistake = false)
        {
            var result = new QualityEvaluationResult
            {
                score = score, reward = new OrderReward { basePayment = paid },
                rating = score >= 90 ? QualityRating.Excellent : score >= 70 ? QualityRating.Good : QualityRating.Poor
            };
            if (mistake) result.mistakes.Add(new QualityFinding());
            return MissionEvent.OrderServed(new OrderData(1, Guest(guest), Recipe(recipe)), result);
        }

        [Test]
        public void EveryDay_GetsOneOfEachDifficulty_WithoutDuplicates()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                List<DailyMissionData> picked = Select(Day(1 + seed % 20, 4 + seed % 12), seed);
                CollectionAssert.AreEqual(new[] { MissionDifficulty.Easy, MissionDifficulty.Medium, MissionDifficulty.Hard },
                    picked.Select(item => item.Difficulty));
                CollectionAssert.AllItemsAreUnique(picked.Select(item => item.Id));
            }
        }

        [Test]
        public void PickedMissions_CanAlwaysBeDone()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                MissionConditions now = Day(1, 4);
                foreach (DailyMissionData mission in Select(now, seed))
                {
                    foreach (MissionObjective objective in mission.Objectives)
                    {
                        Assert.IsTrue(objective.recipe == null || StartRecipes.Contains(objective.RequiredRecipeId), mission.Id + " needs a locked recipe");
                        Assert.IsTrue(objective.customer == null || StartGuests.Contains(objective.RequiredCustomerId), mission.Id + " needs an unknown guest");
                        Assert.AreNotEqual(MissionObjectiveType.PurchaseUpgrades, objective.type, "Nothing can be bought");
                        MissionObjectiveRule rule = MissionObjectiveRules.Get(objective.type);
                        Assert.LessOrEqual(rule.GetTarget(objective, now), rule.GetReachable(objective, now), mission.Id);
                    }
                }
            }
        }

        [Test]
        public void Missions_OpenWithTheProgressOfThePlayer()
        {
            Assert.IsFalse(IsPossible("egg_morning", Day(5, 6)));
            Assert.IsTrue(IsPossible("egg_morning", Day(5, 6, new[] { "classic", "egg" })));
            Assert.IsFalse(IsPossible("strict_guest", Day(5, 6)));
            Assert.IsTrue(IsPossible("strict_guest", Day(5, 6, null, new[] { "student", "reviewer" })));
            Assert.IsFalse(IsPossible("busy_business", Day(5, 9)));
            Assert.IsTrue(IsPossible("busy_business", Day(5, 10)));
            Assert.IsFalse(IsPossible("big_sales", Day(5, 4)), "Four sandwiches do not bring in that much");
            Assert.IsTrue(IsPossible("big_sales", Day(5, 12)));

            MissionConditions now = Day(5, 4);
            now.ReputationPoints = 20;
            Assert.IsFalse(IsPossible("rising_star", now), "30 points are too many for four guests");
            now.ReputationPoints = 30;
            Assert.IsTrue(IsPossible("rising_star", now));
            now.ReputationLevel = 3;
            Assert.IsFalse(IsPossible("rising_star", now), "There is no higher level");
        }

        [Test]
        public void UpgradeMission_NeedsAnUpgradeThePlayerCanPay()
        {
            MissionConditions now = Day(3, 4);
            Assert.IsFalse(IsPossible("new_gear", now), "Nothing is for sale");
            now.Upgrades = new[] { All<UpgradeData>().Single(item => item.Id == "bigger_sign") };
            now.GetPrice = _ => 60000;
            now.Money = 59999;
            Assert.IsFalse(IsPossible("new_gear", now));
            now.Money = 60000;
            Assert.IsTrue(IsPossible("new_gear", now));
            now.Day = 2;
            Assert.IsFalse(IsPossible("new_gear", now), "Too early");
        }

        [Test]
        public void YesterdaysMissions_AreNotRepeated_WhileThereIsAChoice()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                MissionConditions now = Day(4, 6);
                string[] yesterday = Select(now, seed).Select(item => item.Id).ToArray();
                CollectionAssert.IsEmpty(Select(now, seed + 1000, yesterday).Select(item => item.Id).Intersect(yesterday));
            }
        }

        [Test]
        public void TooFewPossibleMissions_GiveFewerMissions()
        {
            Assert.AreEqual(0, Select(Day(1, 0), 1).Count);
            List<DailyMissionData> one = Select(Day(1, 1), 1);
            Assert.LessOrEqual(one.Count, 3);
            CollectionAssert.AllItemsAreUnique(one.Select(item => item.Id));
        }

        [Test]
        public void Orders_CountByTheirEvaluation()
        {
            Assert.AreEqual(2, Count("quality_matters", Order(80), Order(79), Order(100)).current);
            Assert.AreEqual(1, Count("perfect_sandwich", Order(89), Order(90)).current);
            Assert.AreEqual(1, Count("clean_streak", Order(95, mistake: true), Order(85)).current);
            Assert.AreEqual(1, Count("grilled_pork_fans", Order(20, "grilled_pork"), Order(100)).current);
            Assert.AreEqual(1, Count("serve_worker", Order(20, guest: "worker"), Order(100)).current);
            Assert.AreEqual(1, Count("recipe_variety", Order(50), Order(100)).current, "The same dish twice is one dish");
            Assert.AreEqual(2, Count("recipe_variety", Order(50), Order(100, "spicy")).current);
            Assert.AreEqual(3, Count("first_customers", Order(1), Order(1), Order(1), Order(1)).current, "Never above the target");
        }

        [Test]
        public void Sales_CountWhatTheCustomerPaid()
        {
            Assert.AreEqual(27000, Count("daily_earnings", Order(50, paid: 27000)).current);
            Assert.IsTrue(Count("daily_earnings", Order(50, paid: 27000), Order(50, paid: 30000)).IsDone);
            Assert.AreEqual(0, Count("daily_earnings", MissionEvent.UpgradeBought(All<UpgradeData>()[0], 1), MissionEvent.ReputationNow(9)).current);
        }

        [Test]
        public void Upgrades_CountOncePerLevel()
        {
            UpgradeData sign = All<UpgradeData>().Single(item => item.Id == "bigger_sign");
            var objective = new MissionObjective { type = MissionObjectiveType.PurchaseUpgrades, target = 3 };
            var progress = new MissionObjectiveProgress { target = 3 };
            foreach (int level in new[] { 1, 1, 2 })
            {
                MissionObjectiveRules.Get(objective.type).Apply(objective, progress, MissionEvent.UpgradeBought(sign, level));
            }
            Assert.AreEqual(2, progress.current);
        }

        [Test]
        public void EveryObjectiveType_HasARule()
        {
            foreach (MissionObjectiveType type in System.Enum.GetValues(typeof(MissionObjectiveType)))
            {
                Assert.IsNotNull(MissionObjectiveRules.Get(type), type.ToString());
            }
        }

        [Test]
        public void Assets_AreComplete()
        {
            DailyMissionConfig config = Config();
            Assert.AreEqual(All<DailyMissionData>().Length, config.Missions.Count, "Every mission is in the pool");
            CollectionAssert.AllItemsAreUnique(config.Missions.Select(item => item.Id));
            Assert.AreEqual(3, config.Slots.Count);
            foreach (DailyMissionData mission in config.Missions)
            {
                Assert.IsNotEmpty(mission.DisplayName, mission.Id);
                Assert.IsNotEmpty(mission.Description, mission.Id);
                Assert.IsNotNull(mission.Icon, mission.Id);
                Assert.Greater(mission.Reward.money + mission.Reward.reputation, 0, mission.Id);
                foreach (MissionObjective objective in mission.Objectives)
                {
                    Assert.IsTrue(MissionObjectiveRules.Get(objective.type).IsValid(objective), mission.Id);
                }
            }
        }
    }
}
