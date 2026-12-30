using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BanhMi.Tests
{
    /// <summary>The rules behind the regular customers, checked with the customers of the game.</summary>
    public class CustomerTests
    {
        private static T[] All<T>() where T : Object => AssetDatabase.FindAssets("t:" + typeof(T).Name)
            .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();

        private static RegularCustomerConfig Config => All<RegularCustomerConfig>().Single();
        private static RecipeData Recipe(string id) => All<RecipeData>().Single(item => item.Id == id);
        private static IngredientData Ingredient(string id) => All<IngredientData>().Single(item => item.Id == id);
        private static CustomerData Guest(string id) => Config.Find(id);

        private static IngredientPreference Wish(string id, PreferenceKind kind, int amount = 1) =>
            new IngredientPreference { ingredient = Ingredient(id), kind = kind, amount = amount };

        private static int Count(IEnumerable<RecipeIngredient> content, string id) =>
            content.Where(item => item.ingredient.Id == id).Sum(item => item.quantity);

        // ---- data

        [Test]
        public void EveryCustomer_IsComplete_AndHasAUniqueId()
        {
            CollectionAssert.AllItemsAreUnique(Config.Regulars.Concat(Config.Passersby).Select(item => item.Id));
            Assert.IsTrue(Config.Passersby.Count >= 3 && Config.Passersby.All(item => !item.IsPersistent));
            foreach (CustomerData customer in Config.Regulars)
            {
                CustomerProfileData profile = customer.Profile;
                Assert.IsNotNull(profile, customer.Id);
                Assert.IsNotEmpty(profile.Description, customer.Id);
                Assert.IsNotEmpty(profile.Introduction, customer.Id);
                StringAssert.Contains("{0}", profile.UsualOrder, customer.Id);
                Assert.IsTrue(profile.Greetings.Count > 0 && profile.Praises.Count > 0 && profile.Complaints.Count > 0, customer.Id);
                Assert.IsNotNull(profile.FavoriteRecipe, customer.Id);
                CollectionAssert.AllItemsAreUnique(profile.IngredientPreferences.Select(item => item.ingredient.Id), customer.Id);
                Assert.LessOrEqual(profile.MinimumDaysBetweenVisits, profile.MaximumDaysBetweenVisits, customer.Id);
            }
        }

        [Test]
        public void EveryTaste_FitsAtLeastOneRecipe()
        {
            foreach (CustomerData customer in Config.Regulars)
            {
                foreach (IngredientPreference taste in customer.Profile.IngredientPreferences)
                {
                    Assert.IsTrue(All<RecipeData>().Any(recipe => CustomerPreferenceRules.Apply(recipe.Ingredients, taste, _ => true) != null),
                        $"{customer.Id} {taste.ingredient.Id}");
                }
            }
        }

        [Test]
        public void EveryOrder_WithEveryCombinationOfWishes_IsValid()
        {
            foreach (CustomerData customer in Config.Regulars)
            {
                foreach (RecipeData recipe in All<RecipeData>())
                {
                    IReadOnlyList<IngredientPreference> tastes = customer.Profile.IngredientPreferences;
                    for (int mask = 0; mask < 1 << tastes.Count; mask++)
                    {
                        IEnumerable<IngredientPreference> wishes = tastes.Where((_, i) => (mask & (1 << i)) != 0);
                        List<IngredientPreference> applied = CustomerPreferenceRules.ApplyAll(recipe.Ingredients, wishes, 2, _ => true,
                            out IReadOnlyList<RecipeIngredient> content);
                        string where = $"{customer.Id} {recipe.Id} {mask}";
                        Assert.LessOrEqual(applied.Count, 2, where);
                        Assert.GreaterOrEqual(content.Count, 2, where);
                        CollectionAssert.AllItemsAreUnique(content.Select(item => item.ingredient.Id), where);
                        foreach (RecipeIngredient item in content)
                        {
                            Assert.IsTrue(item.quantity >= 1 && item.quantity <= item.ingredient.MaxPortions, $"{where} {item.ingredient.Id}");
                        }
                    }
                }
            }
        }

        // ---- wishes

        [Test]
        public void Wishes_ChangeTheOrder_ButNotTheRecipe()
        {
            RecipeData classic = Recipe("classic");
            int before = Count(classic.Ingredients, "coriander");
            Assert.Greater(before, 0);
            List<RecipeIngredient> without = CustomerPreferenceRules.Apply(classic.Ingredients, Wish("coriander", PreferenceKind.Without), _ => true);
            Assert.AreEqual(0, Count(without, "coriander"));
            List<RecipeIngredient> extra = CustomerPreferenceRules.Apply(classic.Ingredients, Wish("cucumber_slice", PreferenceKind.Extra), _ => true);
            Assert.AreEqual(Count(classic.Ingredients, "cucumber_slice") + 1, Count(extra, "cucumber_slice"));
            Assert.AreEqual(before, Count(classic.Ingredients, "coriander"));
        }

        [Test]
        public void Wishes_ThatMakeNoSense_AreRefused()
        {
            var content = new List<RecipeIngredient>
            {
                new RecipeIngredient { ingredient = Ingredient("pate"), quantity = 1 },
                new RecipeIngredient { ingredient = Ingredient("pork"), quantity = 1 }
            };
            Assert.IsNull(CustomerPreferenceRules.Apply(content, Wish("chili", PreferenceKind.Without), _ => true), "Not part of it");
            Assert.IsNull(CustomerPreferenceRules.Apply(content, Wish("chili", PreferenceKind.Less), _ => true), "Not part of it");
            Assert.IsNull(CustomerPreferenceRules.Apply(content, Wish("pork", PreferenceKind.Less), _ => true), "One piece must stay");
            Assert.IsNull(CustomerPreferenceRules.Apply(content, Wish("pork", PreferenceKind.Without), _ => true), "Too little would be left");
            Assert.IsNull(CustomerPreferenceRules.Apply(content, Wish("pate", PreferenceKind.Extra), _ => true), "Spreads have no number");
            Assert.IsNull(CustomerPreferenceRules.Apply(content, Wish("chili", PreferenceKind.Extra), _ => false), "Not sold yet");
            Assert.IsNotNull(CustomerPreferenceRules.Apply(content, Wish("chili", PreferenceKind.Extra), _ => true));
            Assert.AreEqual(1, CustomerPreferenceRules.ApplyAll(content,
                new[] { Wish("chili", PreferenceKind.Extra), Wish("chili", PreferenceKind.Without) }, 5, _ => true, out _).Count, "No contradiction");
        }

        [Test]
        public void PreferredRecipe_IsTheBestOneOnTheMenu()
        {
            CustomerProfileData student = Guest("student").Profile;
            Assert.AreEqual("egg", CustomerPreferenceRules.FindPreferred(student, new[] { Recipe("classic"), Recipe("egg") }).Id);
            Assert.AreEqual("classic", CustomerPreferenceRules.FindPreferred(student, new[] { Recipe("spicy"), Recipe("classic") }).Id, "Egg is locked");
            Assert.IsNull(CustomerPreferenceRules.FindPreferred(student, new[] { Recipe("spicy") }));
        }

        // ---- who comes

        private static VisitCandidate Known(string id, int lastDay, float bonus = 0f) => new VisitCandidate
        {
            Customer = Guest(id), Record = new CustomerRuntimeData { customerId = id, totalVisits = 1, lastVisitDay = lastDay }, ChanceBonus = bonus
        };

        [Test]
        public void EveryDay_HasPassersby_AndNobodyTwice()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                int places = 1 + seed % 12;
                List<CustomerData> plan = CustomerVisitScheduler.Plan(Config.Regulars.Select(item => Known(item.Id, 1)), 2 + seed % 8, places,
                    Config, new System.Random(seed));
                Assert.AreEqual(places, plan.Count);
                List<string> regulars = plan.Where(item => item != null).Select(item => item.Id).ToList();
                CollectionAssert.AllItemsAreUnique(regulars);
                if (places > 1) Assert.Less(regulars.Count, places, "One place for a passer-by");
            }
        }

        [Test]
        public void Visits_RespectTheDaysBetween()
        {
            CustomerProfileData uncle = Guest("uncle").Profile;
            for (int seed = 0; seed < 100; seed++)
            {
                bool Comes(int day) => CustomerVisitScheduler.Plan(new[] { Known("uncle", 5, 1f) }, day, 6, Config, new System.Random(seed))
                    .Any(item => item != null);
                Assert.IsFalse(Comes(5), "Was here today");
                Assert.IsFalse(Comes(5 + uncle.MinimumDaysBetweenVisits - 1), "Too soon");
                Assert.IsTrue(Comes(5 + uncle.MinimumDaysBetweenVisits), "Certain with the bonus");
            }
            for (int seed = 0; seed < 100; seed++)
            {
                Assert.IsTrue(CustomerVisitScheduler.Plan(new[] { Known("uncle", 5) }, 5 + uncle.MaximumDaysBetweenVisits, 6, Config,
                    new System.Random(seed)).Any(item => item != null), "Certain after the longest pause");
            }
        }

        [Test]
        public void ABetterRelationship_BringsThemMoreOften()
        {
            int Visits(float bonus) => Enumerable.Range(0, 1000).Count(seed => CustomerVisitScheduler.Plan(
                new[] { Known("student", 5, bonus) }, 6, 6, Config, new System.Random(seed)).Any(item => item != null));
            Assert.Greater(Visits(Config.GetLevel(5).returnChanceBonus), Visits(0f) + 100);
        }

        [Test]
        public void NewFaces_ComeInOrder_AndNotBeforeTheirDay()
        {
            VisitCandidate[] strangers = Config.Regulars.Select(item => new VisitCandidate { Customer = item }).ToArray();
            CustomerData[] first = CustomerVisitScheduler.Plan(strangers, 1, 6, Config, new System.Random(1)).Where(item => item != null).ToArray();
            CollectionAssert.AreEqual(new[] { "student", "worker", "auntie" }, first.Select(item => item.Id));
            CollectionAssert.DoesNotContain(CustomerVisitScheduler.Plan(new[] { new VisitCandidate { Customer = Guest("uncle") } }, 1, 6, Config,
                new System.Random(1)), Guest("uncle"));
        }

        // ---- points

        private static OrderData Order(string guest = "student", string recipe = "spicy", params IngredientPreference[] wishes)
        {
            RecipeData data = Recipe(recipe);
            return new OrderData(1, new CustomerVisit { Customer = Guest(guest), Recipe = data, Ingredients = data.Ingredients, Requests = wishes });
        }

        private static QualityEvaluationResult Result(QualityRating rating, params QualityFinding[] mistakes)
        {
            var result = new QualityEvaluationResult { rating = rating, reward = new OrderReward { price = 20000, basePayment = 20000 } };
            result.mistakes.AddRange(mistakes);
            return result;
        }

        private static int Change(OrderData order, QualityEvaluationResult result, int streak = 0) =>
            RelationshipRules.GetChange(Config, order, result, new CustomerRuntimeData { goodStreak = streak });

        [Test]
        public void Points_FollowTheRating()
        {
            Assert.AreEqual(10, Change(Order(), Result(QualityRating.Excellent)));
            Assert.AreEqual(6, Change(Order(), Result(QualityRating.Good)));
            Assert.AreEqual(2, Change(Order(), Result(QualityRating.Average)));
            Assert.AreEqual(-5, Change(Order(), Result(QualityRating.Poor)));
        }

        [Test]
        public void Points_HaveModifiers()
        {
            int good = Change(Order(), Result(QualityRating.Good));
            Assert.AreEqual(good + Config.PreferredRecipeBonus, Change(Order(recipe: "egg"), Result(QualityRating.Good)));
            Assert.AreEqual(-5, Change(Order(recipe: "egg"), Result(QualityRating.Poor)), "A bad favourite is no favour");
            Assert.AreEqual(good + Config.StreakBonus, Change(Order(), Result(QualityRating.Good), Config.StreakLength - 1));
            Assert.AreEqual(good + Config.WaitingPenalty,
                Change(Order(), Result(QualityRating.Good, new QualityFinding { code = FeedbackCode.PatienceExpired })));
            Assert.AreEqual(good + Config.WrongIngredientPenalty, Change(Order(), Result(QualityRating.Good,
                new QualityFinding { code = FeedbackCode.IngredientMissing, criterion = QualityCriterionId.IngredientAccuracy, ingredientId = "pork" })));

            OrderData personal = Order("student", "spicy", Wish("chili", PreferenceKind.Without));
            Assert.AreEqual(good + Config.RequestBonus, Change(personal, Result(QualityRating.Good)));
            Assert.AreEqual(good + Config.RequestPenalty + Config.WrongIngredientPenalty, Change(personal, Result(QualityRating.Good,
                new QualityFinding { code = FeedbackCode.IngredientUnwanted, criterion = QualityCriterionId.IngredientAccuracy, ingredientId = "chili" })));
        }

        [Test]
        public void Levels_FollowFromThePoints()
        {
            int[] points = { 0, 19, 20, 49, 50, 99, 100, 199, 200, 250 };
            CollectionAssert.AreEqual(new[] { 1, 1, 2, 2, 3, 3, 4, 4, 5, 5 }, points.Select(Config.GetLevelFor));
            Assert.AreEqual(0, RelationshipRules.ClampPoints(Config, -5, 1));
            Assert.AreEqual(Config.MaximumPoints, RelationshipRules.ClampPoints(Config, 9999, 5));
        }

        [Test]
        public void Tips_AreSmall_AndMustBeDeserved()
        {
            RelationshipLevelData loyal = Config.GetLevel(5);
            int tip = RelationshipRules.GetTip(loyal, Order(recipe: "egg"), Result(QualityRating.Good));
            Assert.Greater(tip, 0);
            Assert.AreEqual(0, tip % 100);
            Assert.AreEqual(0, RelationshipRules.GetTip(loyal, Order(recipe: "egg"), Result(QualityRating.Average)));
            Assert.AreEqual(0, RelationshipRules.GetTip(loyal, Order(), Result(QualityRating.Good)), "Not a favourite");
            Assert.AreEqual(0, RelationshipRules.GetTip(Config.GetLevel(1), Order(recipe: "egg"), Result(QualityRating.Good)));
            foreach (CustomerData customer in Config.Regulars)
            {
                Assert.LessOrEqual(loyal.tipShare * customer.Profile.Generosity, 0.2f, customer.Id);
            }
        }

        [Test]
        public void Words_MatchTheHistory()
        {
            CustomerProfileData profile = Guest("student").Profile;
            OrderData order = Order();
            StringAssert.StartsWith(profile.Introduction, CustomerDialogue.GetOrderLine(order, null, 0));

            var record = new CustomerRuntimeData();
            record.AddToHistory(new CustomerVisitRecord { satisfied = true, points = 6 });
            Assert.IsTrue(profile.Praises.Any(CustomerDialogue.GetOrderLine(order, record, 1).StartsWith));
            record.AddToHistory(new CustomerVisitRecord { score = 20, points = -5 });
            Assert.IsTrue(profile.Complaints.Any(CustomerDialogue.GetOrderLine(order, record, 2).StartsWith));

            string usual = CustomerDialogue.GetOrderLine(Order(recipe: "egg"), record, 2);
            Assert.IsFalse(usual.Contains("như mọi khi"), "Never had it here");
            record.favoriteOrders = 1;
            StringAssert.Contains("như mọi khi", CustomerDialogue.GetOrderLine(Order(recipe: "egg"), record, 2));
            string personal = CustomerDialogue.GetOrderLine(Order("student", "spicy", Wish("chili", PreferenceKind.Without)), record, 2);
            StringAssert.EndsWith("nhớ khỏi bỏ ớt nha!", personal);
            StringAssert.DoesNotContain(Recipe("spicy").OrderLine, personal, "Nobody praises what they refuse");
        }

        [Test]
        public void NobodyOrders_WhatTheySecretlyRefuse()
        {
            CustomerProfileData student = Guest("student").Profile;
            RecipeData[] menu = { Recipe("classic"), Recipe("grilled_pork"), Recipe("spicy") };
            RecipeData chosen = CustomerPreferenceRules.FindAcceptable(student, null, menu, 2);
            Assert.AreEqual(0, Count(chosen.Ingredients, "chili"));
            var record = new CustomerRuntimeData { knownIngredients = { "chili" } };
            Assert.AreEqual("spicy", CustomerPreferenceRules.FindAcceptable(student, record, menu, 2).Id, "Now they can say it");
        }

        [Test]
        public void History_StaysShort()
        {
            var record = new CustomerRuntimeData();
            for (int i = 1; i <= 20; i++) record.AddToHistory(new CustomerVisitRecord { orderId = i });
            Assert.AreEqual(CustomerRuntimeData.HistoryLimit, record.history.Count);
            Assert.AreEqual(20, record.LastResult.orderId);
        }
    }
}
