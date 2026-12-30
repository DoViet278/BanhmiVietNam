using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Owns the events: picks them in the morning, starts and ends them, follows their goals and remembers the
    /// past ones. <see cref="GameManager"/> tells it when a day begins. What an event changes is calculated by
    /// <see cref="DailyEventEffects"/>, and the UI only listens.
    /// </summary>
    public class DailyEventManager : MonoBehaviour
    {
        [SerializeField] private DailyEventConfig config;
        [SerializeField] private DailyEventEffects effects;
        [SerializeField] private OrderManager orders;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private ShopUpgradeManager upgrades;
        [SerializeField] private BusinessProgressionManager progression;
        [SerializeField] private RecipeUnlockManager recipes;
        [SerializeField] private CustomerVisitPlanner visits;
        [SerializeField, Tooltip("Pays the rewards of the goals.")] private MissionRewardManager rewards;
        [SerializeField, Tooltip("Off: no new events appear by themselves. Events can still be started with StartEvent.")]
        private bool pickEvents = true;

        private readonly System.Random random = new System.Random();

        /// <summary>Live state for saving. Change it only through this class.</summary>
        public DailyEventSaveData Data { get; private set; } = new DailyEventSaveData();
        public DailyEventConfig Config => config;
        public bool PickEvents { get => pickEvents; set => pickEvents = value; }

        public IEnumerable<DailyEventRuntimeData> ActiveEvents => Data.events.Where(item => item.status == DailyEventStatus.Active);
        public IEnumerable<DailyEventRuntimeData> ScheduledEvents => Data.events.Where(item => item.status == DailyEventStatus.Scheduled);
        /// <summary>Oldest first.</summary>
        public IReadOnlyList<DailyEventRuntimeData> History => Data.history;

        /// <summary>An event of a later day is known now.</summary>
        public event Action<DailyEventData, DailyEventRuntimeData> EventScheduled;
        /// <summary>Raised once when an event begins, never by loading.</summary>
        public event Action<DailyEventData, DailyEventRuntimeData> EventActivated;
        public event Action<DailyEventData, DailyEventRuntimeData> EventExpired;
        public event Action<DailyEventData, DailyEventRuntimeData> EventProgressChanged;
        /// <summary>The goal was reached. Raised once per event.</summary>
        public event Action<DailyEventData, DailyEventRuntimeData> EventCompleted;
        /// <summary>The reward of the goal was paid. Raised once per event.</summary>
        public event Action<DailyEventData, DailyEventRuntimeData> EventRewardGranted;
        /// <summary>Raised after any of the above and after loading. For displays and saving.</summary>
        public event Action Changed;

        private void OnEnable() => orders.OrderCompleted += HandleOrderCompleted;

        private void OnDisable() => orders.OrderCompleted -= HandleOrderCompleted;

        /// <summary>The static data of an event, or null when it does not exist any more.</summary>
        public DailyEventData GetData(DailyEventRuntimeData item) => item != null ? config.Find(item.eventId) : null;

        // ---- a new day

        /// <summary>Ends old events and starts those of the new day. Asking again for the same day does nothing.</summary>
        public void BeginDay(int day)
        {
            if (day <= Data.day) return;
            Data.day = day;

            List<DailyEventRuntimeData> ended = ActiveEvents.Where(item => item.endDay < day).ToList();
            foreach (DailyEventRuntimeData item in ended) MoveToHistory(item, DailyEventStatus.Expired);

            EventConditions now = GetConditions(day);
            var started = new List<DailyEventRuntimeData>();
            foreach (DailyEventRuntimeData item in ScheduledEvents.Where(item => item.startDay <= day).ToList())
            {
                DailyEventData data = GetData(item);
                bool fits = item.startDay == day && DailyEventSelector.IsPossible(data, now, Data)
                    && DailyEventSelector.CanJoin(data, GetActiveData(), config);
                if (fits)
                {
                    item.status = DailyEventStatus.Active;
                    started.Add(item);
                }
                else MoveToHistory(item, DailyEventStatus.Cancelled);
            }
            if (pickEvents)
            {
                foreach (DailyEventData data in DailyEventSelector.Select(config, now, GetActiveData(), Data, random))
                {
                    started.Add(Add(data, day, DailyEventStatus.Active));
                }
            }
            DailyEventRuntimeData planned = pickEvents ? ScheduleTomorrow(day + 1) : null;
            effects.SetActiveEvents(GetActiveData());

            // Tell the others when everything is final.
            foreach (DailyEventRuntimeData item in ended) EventExpired?.Invoke(GetData(item), item);
            foreach (DailyEventRuntimeData item in started) EventActivated?.Invoke(GetData(item), item);
            if (planned != null) EventScheduled?.Invoke(GetData(planned), planned);
            Changed?.Invoke();
        }

        /// <summary>Fixes how many customers the events bring or keep away today.</summary>
        /// <param name="customers">Customers of the day without events.</param>
        public void PlanCustomers(int customers)
        {
            effects.PlanDay(customers);
            Data.extraCustomers = effects.ExtraCustomersToday;
        }

        /// <summary>
        /// Prepares the goals of today's new events. Call it when the customers of the day are certain, because
        /// a goal never asks for more than they can order.
        /// </summary>
        public void PrepareObjectives(int customers)
        {
            List<CustomerVisit> guests = null;
            foreach (DailyEventRuntimeData item in ActiveEvents.Where(item => item.startDay == Data.day && !item.HasObjective))
            {
                DailyEventData data = GetData(item);
                if (!CanFollow(data)) continue;
                guests ??= orders.GetUpcomingVisits(customers);
                var today = new MissionConditions
                {
                    Day = Data.day, Recipes = guests.Select(guest => guest.Recipe).ToList(), Customers = guests.Select(guest => guest.Customer).ToList()
                };
                int reachable = MissionObjectiveRules.Get(data.Objective.type).GetReachable(data.Objective, today) * data.DurationDays;
                item.objective = new MissionObjectiveProgress { target = Mathf.Min(data.Objective.target, reachable) };
            }
            Changed?.Invoke();
        }

        /// <summary>
        /// Starts an event right now, whatever its conditions say. For testing and for other systems. The number
        /// of customers was fixed in the morning and only changes the next day.
        /// </summary>
        public bool StartEvent(DailyEventData data)
        {
            if (data == null || config.Find(data.Id) != data || Data.events.Exists(item => item.eventId == data.Id)) return false;
            DailyEventRuntimeData item = Add(data, Mathf.Max(1, Data.day), DailyEventStatus.Active);
            effects.SetActiveEvents(GetActiveData());
            EventActivated?.Invoke(data, item);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Lets an event begin on a later day, if its conditions are met then.</summary>
        public bool Schedule(DailyEventData data, int day)
        {
            if (data == null || config.Find(data.Id) != data || day <= Data.day || Data.events.Exists(item => item.eventId == data.Id)) return false;
            DailyEventRuntimeData item = Add(data, day, DailyEventStatus.Scheduled);
            EventScheduled?.Invoke(data, item);
            Changed?.Invoke();
            return true;
        }

        public void MarkAnnounced(DailyEventRuntimeData item)
        {
            if (item == null || item.isAnnounced) return;
            item.isAnnounced = true;
            Changed?.Invoke();
        }

        private DailyEventRuntimeData ScheduleTomorrow(int day)
        {
            DailyEventData data = config.Events.Where(item => item != null && item.IsActive && item.IsPlannedFor(day)
                && !Data.events.Exists(other => other.eventId == item.Id)).OrderByDescending(item => item.Priority).FirstOrDefault();
            if (data == null || !DailyEventSelector.IsPossible(data, GetConditions(day), Data)) return null;
            // Whatever is still running tomorrow must go together with it.
            List<DailyEventData> running = ActiveEvents.Where(item => item.endDay >= day).Select(GetData).ToList();
            return DailyEventSelector.CanJoin(data, running, config) ? Add(data, day, DailyEventStatus.Scheduled) : null;
        }

        private DailyEventRuntimeData Add(DailyEventData data, int day, DailyEventStatus status)
        {
            var item = new DailyEventRuntimeData { eventId = data.Id, startDay = day, endDay = day + data.DurationDays - 1, status = status };
            Data.events.Add(item);
            return item;
        }

        private void MoveToHistory(DailyEventRuntimeData item, DailyEventStatus status)
        {
            item.status = status;
            Data.events.Remove(item);
            Data.history.Add(item);
            DailyEventData data = GetData(item);
            if (status == DailyEventStatus.Expired && data != null && !data.CanRepeat && !Data.finishedIds.Contains(data.Id)) Data.finishedIds.Add(data.Id);
            if (Data.history.Count > config.HistoryLength) Data.history.RemoveAt(0);
        }

        private List<DailyEventData> GetActiveData() => ActiveEvents.Select(GetData).ToList();

        private EventConditions GetConditions(int day)
        {
            var menu = new List<RecipeData>();
            recipes.CollectMenu(menu);
            return new EventConditions
            {
                Day = day,
                ReputationLevel = reputation.Level,
                ShopLevel = upgrades.ShopLevel,
                CompletedOrders = recipes.CompletedOrders,
                Menu = menu,
                Ingredients = progression.UnlockedIngredients,
                ReturningCustomers = visits.GetPossibleReturns(day),
                CanVisit = customer => visits.CanVisit(customer, day)
            };
        }

        // ---- goals

        /// <summary>Goals are followed through finished orders, so other types cannot be used.</summary>
        private static bool CanFollow(DailyEventData data)
        {
            if (!data.HasObjective || data.Objective.type == MissionObjectiveType.ReachReputationLevel
                || data.Objective.type == MissionObjectiveType.PurchaseUpgrades) return false;
            return MissionObjectiveRules.Get(data.Objective.type)?.IsValid(data.Objective) == true;
        }

        private void HandleOrderCompleted(OrderData order, QualityEvaluationResult result)
        {
            if (order == null || result == null || order.Id <= Data.lastOrderId) return;
            Data.lastOrderId = order.Id;

            MissionEvent happened = MissionEvent.OrderServed(order, result);
            var moved = new List<DailyEventRuntimeData>();
            foreach (DailyEventRuntimeData item in ActiveEvents)
            {
                DailyEventData data = GetData(item);
                if (!item.HasObjective || item.isCompleted || !CanFollow(data)) continue;
                int before = item.objective.current;
                MissionObjectiveRules.Get(data.Objective.type).Apply(data.Objective, item.objective, happened);
                if (item.objective.current == before) continue;
                moved.Add(item);
                item.isCompleted = item.objective.IsDone;
            }
            if (moved.Count == 0) return;

            foreach (DailyEventRuntimeData item in moved) EventProgressChanged?.Invoke(GetData(item), item);
            foreach (DailyEventRuntimeData item in moved.Where(item => item.isCompleted && !item.isRewardGranted))
            {
                // Marked first: whatever the reward sets in motion, it is never paid again.
                item.isRewardGranted = true;
                DailyEventData data = GetData(item);
                rewards.Grant(data.Reward);
                EventCompleted?.Invoke(data, item);
                EventRewardGranted?.Invoke(data, item);
            }
            Changed?.Invoke();
        }

        // ---- saving

        public void ResetProgress() => Restore(null, 0);

        /// <summary>
        /// Continues with saved events. Nothing is announced and nothing is paid. A day in progress never gets
        /// new events, so files from before the events existed have their first ones the next morning.
        /// </summary>
        public void Restore(DailyEventSaveData saved, int day)
        {
            Data = saved ?? new DailyEventSaveData();
            Data.events ??= new List<DailyEventRuntimeData>();
            Data.history ??= new List<DailyEventRuntimeData>();
            Data.finishedIds ??= new List<string>();
            Data.lastOrderId = Mathf.Max(0, Data.lastOrderId);
            Data.day = Mathf.Max(0, day);

            var known = new HashSet<string>();
            // Events can disappear from the game, and none may run twice.
            Data.events.RemoveAll(item => GetData(item) == null || !known.Add(item.eventId)
                || (item.status != DailyEventStatus.Active && item.status != DailyEventStatus.Scheduled));
            Data.history.RemoveAll(item => GetData(item) == null);
            foreach (DailyEventRuntimeData item in Data.events) Repair(item);
            foreach (DailyEventRuntimeData item in ActiveEvents.Where(item => item.endDay < Data.day).ToList())
            {
                MoveToHistory(item, DailyEventStatus.Expired);
            }
            effects.RestorePlan(Data.extraCustomers);
            effects.SetActiveEvents(GetActiveData());
            Changed?.Invoke();
        }

        private static void Repair(DailyEventRuntimeData item)
        {
            item.endDay = Mathf.Max(item.startDay, item.endDay);
            item.objective ??= new MissionObjectiveProgress { target = 0 };
            item.objective.counted ??= new List<string>();
        }
    }
}
