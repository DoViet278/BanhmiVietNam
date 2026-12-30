using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BanhMi.Tests
{
    /// <summary>The rules that pick events and add up their effects, and whether the event assets of the game make sense.</summary>
    public class EventTests
    {
        private static T[] All<T>() where T : Object => AssetDatabase.FindAssets("t:" + typeof(T).Name)
            .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();

        // Searching the project takes long, and the selection is tried with hundreds of random seeds.
        private static DailyEventConfig config;
        private static DailyEventConfig Config() => config != null ? config : config = All<DailyEventConfig>().Single();
        private static readonly Dictionary<string, RecipeData> recipesById = new Dictionary<string, RecipeData>();
        private static IngredientData[] ingredients;
        private static CustomerData[] customers;

        [OneTimeSetUp]
        public void LoadAssets()
        {
            recipesById.Clear();
            foreach (RecipeData item in All<RecipeData>()) recipesById[item.Id] = item;
            ingredients = All<IngredientData>();
            customers = All<CustomerData>();
        }

        private static DailyEventData Get(string id) => Config().Find(id);
        private static RecipeData Recipe(string id) => recipesById[id];

        /// <summary>A business that has unlocked nearly everything.</summary>
        private static EventConditions Day(int day, params string[] menu)
        {
            string[] recipes = menu.Length > 0 ? menu : new[] { "classic", "grilled_pork", "spicy", "egg" };
            return new EventConditions
            {
                Day = day, ReputationLevel = 5, ShopLevel = 5, CompletedOrders = 100, Menu = recipes.Select(Recipe).ToList(),
                Ingredients = ingredients, ReturningCustomers = customers, CanVisit = _ => true
            };
        }

        private static List<DailyEventData> Select(EventConditions now, int seed, DailyEventSaveData past = null, params DailyEventData[] running) =>
            DailyEventSelector.Select(Config(), now, running, past ?? new DailyEventSaveData(), new System.Random(seed));

        private static bool IsPossible(string id, EventConditions now, DailyEventSaveData past = null) =>
            DailyEventSelector.IsPossible(Get(id), now, past ?? new DailyEventSaveData());

        /// <summary>A changed copy, so the asset itself stays as it is.</summary>
        private static DailyEventData Copy(string id, params (string field, object value)[] changes)
        {
            DailyEventData copy = Object.Instantiate(Get(id));
            var serialized = new SerializedObject(copy);
            foreach ((string field, object value) in changes)
            {
                SerializedProperty property = serialized.FindProperty(field);
                if (value is bool flag) property.boolValue = flag;
                else property.intValue = (int)value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return copy;
        }

        private static EventEffect Effect(float value, EffectOperation operation = EffectOperation.Multiply,
            EventEffectType type = EventEffectType.CustomerPatience) => new EventEffect { type = type, operation = operation, value = value };

        [Test]
        public void TheNumberOfEvents_FollowsTheDay()
        {
            for (int seed = 0; seed < 150; seed++)
            {
                Assert.IsEmpty(Select(Day(1), seed));
                Assert.LessOrEqual(Select(Day(3), seed).Count, 1);
                Assert.AreEqual(1, Select(Day(6), seed).Count);
                Assert.That(Select(Day(15), seed).Count, Is.InRange(1, 2));
            }
            Assert.IsTrue(Enumerable.Range(0, 50).Any(seed => Select(Day(3), seed).Count == 0));
            Assert.IsTrue(Enumerable.Range(0, 50).Any(seed => Select(Day(3), seed).Count == 1));
            Assert.IsTrue(Enumerable.Range(0, 50).Any(seed => Select(Day(15), seed).Count == 2));
        }

        [Test]
        public void EventsOfOneDay_AreDifferent_AndDoNotCancelEachOther()
        {
            var seen = new HashSet<string>();
            for (int seed = 0; seed < 600; seed++)
            {
                List<DailyEventData> picked = Select(Day(15), seed);
                picked.ForEach(item => seen.Add(item.Id));
                CollectionAssert.AllItemsAreUnique(picked.Select(item => item.Category));
                foreach (EventEffect a in picked.SelectMany(item => item.Effects))
                foreach (EventEffect b in picked.SelectMany(item => item.Effects))
                {
                    if (a.type == b.type) Assert.GreaterOrEqual(a.Change * b.Change, 0f);
                }
            }
            CollectionAssert.AreEquivalent(Config().Events.Where(item => !item.IsPlanned).Select(item => item.Id), seen);
        }

        [Test]
        public void RunningEvents_CountTowardsTheLimit()
        {
            for (int seed = 0; seed < 50; seed++) Assert.IsEmpty(Select(Day(6), seed, null, Get("neighborhood_festival")));
        }

        [Test]
        public void NoValidEvent_MeansANormalDay()
        {
            var past = new DailyEventSaveData
            {
                history = Config().Events.Select(item => new DailyEventRuntimeData
                {
                    eventId = item.Id, startDay = 14, endDay = 14, status = DailyEventStatus.Expired
                }).ToList()
            };
            for (int seed = 0; seed < 50; seed++) Assert.IsEmpty(Select(Day(15), seed, past));
        }

        [Test]
        public void Conditions_AreRespected()
        {
            Assert.IsFalse(IsPossible("busy_street", Day(2)), "Too early");
            Assert.IsTrue(IsPossible("busy_street", Day(3)));
            EventConditions now = Day(20);
            var past = new DailyEventSaveData();
            bool Fits(params (string, object)[] changes) => DailyEventSelector.IsPossible(Copy("busy_street", changes), now, past);
            Assert.IsTrue(Fits());
            Assert.IsFalse(Fits(("maximumDay", 19)));
            Assert.IsTrue(Fits(("maximumDay", 20)));
            Assert.IsFalse(Fits(("isActive", false)));
            Assert.IsFalse(Fits(("minimumReputationLevel", 6)));
            Assert.IsFalse(Fits(("minimumShopLevel", 6)));
            Assert.IsFalse(Fits(("minimumCompletedOrders", 101)));
        }

        [Test]
        public void EventsThatCouldNotWork_AreLeftOut()
        {
            Assert.IsTrue(IsPossible("egg_day", Day(10)));
            Assert.IsFalse(IsPossible("egg_day", Day(10, "classic", "grilled_pork")), "Not on the menu yet");
            Assert.IsFalse(IsPossible("egg_day", Day(10, "egg")), "Nothing else to compare with");
            EventConditions now = Day(10);
            now.CanVisit = _ => false;
            Assert.IsFalse(IsPossible("food_blogger", now));
            now.ReturningCustomers = new CustomerData[0];
            Assert.IsFalse(IsPossible("regulars_gathering", now));
            now.Ingredients = now.Ingredients.Where(item => item.Type == IngredientType.Bread).ToList();
            Assert.IsFalse(IsPossible("fresh_market", now));
        }

        [Test]
        public void Cooldown_AndOnlyOnce()
        {
            DailyEventData data = Get("busy_street");
            var past = new DailyEventSaveData
            {
                history = { new DailyEventRuntimeData { eventId = data.Id, startDay = 6, endDay = 6, status = DailyEventStatus.Expired } }
            };
            Assert.IsFalse(IsPossible(data.Id, Day(6 + data.CooldownDays), past));
            Assert.IsTrue(IsPossible(data.Id, Day(7 + data.CooldownDays), past));
            past.history[0].status = DailyEventStatus.Cancelled;
            Assert.IsTrue(IsPossible(data.Id, Day(7), past), "It never took place");
            past.finishedIds.Add(data.Id);
            Assert.IsTrue(IsPossible(data.Id, Day(50), past));
            Assert.IsFalse(DailyEventSelector.IsPossible(Copy(data.Id, ("canRepeat", false)), Day(50), past));
        }

        [Test]
        public void Effects_AddFirst_ThenMultiply_InAnyOrder()
        {
            var effects = new List<EventEffect> { Effect(1.5f), Effect(0.5f, EffectOperation.Add), Effect(1.2f) };
            float expected = (2f + 0.5f) * 1.5f * 1.2f;
            Assert.AreEqual(expected, EventModifiers.Apply(2f, effects, EventEffectType.CustomerPatience, default), 0.001f);
            effects.Reverse();
            Assert.AreEqual(expected, EventModifiers.Apply(2f, effects, EventEffectType.CustomerPatience, default), 0.001f);
            Assert.AreEqual(2f, EventModifiers.Apply(2f, effects, EventEffectType.IngredientPrice, default), "Another type");
            Assert.AreEqual(3f, EventModifiers.Apply(2f, effects, EventEffectType.CustomerPatience, default, 0.5f, 1.5f), 0.001f);
            Assert.AreEqual(1f, EventModifiers.Apply(2f, new[] { Effect(0.1f) }, EventEffectType.CustomerPatience, default, 0.5f, 1.5f), 0.001f);
        }

        [Test]
        public void Targets_AndScore_LimitAnEffect()
        {
            EventEffect effect = Get("egg_day").Effects.First(item => item.type == EventEffectType.OrderReward);
            Assert.IsTrue(effect.Applies(new EventSubject { Recipe = Recipe("egg") }));
            Assert.IsFalse(effect.Applies(new EventSubject { Recipe = Recipe("classic") }));
            EventEffect critic = Get("food_blogger").Effects.First(item => item.type == EventEffectType.ReputationReward);
            CustomerData guest = critic.target.customers[0];
            Assert.IsFalse(critic.Applies(new EventSubject { Customer = guest, Score = 79 }));
            Assert.IsTrue(critic.Applies(new EventSubject { Customer = guest, Score = 80 }));
        }

        [Test]
        public void EveryEventAsset_IsComplete_AndDescribesItself()
        {
            IReadOnlyList<DailyEventData> events = Config().Events;
            CollectionAssert.AreEquivalent(All<DailyEventData>(), events);
            CollectionAssert.AllItemsAreUnique(events.Select(item => item.Id));
            string[] required =
            {
                "busy_street", "fresh_market", "patient_customers", "grilled_pork_festival", "neighborhood_festival", "community_day",
                "food_blogger", "egg_day"
            };
            CollectionAssert.IsSubsetOf(required, events.Select(item => item.Id));
            foreach (DailyEventData item in events)
            {
                Assert.IsNotEmpty(item.DisplayName, item.name);
                Assert.IsNotEmpty(item.Description, item.name);
                Assert.IsNotNull(item.Illustration, item.name);
                Assert.IsTrue(item.CanRepeat || item.CooldownDays == 0, item.name);
                foreach (EventEffect effect in item.Effects)
                {
                    Assert.AreNotEqual(0f, effect.Change, item.name);
                    Assert.IsNotEmpty(EventFormat.Effect(effect), item.name);
                }
                if (item.HasObjective) Assert.IsTrue(MissionObjectiveRules.Get(item.Objective.type).IsValid(item.Objective), item.name);
                Assert.IsTrue(IsPossible(item.Id, Day(21)), item.name + " could never appear");
            }
            Assert.AreEqual("Khách đông hơn 50%", EventFormat.Effect(Get("busy_street").Effects[0]));
            Assert.AreEqual("Rau củ và rau thơm giảm giá 20%", EventFormat.Effect(Get("fresh_market").Effects[0]));
        }
    }
}
