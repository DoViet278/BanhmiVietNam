using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>How many events run at the same time from a day on.</summary>
    [Serializable]
    public struct EventFrequency
    {
        [Min(1)] public int fromDay;
        [Min(0)] public int minimum;
        [Min(0)] public int maximum;
    }

    [Serializable]
    public struct EventRarityWeight
    {
        public DailyEventRarity rarity;
        [Min(0f)] public float weight;
    }

    /// <summary>All events of the game and the rules for picking them.</summary>
    [CreateAssetMenu(fileName = "DailyEventConfig", menuName = "Banh Mi/Daily Event Config")]
    public class DailyEventConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Only events in this list can appear.")] private List<DailyEventData> events = new List<DailyEventData>();

        [Header("How often")]
        [SerializeField, Tooltip("Sorted by day. Before the first line nothing happens. Events of several days count on each of them.")]
        private List<EventFrequency> frequency = new List<EventFrequency>();
        [SerializeField] private List<EventRarityWeight> rarityWeights = new List<EventRarityWeight>();
        [SerializeField, Tooltip("On: events that run together have different categories.")] private bool differentCategories = true;

        [Header("Limits")]
        [SerializeField, Tooltip("Total factor of all events together. Types without a line have no limit.")]
        private List<EventEffectLimit> limits = new List<EventEffectLimit>();
        [SerializeField, Min(1), Tooltip("Ingredient prices are rounded to this, in VND.")] private int priceRounding = 10;
        [SerializeField, Min(1), Tooltip("Event bonuses are rounded to this, in VND.")] private int rewardRounding = 100;
        [SerializeField, Min(0), Tooltip("Past events to remember.")] private int historyLength = 30;

        public IReadOnlyList<DailyEventData> Events => events;
        public bool DifferentCategories => differentCategories;
        public int PriceRounding => priceRounding;
        public int RewardRounding => rewardRounding;
        public int HistoryLength => historyLength;

        public DailyEventData Find(string id) => events.FirstOrDefault(item => item != null && item.Id == id);

        public EventFrequency GetFrequency(int day)
        {
            var result = new EventFrequency();
            foreach (EventFrequency item in frequency) if (day >= item.fromDay && item.fromDay >= result.fromDay) result = item;
            return result;
        }

        public float GetWeight(DailyEventRarity rarity)
        {
            foreach (EventRarityWeight item in rarityWeights) if (item.rarity == rarity) return item.weight;
            return 1f;
        }

        public EventEffectLimit GetLimit(EventEffectType type)
        {
            foreach (EventEffectLimit item in limits) if (item.type == type) return item;
            return new EventEffectLimit { type = type, minimum = 0f, maximum = float.MaxValue };
        }
    }
}
