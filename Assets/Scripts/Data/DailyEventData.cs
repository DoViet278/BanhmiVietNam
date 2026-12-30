using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    public enum DailyEventCategory { Customer = 0, Ingredient = 1, Recipe = 2, Business = 3, Special = 4 }

    public enum DailyEventRarity { Common = 0, Uncommon = 1, Rare = 2 }

    /// <summary>One event of the pool. Never changes while playing; see <see cref="DailyEventRuntimeData"/>.</summary>
    [CreateAssetMenu(fileName = "Event", menuName = "Banh Mi/Daily Event")]
    public class DailyEventData : ScriptableObject
    {
        [SerializeField, Tooltip("Stable unique ID. Save files refer to it, so never change it.")] private string id;
        [SerializeField, Tooltip("Shown to the player.")] private string displayName;
        [SerializeField, TextArea(2, 4)] private string description;
        [SerializeField, Tooltip("Used in the kitchen and on signs.")] private Sprite icon;
        [SerializeField, Tooltip("Large picture on the event card. Empty = the icon.")] private Sprite illustration;
        [SerializeField] private DailyEventCategory category;
        [SerializeField, Min(1), Tooltip("Business days, the first one included.")] private int durationDays = 1;
        [SerializeField] private List<EventEffect> effects = new List<EventEffect> { new EventEffect() };

        [Header("Goal (optional)")]
        [SerializeField, Tooltip("On: something to reach during the event, for the reward below.")] private bool hasObjective;
        [SerializeField, Tooltip("Only types about orders are possible.")] private MissionObjective objective = new MissionObjective();
        [SerializeField, Tooltip("Paid once, as soon as the goal is reached.")] private MissionReward reward = new MissionReward();

        [Header("When it appears")]
        [SerializeField, Tooltip("Off: never picked.")] private bool isActive = true;
        [SerializeField] private DailyEventRarity rarity;
        [SerializeField, Min(0f), Tooltip("Compared with other events of the same rarity.")] private float selectionWeight = 1f;
        [SerializeField, Tooltip("Events with a higher priority are picked first.")] private int priority;
        [SerializeField, Tooltip("Off: only once in a game.")] private bool canRepeat = true;
        [SerializeField, Min(0), Tooltip("Business days without it after it has ended.")] private int cooldownDays = 4;
        [SerializeField, Min(0), Tooltip("0 = by chance. 7 = always on day 7, 14, 21... and announced the day before.")]
        private int everyDays;

        [Header("Conditions")]
        [SerializeField, Min(1)] private int minimumDay = 2;
        [SerializeField, Min(0), Tooltip("0 = no limit.")] private int maximumDay;
        [SerializeField, Min(1)] private int minimumReputationLevel = 1;
        [SerializeField, Min(1)] private int minimumShopLevel = 1;
        [SerializeField, Min(0)] private int minimumCompletedOrders;
        [SerializeField, Tooltip("All of them must be on the menu.")] private List<RecipeData> requiredRecipes = new List<RecipeData>();

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public Sprite Illustration => illustration != null ? illustration : icon;
        public DailyEventCategory Category => category;
        public int DurationDays => Mathf.Max(1, durationDays);
        public IReadOnlyList<EventEffect> Effects => effects;
        public bool HasObjective => hasObjective;
        public MissionObjective Objective => objective;
        public MissionReward Reward => reward;
        public bool IsActive => isActive;
        public DailyEventRarity Rarity => rarity;
        public float SelectionWeight => selectionWeight;
        public int Priority => priority;
        public bool CanRepeat => canRepeat;
        public int CooldownDays => cooldownDays;
        /// <summary>Comes on fixed days instead of by chance.</summary>
        public bool IsPlanned => everyDays > 0;
        public int MinimumDay => minimumDay;
        public int MaximumDay => maximumDay;
        public int MinimumReputationLevel => minimumReputationLevel;
        public int MinimumShopLevel => minimumShopLevel;
        public int MinimumCompletedOrders => minimumCompletedOrders;
        public IReadOnlyList<RecipeData> RequiredRecipes => requiredRecipes;

        public bool IsPlannedFor(int day) => everyDays > 0 && day % everyDays == 0;
    }
}
