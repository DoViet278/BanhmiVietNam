using System;
using System.Collections.Generic;
using System.Linq;

namespace BanhMi
{
    /// <summary>The state of the business that decides which events make sense today.</summary>
    public class EventConditions
    {
        public int Day = 1;
        /// <summary>Counts from 1.</summary>
        public int ReputationLevel = 1;
        /// <summary>Counts from 1.</summary>
        public int ShopLevel = 1;
        public int CompletedOrders;
        /// <summary>Recipes customers may order today.</summary>
        public IReadOnlyList<RecipeData> Menu = Array.Empty<RecipeData>();
        public IReadOnlyList<IngredientData> Ingredients = Array.Empty<IngredientData>();
        /// <summary>Customers the player knows and who may come back today.</summary>
        public IReadOnlyList<CustomerData> ReturningCustomers = Array.Empty<CustomerData>();
        /// <summary>Whether a customer with a profile may come today at all.</summary>
        public Func<CustomerData, bool> CanVisit = _ => false;
    }

    /// <summary>Picks the events of a day. Pure rules without any state, so they are easy to test.</summary>
    public static class DailyEventSelector
    {
        /// <param name="running">Events that are active already. They count towards the number of the day.</param>
        public static List<DailyEventData> Select(DailyEventConfig config, EventConditions now, IReadOnlyList<DailyEventData> running,
            DailyEventSaveData past, Random random)
        {
            var picked = new List<DailyEventData>();
            EventFrequency frequency = config.GetFrequency(now.Day);
            int free = random.Next(Math.Min(frequency.minimum, frequency.maximum), frequency.maximum + 1) - running.Count;
            while (picked.Count < free)
            {
                List<DailyEventData> together = running.Concat(picked).ToList();
                List<DailyEventData> pool = config.Events.Where(item => item != null && !item.IsPlanned && IsPossible(item, now, past)
                    && CanJoin(item, together, config)).ToList();
                if (pool.Count == 0) break;
                int priority = pool.Max(item => item.Priority);
                DailyEventData next = Pick(pool.Where(item => item.Priority == priority).ToList(), config, random);
                if (next == null) break;
                picked.Add(next);
            }
            return picked;
        }

        /// <summary>Whether the event may begin today and would really change something.</summary>
        public static bool IsPossible(DailyEventData data, EventConditions now, DailyEventSaveData past)
        {
            if (data == null || !data.IsActive || string.IsNullOrEmpty(data.Id) || data.Effects.Count == 0) return false;
            if (now.Day < data.MinimumDay || (data.MaximumDay > 0 && now.Day > data.MaximumDay)) return false;
            if (now.ReputationLevel < data.MinimumReputationLevel || now.ShopLevel < data.MinimumShopLevel) return false;
            if (now.CompletedOrders < data.MinimumCompletedOrders) return false;
            if (data.RequiredRecipes.Any(item => !now.Menu.Contains(item))) return false;
            if (!data.CanRepeat && past.finishedIds.Contains(data.Id)) return false;
            if (IsCoolingDown(data, now.Day, past)) return false;
            return data.Effects.All(effect => Works(effect, now));
        }

        public static bool IsCoolingDown(DailyEventData data, int day, DailyEventSaveData past) => past.history.Exists(item =>
            item.eventId == data.Id && item.status == DailyEventStatus.Expired && day <= item.endDay + data.CooldownDays);

        /// <summary>Not twice, not two of a kind, and never one that takes back what another one gives.</summary>
        public static bool CanJoin(DailyEventData data, IReadOnlyList<DailyEventData> others, DailyEventConfig config)
        {
            foreach (DailyEventData other in others)
            {
                if (other == data || (config.DifferentCategories && other.Category == data.Category)) return false;
                foreach (EventEffect mine in data.Effects)
                {
                    foreach (EventEffect theirs in other.Effects)
                    {
                        if (mine.type == theirs.type && mine.Change * theirs.Change < 0f) return false;
                    }
                }
            }
            return true;
        }

        private static bool Works(EventEffect effect, EventConditions now)
        {
            EventTarget target = effect.target;
            if (target.HasIngredients && !now.Ingredients.Any(target.Fits)) return false;
            if (target.HasRecipes && !now.Menu.Any(target.Fits)) return false;
            switch (effect.type)
            {
                case EventEffectType.RecipeRequestWeight:
                    // Preferring everything would be the same as preferring nothing.
                    return target.HasRecipes && now.Menu.Any(item => !target.Fits(item));
                case EventEffectType.CustomerReturnChance:
                    return now.ReturningCustomers.Any(target.Fits);
                case EventEffectType.SpecialCustomerChance:
                    return target.customers.Any(now.CanVisit);
                default:
                    return Enum.IsDefined(typeof(EventEffectType), effect.type);
            }
        }

        private static DailyEventData Pick(List<DailyEventData> pool, DailyEventConfig config, Random random)
        {
            double Weight(DailyEventData item) => Math.Max(0f, item.SelectionWeight * config.GetWeight(item.Rarity));
            double left = random.NextDouble() * pool.Sum(Weight);
            DailyEventData last = null;
            foreach (DailyEventData item in pool)
            {
                if (Weight(item) <= 0d) continue;
                last = item;
                left -= Weight(item);
                if (left < 0d) break;
            }
            return last;
        }
    }
}
