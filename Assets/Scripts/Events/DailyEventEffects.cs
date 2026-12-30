using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// What the active events do to the business. Shop, orders, customers and reputation ask here whenever they
    /// need a value; nothing is ever written back to them, so an effect is gone as soon as its event is.
    /// Knows no other system. <see cref="DailyEventManager"/> tells it which events are active.
    /// </summary>
    public class DailyEventEffects : MonoBehaviour
    {
        [SerializeField] private DailyEventConfig config;

        private readonly List<DailyEventData> events = new List<DailyEventData>();
        private readonly List<EventEffect> effects = new List<EventEffect>();

        /// <summary>Fixed in the morning and saved. Negative on a quiet day.</summary>
        public int ExtraCustomersToday { get; private set; }

        /// <summary>Other events are active than before.</summary>
        public event Action Changed;

        public void SetActiveEvents(IEnumerable<DailyEventData> active)
        {
            events.Clear();
            effects.Clear();
            foreach (DailyEventData item in active)
            {
                events.Add(item);
                effects.AddRange(item.Effects);
            }
            Changed?.Invoke();
        }

        public bool IsActive(DailyEventData data) => events.Contains(data);

        /// <param name="permanent">The value with all upgrades and other lasting bonuses.</param>
        public float Apply(EventEffectType type, float permanent, EventSubject subject = default)
        {
            EventEffectLimit limit = config.GetLimit(type);
            return EventModifiers.Apply(permanent, effects, type, subject, limit.minimum, limit.maximum);
        }

        // ---- customers

        /// <summary>
        /// Call it once in the morning. At least one customer more or less, so no event is without effect,
        /// and there is always somebody to serve.
        /// </summary>
        /// <param name="customers">Customers of the day without events.</param>
        public void PlanDay(int customers)
        {
            float change = Apply(EventEffectType.CustomerSpawnRate, customers) - customers;
            int whole = Mathf.RoundToInt(change);
            if (whole == 0 && Mathf.Abs(change) > 0.001f) whole = change > 0f ? 1 : -1;
            ExtraCustomersToday = Mathf.Max(whole, 1 - customers);
        }

        public void RestorePlan(int extraCustomers) => ExtraCustomersToday = extraCustomers;

        public float GetPatience(float patience, CustomerData customer) =>
            Apply(EventEffectType.CustomerPatience, patience, new EventSubject { Customer = customer });

        public float GetReturnChance(float chance, CustomerData customer) =>
            Mathf.Clamp01(Apply(EventEffectType.CustomerReturnChance, chance, new EventSubject { Customer = customer }));

        /// <summary>Chance that this customer is brought by an event. Only customers named by an effect have one.</summary>
        public float GetSpecialChance(CustomerData customer)
        {
            float chance = 0f;
            foreach (EventEffect effect in effects)
            {
                bool named = effect.type == EventEffectType.SpecialCustomerChance && effect.target.HasCustomers;
                if (named && effect.target.Fits(customer)) chance += effect.Change;
            }
            return Mathf.Clamp01(chance);
        }

        public float GetRequestWeight(RecipeData recipe) =>
            Mathf.Max(0f, Apply(EventEffectType.RecipeRequestWeight, 1f, new EventSubject { Recipe = recipe }));

        // ---- money and reputation

        /// <summary>What the ingredient costs today.</summary>
        public int GetPrice(IngredientData ingredient)
        {
            int normal = ingredient.PurchasePrice;
            float price = Apply(EventEffectType.IngredientPrice, normal, new EventSubject { Ingredient = ingredient });
            // Without an event the price stays exactly as it is written on the asset.
            if (Mathf.Approximately(price, normal)) return normal;
            return Mathf.Max(Mathf.Min(normal, config.PriceRounding), Mathf.RoundToInt(price / config.PriceRounding) * config.PriceRounding);
        }

        /// <summary>Extra money for an order that was made right. Does not pay anything.</summary>
        public int GetOrderBonus(OrderData order, int score, OrderReward reward)
        {
            // Nobody pays extra for the wrong order.
            if (reward.basePayment < reward.price) return 0;
            float extra = Apply(EventEffectType.OrderReward, reward.price, Describe(order, score)) - reward.price;
            return Mathf.Max(0, Mathf.RoundToInt(extra / config.RewardRounding) * config.RewardRounding);
        }

        /// <summary>Extra reputation on top of a gain. A loss is never made bigger or smaller.</summary>
        public int GetReputationBonus(OrderData order, int score, int change)
        {
            if (change <= 0) return 0;
            float extra = Apply(EventEffectType.ReputationReward, change, Describe(order, score)) - change;
            return extra <= 0.001f ? 0 : Mathf.Max(1, Mathf.RoundToInt(extra));
        }

        private static EventSubject Describe(OrderData order, int score) =>
            new EventSubject { Recipe = order.Recipe, Customer = order.Customer, Score = score };
    }
}
