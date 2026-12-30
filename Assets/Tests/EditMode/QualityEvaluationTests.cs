using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BanhMi.Tests
{
    /// <summary>Scores hand-written measurements with the real configuration of the game.</summary>
    public class QualityEvaluationTests
    {
        private QualityEvaluationConfig config;
        private QualityFeedbackData texts;
        private RewardConfig rewards;
        private QualityCriteriaRater rater;
        private RecipeData classic;
        private RecipeData pork;

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/ScriptableObjects/" + path + ".asset");

        [SetUp]
        public void SetUp()
        {
            config = Load<QualityEvaluationConfig>("Quality/QualityEvaluationConfig");
            texts = Load<QualityFeedbackData>("Quality/QualityFeedback");
            rewards = Load<RewardConfig>("Quality/RewardConfig");
            rater = new QualityCriteriaRater(config, Load<ToastSettings>("Settings/ToastSettings"), Load<CuttingSettings>("Settings/CuttingSettings"));
            classic = Load<RecipeData>("Recipes/Recipe_classic");
            pork = Load<RecipeData>("Recipes/Recipe_grilled_pork");
        }

        private static IngredientData Item(string id) => Load<IngredientData>("Ingredients/Ingredient_" + id);

        /// <summary>Measurements of a sandwich without any fault.</summary>
        private static CookingQualityData Perfect(RecipeData recipe)
        {
            var data = new CookingQualityData
            {
                Contents = new Dictionary<IngredientData, int> { { Item("baguette"), 1 } },
                HeatedSeconds = 5f,
                Spreads = new[] { "butter", "pate", "mayonnaise" }.Select(id => new SpreadSample { Ingredient = Item(id) }).ToList(),
                SliceIngredient = Item("cucumber_slice"),
                SliceThicknesses = new List<float>(),
                Pieces = new List<PlacedPiece>(),
                BreadWidth = 808f
            };
            foreach (RecipeIngredient item in recipe.Ingredients)
            {
                data.Contents[item.ingredient] = item.quantity;
                if (item.ingredient.IsSpread)
                {
                    SetSpread(data, item.ingredient, item.ingredient.Spread.targetCoverage * 1.1f);
                    continue;
                }
                for (int i = 0; i < item.quantity; i++)
                {
                    data.Pieces.Add(new PlacedPiece { Ingredient = item.ingredient, Position = new Vector2(-240 + i * 150, 0), InsideShare = 0.95f });
                    if (item.ingredient == data.SliceIngredient) data.SliceThicknesses.Add(40f);
                }
            }
            return data;
        }

        private static void SetSpread(CookingQualityData data, IngredientData spread, float coverage, float consistency = 0.8f, float thickness = 1f, float distribution = 0.9f)
        {
            int index = data.Spreads.FindIndex(sample => sample.Ingredient == spread);
            data.Spreads[index] = new SpreadSample { Ingredient = spread, Coverage = coverage, Consistency = consistency, Thickness = thickness, Distribution = distribution };
        }

        private QualityEvaluationResult Rate(CookingQualityData data, RecipeData recipe = null, float? seconds = 50f, float patience = 1f)
        {
            var findings = new List<QualityFinding>();
            var result = new QualityEvaluationResult { criteria = rater.Rate((recipe != null ? recipe : classic).Ingredients, data, seconds, patience, findings) };
            result.score = QualityScoreCalculator.Calculate(result.criteria);
            result.rating = config.GetRating(result.score).rating;
            QualityFeedbackGenerator.Write(result, findings, texts);
            return result;
        }

        private static int Score(QualityEvaluationResult result, QualityCriterionId id)
        {
            Assert.IsTrue(result.GetCriterion(id).applicable, id + " should apply");
            return result.GetCriterion(id).score;
        }

        [Test]
        public void Test01_PerfectOrder_IsExcellent()
        {
            QualityEvaluationResult result = Rate(Perfect(classic));
            Assert.AreEqual(100, result.score);
            Assert.AreEqual(QualityRating.Excellent, result.rating);
            Assert.IsEmpty(result.negativeFeedback);
            Assert.IsNotEmpty(result.positiveFeedback);
        }

        [Test]
        public void Test02_OmittedIngredient_LowersAccuracy()
        {
            CookingQualityData data = Perfect(classic);
            data.Contents.Remove(Item("cha_lua"));
            QualityEvaluationResult result = Rate(data);
            Assert.AreEqual(80, Score(result, QualityCriterionId.IngredientAccuracy), "One of five is missing");
            Assert.Less(result.score, 100);
            CollectionAssert.Contains(result.negativeFeedback, "Thiếu chả lụa");
            Assert.AreEqual("cha_lua", result.mistakes[0].ingredientId);
        }

        [Test]
        public void Test03_TooMuch_LowersQuantity_EvenByOnePiece()
        {
            CookingQualityData data = Perfect(classic);
            data.Contents[Item("cha_lua")] = 4;
            QualityEvaluationResult result = Rate(data);
            Assert.AreEqual(100, Score(result, QualityCriterionId.IngredientAccuracy));
            int oneExtra = Score(result, QualityCriterionId.Quantity);
            Assert.Less(oneExtra, 100);
            CollectionAssert.Contains(result.negativeFeedback, "Chả lụa bị dư: 4/3");

            data.Contents[Item("cha_lua")] = 6;
            Assert.Less(Score(Rate(data), QualityCriterionId.Quantity), oneExtra);
            data.Contents[Item("cha_lua")] = 1;
            CollectionAssert.Contains(Rate(data).negativeFeedback, "Chả lụa còn ít: 1/3");
        }

        [Test]
        public void QuantityTolerance_IsConfigurable()
        {
            QualityEvaluationConfig copy = UnityEngine.Object.Instantiate(config);
            var serialized = new SerializedObject(copy);
            serialized.FindProperty("quantityTolerance").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            rater = new QualityCriteriaRater(copy, Load<ToastSettings>("Settings/ToastSettings"), Load<CuttingSettings>("Settings/CuttingSettings"));
            CookingQualityData data = Perfect(classic);
            data.Contents[Item("cha_lua")] = 4;
            Assert.AreEqual(100, Score(Rate(data), QualityCriterionId.Quantity));
            data.Contents[Item("cha_lua")] = 5;
            Assert.Less(Score(Rate(data), QualityCriterionId.Quantity), 100);
            UnityEngine.Object.DestroyImmediate(copy);
        }

        [TestCase(0f, 0), TestCase(1.5f, 40), TestCase(3.2f, 70), TestCase(4f, 100), TestCase(6f, 100), TestCase(7f, 70), TestCase(8f, 0), TestCase(10f, 0)]
        public void Test04_Toasting_FollowsTheHeating(float seconds, int expected)
        {
            CookingQualityData data = Perfect(classic);
            data.HeatedSeconds = seconds;
            QualityEvaluationResult result = Rate(data);
            Assert.AreEqual(expected, Score(result, QualityCriterionId.Toasting));
            Assert.AreEqual(expected == 100 ? 0 : 1, result.negativeFeedback.Count);
        }

        [Test]
        public void Test05_Pate_NeedsEnoughAndEven_NotTooMuch()
        {
            IngredientData pate = Item("pate");
            float ideal = pate.Spread.targetCoverage;
            int Pate(float coverage, float consistency = 0.8f, float thickness = 1f, float distribution = 0.9f)
            {
                CookingQualityData data = Perfect(classic);
                SetSpread(data, pate, coverage, consistency, thickness, distribution);
                QualityEvaluationResult result = Rate(data);
                Assert.AreEqual(100, Score(result, QualityCriterionId.Butter), "Butter is judged on its own");
                return Score(result, QualityCriterionId.Pate);
            }
            int excellent = Pate(ideal);
            int good = Pate(ideal * 0.85f);
            int little = Pate(ideal * 0.4f);
            int almostNone = Pate(ideal * 0.1f);
            Assert.AreEqual(100, excellent);
            Assert.Less(good, excellent);
            Assert.Less(little, good);
            Assert.Less(almostNone, little);
            Assert.Less(Pate(ideal, 0.2f), good, "Lumpy");
            Assert.Less(Pate(ideal, 0.8f, 1f, 0.3f), good, "All on one side");
            Assert.Less(Pate(ideal, 0.9f, 1.5f), good, "Too thick");
        }

        [TestCase(40f, 100), TestCase(28f, 75), TestCase(60f, 75), TestCase(16f, 40), TestCase(80f, 40)]
        public void Test06_VegetableCuts_AreRatedByThickness(float thickness, int expected)
        {
            CookingQualityData data = Perfect(classic);
            for (int i = 0; i < data.SliceThicknesses.Count; i++) data.SliceThicknesses[i] = thickness;
            Assert.AreEqual(expected, Score(Rate(data), QualityCriterionId.Vegetables));
        }

        [Test]
        public void Test06b_NeverCut_IsZero_ButOnlyWhenOrdered()
        {
            CookingQualityData data = Perfect(classic);
            data.Contents.Remove(Item("cucumber_slice"));
            data.SliceThicknesses.Clear();
            Assert.AreEqual(0, Score(Rate(data), QualityCriterionId.Vegetables));
            Assert.IsFalse(Rate(Perfect(pork), pork).GetCriterion(QualityCriterionId.Vegetables).applicable);
        }

        [Test]
        public void Test07_ButterThatWasNotOrdered_IsLeftOut()
        {
            QualityEvaluationResult result = Rate(Perfect(pork), pork);
            Assert.IsFalse(result.GetCriterion(QualityCriterionId.Butter).applicable);
            Assert.IsFalse(result.GetCriterion(QualityCriterionId.Pate).applicable);
            Assert.IsTrue(result.GetCriterion(QualityCriterionId.Sauce).applicable);
            Assert.AreEqual(100, result.score, "Left-out criteria must not cost anything");
        }

        [Test]
        public void Test08_SlowService_LowersTime_AndPatienceMoves()
        {
            int Time(float seconds, float patience = 1f) => Score(Rate(Perfect(classic), null, seconds, patience), QualityCriterionId.Time);
            Assert.AreEqual(100, Time(60));
            Assert.AreEqual(80, Time(100));
            Assert.AreEqual(50, Time(150));
            Assert.AreEqual(0, Time(400));
            Assert.AreEqual(100, Time(100, 1.5f));
            Assert.GreaterOrEqual(Rate(Perfect(classic), null, 400).score, 90, "Careful work beats speed");
        }

        [Test]
        public void Test11_UnmeasuredMechanics_AreNeitherScoredNorPunished()
        {
            var data = new CookingQualityData { Contents = Perfect(classic).Contents };
            QualityEvaluationResult result = Rate(data, null, null);
            QualityCriterionId[] applied = result.criteria.Where(item => item.applicable).Select(item => item.id).ToArray();
            CollectionAssert.AreEquivalent(new[] { QualityCriterionId.IngredientAccuracy, QualityCriterionId.Quantity }, applied);
            Assert.AreEqual(100, result.score);
            Assert.IsEmpty(result.negativeFeedback);
        }

        [Test]
        public void Test12_UnrequestedExtras_AreFound()
        {
            CookingQualityData data = Perfect(classic);
            data.Contents[Item("chili")] = 1;
            data.Contents[Item("pork")] = 2;
            QualityEvaluationResult result = Rate(data);
            Assert.AreEqual(60, Score(result, QualityCriterionId.IngredientAccuracy));
            CollectionAssert.Contains(result.negativeFeedback, "Khách không gọi ớt, thịt nướng");
        }

        [Test]
        public void Placement_ForgivesOverlap_ButNotPilesOrOverhang()
        {
            CookingQualityData data = Perfect(classic);
            Assert.AreEqual(100, Score(Rate(data), QualityCriterionId.Placement));
            for (int i = 0; i < data.Pieces.Count; i++)
            {
                PlacedPiece piece = data.Pieces[i];
                piece.Position = Vector2.zero;
                data.Pieces[i] = piece;
            }
            int piled = Score(Rate(data), QualityCriterionId.Placement);
            Assert.Less(piled, 60);
            for (int i = 0; i < data.Pieces.Count; i++)
            {
                PlacedPiece piece = data.Pieces[i];
                piece.InsideShare = 0.4f;
                data.Pieces[i] = piece;
            }
            Assert.Less(Score(Rate(data), QualityCriterionId.Placement), piled);
        }

        [TestCase(100, QualityRating.Excellent), TestCase(90, QualityRating.Excellent), TestCase(89, QualityRating.Good), TestCase(75, QualityRating.Good),
         TestCase(74, QualityRating.Average), TestCase(50, QualityRating.Average), TestCase(49, QualityRating.Poor), TestCase(0, QualityRating.Poor)]
        public void Ratings_SwitchAtTheirLimits(int score, QualityRating expected)
        {
            Assert.AreEqual(expected, config.GetRating(score).rating);
        }

        [Test]
        public void Calculator_UsesTheWeightedAverage()
        {
            QualityCriterion Make(float weight, int score, bool applicable = true) =>
                new QualityCriterion { weight = weight, score = score, applicable = applicable };
            Assert.AreEqual(75, QualityScoreCalculator.Calculate(new[] { Make(30, 100), Make(10, 0), Make(50, 0, false) }));
            Assert.AreEqual(0, QualityScoreCalculator.Calculate(new[] { Make(0, 100) }));
        }

        [Test]
        public void Reward_AddsTheBonusOnce_AndNeverForAWrongOrder()
        {
            Assert.AreEqual(22000, rewards.Calculate(20000, 20000, 95).Total);
            Assert.AreEqual(21000, rewards.Calculate(20000, 20000, 80).Total);
            Assert.AreEqual(20000, rewards.Calculate(20000, 20000, 74).Total);
            Assert.Greater(rewards.Calculate(20000, 20000, 100).specialBonus, 0);
            Assert.AreEqual(12000, rewards.Calculate(20000, 12000, 95).Total);
        }

        [Test]
        public void EveryObservation_HasASentence()
        {
            foreach (FeedbackCode code in Enum.GetValues(typeof(FeedbackCode)))
            {
                Assert.IsFalse(string.IsNullOrEmpty(texts.GetText(code)), code.ToString());
            }
        }
    }
}
