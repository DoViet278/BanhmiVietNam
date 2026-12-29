using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BanhMi.Tests
{
    /// <summary>Checks the rules with the real configuration of the game.</summary>
    public class ReputationConfigTests
    {
        private ReputationConfig config;

        [SetUp]
        public void SetUp() =>
            config = AssetDatabase.LoadAssetAtPath<ReputationConfig>("Assets/ScriptableObjects/Reputation/ReputationConfig.asset");

        private static QualityEvaluationResult Result(QualityRating rating, int timeScore = 100, bool timed = true) => new QualityEvaluationResult
        {
            rating = rating,
            criteria = { new QualityCriterion { id = QualityCriterionId.Time, applicable = timed, score = timeScore } }
        };

        [TestCase(QualityRating.Excellent, 5), TestCase(QualityRating.Good, 3), TestCase(QualityRating.Average, 1), TestCase(QualityRating.Poor, -2)]
        public void Change_FollowsTheRating(QualityRating rating, int expected)
        {
            Assert.AreEqual(expected, config.GetChange(Result(rating), 1f));
        }

        [Test]
        public void Change_CountsPatienceAndInfluence_ButLimitsTheLoss()
        {
            Assert.AreEqual(4, config.GetChange(Result(QualityRating.Excellent, 0), 1f), "Waited far too long");
            Assert.AreEqual(5, config.GetChange(Result(QualityRating.Excellent, 0, false), 1f), "Not measured, not punished");
            Assert.AreEqual(10, config.GetChange(Result(QualityRating.Excellent), 2f));
            Assert.AreEqual(-4, config.GetChange(Result(QualityRating.Poor, 0), 2f));
            Assert.AreEqual(-4, config.GetChange(Result(QualityRating.Poor), 50f));
        }

        [TestCase(0, 1), TestCase(49, 1), TestCase(50, 2), TestCase(149, 2), TestCase(150, 3), TestCase(299, 3), TestCase(300, 4),
         TestCase(499, 4), TestCase(500, 5), TestCase(99999, 5)]
        public void Level_FollowsFromThePoints(int points, int expected)
        {
            Assert.AreEqual(expected, config.GetLevelNumber(points));
        }

        [Test]
        public void ExtraCustomers_AverageOutToTheMultiplier()
        {
            foreach (float multiplier in config.Levels.Select(level => level.customerMultiplier))
            {
                foreach (int regular in new[] { 4, 6 })
                {
                    int[] days = Enumerable.Range(1, 100).Select(day => ReputationEffects.CountExtraCustomers(day, regular, multiplier)).ToArray();
                    Assert.AreEqual(regular * (multiplier - 1f) * 100f, days.Sum(), 0.01f, $"{regular} x {multiplier}");
                    Assert.LessOrEqual(days.Max() - days.Min(), 1, "No sudden rush");
                }
            }
            Assert.AreEqual(0, ReputationEffects.CountExtraCustomers(3, 4, 0.5f), "Never fewer than the regular customers");
        }

        [Test]
        public void Configuration_IsComplete()
        {
            Assert.AreEqual(5, config.Levels.Count);
            Assert.AreEqual(0, config.Levels[0].requiredPoints);
            CollectionAssert.IsOrdered(config.Levels.Select(level => level.requiredPoints).ToList());
            CollectionAssert.IsOrdered(config.Levels.Select(level => level.customerMultiplier).ToList());
            List<ReputationUnlock> unlocks = config.Levels.SelectMany(level => level.unlocks).ToList();
            CollectionAssert.AllItemsAreUnique(unlocks.Select(unlock => unlock.id).ToList());
            foreach (ReputationUnlock unlock in unlocks) Assert.IsTrue(unlock.available || unlock.customer == null, unlock.id);
            foreach (ReputationLevelData level in config.Levels.Skip(1))
            {
                Assert.Greater(level.moneyReward, 0);
                Assert.IsNotEmpty(level.unlocks);
                Assert.IsNotEmpty(level.customerRemarks);
                Assert.IsNotEmpty(level.congratulation);
            }
        }

        [Test]
        public void SaveData_WithoutReputation_GetsSafeDefaults()
        {
            SaveData data = JsonUtility.FromJson<SaveData>(@"{""version"":1,""money"":5000,""day"":3}");
            Assert.AreEqual(5000, data.money);
            Assert.AreEqual(0, data.reputation.points);
            Assert.AreEqual(1, data.reputation.highestLevel);
            Assert.IsEmpty(data.reputation.claimedLevels);
            Assert.IsEmpty(data.reputation.history);
        }
    }
}
