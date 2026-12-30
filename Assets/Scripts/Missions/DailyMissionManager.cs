using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Owns the missions of the business day: hands them out in the morning, follows what happens in the
    /// game through the events of the other systems, and pays the rewards. It knows nothing about the UI.
    /// </summary>
    public class DailyMissionManager : MonoBehaviour
    {
        [SerializeField] private DailyMissionConfig config;
        [SerializeField] private GameManager game;
        [SerializeField] private GameProgress progress;
        [SerializeField] private OrderManager orders;
        [SerializeField] private MoneyManager money;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private BusinessProgressionManager progression;
        [SerializeField] private ShopUpgradeManager upgrades;
        [SerializeField] private MissionRewardManager rewards;
        [SerializeField, Tooltip("Knows which events are active, for missions that belong to one.")] private DailyEventEffects events;

        private readonly System.Random random = new System.Random();

        /// <summary>Live progress for saving. Change it only through this class.</summary>
        public DailyMissionSaveData Data { get; private set; } = new DailyMissionSaveData();

        /// <summary>Earlier days first. Contains today's missions and older ones whose reward is still waiting.</summary>
        public IReadOnlyList<DailyMissionRuntimeData> Missions => Data.missions;
        public IEnumerable<DailyMissionRuntimeData> TodaysMissions => Data.missions.Where(item => item.assignedDay == Data.day);
        /// <summary>Completed missions whose reward was not taken yet.</summary>
        public int ClaimableCount => Data.missions.Count(item => item.CanClaim);

        /// <summary>New missions were handed out for this business day. Never raised by loading.</summary>
        public event Action<int> MissionsGenerated;
        /// <summary>The list changed: a new day, a new game or a loaded one.</summary>
        public event Action MissionSetChanged;
        public event Action<DailyMissionRuntimeData> MissionProgressChanged;
        /// <summary>Raised once per mission, never while loading.</summary>
        public event Action<DailyMissionRuntimeData> MissionCompleted;
        /// <summary>The whole reward was paid. Raised once per mission.</summary>
        public event Action<DailyMissionRuntimeData> MissionRewardClaimed;
        /// <summary>Raised after any of the above. For displays and saving.</summary>
        public event Action Changed;

        private void OnEnable()
        {
            game.NewGameStarted += HandleNewGameStarted;
            game.DayStarted += HandleDayStarted;
            orders.OrderCompleted += HandleOrderCompleted;
            upgrades.UpgradePurchased += HandleUpgradePurchased;
            reputation.ReputationChanged += HandleReputationChanged;
        }

        private void OnDisable()
        {
            game.NewGameStarted -= HandleNewGameStarted;
            game.DayStarted -= HandleDayStarted;
            orders.OrderCompleted -= HandleOrderCompleted;
            upgrades.UpgradePurchased -= HandleUpgradePurchased;
            reputation.ReputationChanged -= HandleReputationChanged;
        }

        /// <summary>The static data of a mission, or null when it does not exist any more.</summary>
        public DailyMissionData GetData(DailyMissionRuntimeData mission) => mission != null ? config.Find(mission.missionId) : null;

        // ---- a new day

        /// <summary>
        /// Hands out missions when the current business day has none yet. Safe to call at any time, for
        /// example after loading a file that was written before missions existed.
        /// </summary>
        public void EnsureMissions()
        {
            // After closing time nothing could be done any more. The next morning brings new ones.
            if (Data.day == progress.CurrentDay || game.Phase == GamePhase.Report) return;

            // Completed missions stay until their reward is taken, no matter how old they are.
            Data.previousIds = TodaysMissions.Select(item => item.missionId).ToList();
            Data.missions.RemoveAll(item => !item.CanClaim);
            Data.day = progress.CurrentDay;

            MissionConditions now = GetConditions();
            foreach (DailyMissionData mission in DailyMissionSelector.Select(config, now, Data.previousIds, Data.finishedIds, random))
            {
                Data.missions.Add(Create(mission, now));
            }
            MissionsGenerated?.Invoke(Data.day);
            MissionSetChanged?.Invoke();
            Changed?.Invoke();
        }

        private DailyMissionRuntimeData Create(DailyMissionData mission, MissionConditions now) => new DailyMissionRuntimeData
        {
            missionId = mission.Id,
            assignedDay = Data.day,
            objectives = mission.Objectives.Select(objective =>
            {
                MissionObjectiveRule rule = MissionObjectiveRules.Get(objective.type);
                return new MissionObjectiveProgress { current = rule.GetStart(objective, now), target = rule.GetTarget(objective, now) };
            }).ToList()
        };

        private MissionConditions GetConditions()
        {
            int customers = game.RemainingCustomers;
            // The order of guests and dishes is known in advance, so impossible missions can be left out.
            List<RecipeData> recipes = orders.GetUpcoming(customers);
            List<CustomerData> guests = orders.GetUpcomingCustomers(customers);
            int known = Mathf.Min(recipes.Count, guests.Count);
            var best = new QualityEvaluationResult { rating = QualityRating.Excellent, score = 100 };
            return new MissionConditions
            {
                Day = progress.CurrentDay,
                Recipes = recipes.GetRange(0, known),
                Customers = guests.GetRange(0, known),
                ExpectedSales = config.ExpectedSales,
                ReputationPoints = reputation.Points,
                ReputationLevel = reputation.Level,
                GetLevelPoints = level => reputation.Config.GetLevel(level)?.requiredPoints ?? -1,
                GetBestReputation = guest => reputation.Config.GetChange(best, guest.ReputationInfluence),
                Upgrades = upgrades.Upgrades.Where(item => upgrades.GetStatus(item) == UpgradeStatus.Available).ToList(),
                GetPrice = item => upgrades.GetNextLevel(item).price,
                Money = money.Balance,
                IsIngredientUnlocked = progression.IsUnlocked,
                IsEventActive = events.IsActive
            };
        }

        // ---- progress

        private void Track(MissionEvent happened)
        {
            var moved = new List<DailyMissionRuntimeData>();
            foreach (DailyMissionRuntimeData mission in Data.missions)
            {
                if (!mission.isCompleted && Apply(mission, happened)) moved.Add(mission);
            }
            if (moved.Count == 0) return;

            // Tell the others when everything is final, because they may claim or save right away.
            foreach (DailyMissionRuntimeData mission in moved) MissionProgressChanged?.Invoke(mission);
            foreach (DailyMissionRuntimeData mission in moved) if (mission.isCompleted) MissionCompleted?.Invoke(mission);
            Changed?.Invoke();
        }

        /// <returns>Whether the mission moved.</returns>
        private bool Apply(DailyMissionRuntimeData mission, MissionEvent happened)
        {
            DailyMissionData data = GetData(mission);
            if (data == null) return false;
            bool moved = false;
            for (int i = 0; i < mission.objectives.Count; i++)
            {
                MissionObjective objective = data.Objectives[i];
                int before = mission.objectives[i].current;
                MissionObjectiveRules.Get(objective.type)?.Apply(objective, mission.objectives[i], happened);
                moved |= mission.objectives[i].current != before;
            }
            if (!moved || !mission.objectives.TrueForAll(item => item.IsDone)) return moved;
            mission.isCompleted = true;
            if (!data.IsRepeatable && !Data.finishedIds.Contains(data.Id)) Data.finishedIds.Add(data.Id);
            return true;
        }

        // ---- rewards

        /// <summary>
        /// Pays the reward of a completed mission. Returns false, and changes nothing, when it is not
        /// complete, was paid before or does not belong to this game any more.
        /// </summary>
        public bool TryClaim(DailyMissionRuntimeData mission)
        {
            DailyMissionData data = GetData(mission);
            if (data == null || !mission.CanClaim || !Data.missions.Contains(mission)) return false;

            // Marked first: whatever the reward sets in motion, a second claim is refused from here on.
            // The file is written once at the end of the frame, with the mark and the whole reward in it.
            mission.isRewardClaimed = true;
            rewards.Grant(data.Reward);
            MissionRewardClaimed?.Invoke(mission);
            Changed?.Invoke();
            return true;
        }

        // ---- saving

        /// <summary>
        /// Continues with saved missions. Nothing is announced and nothing is paid. Call
        /// <see cref="EnsureMissions"/> when all systems are restored.
        /// </summary>
        public void Restore(DailyMissionSaveData saved)
        {
            Data = saved ?? new DailyMissionSaveData();
            Data.missions ??= new List<DailyMissionRuntimeData>();
            Data.previousIds ??= new List<string>();
            Data.finishedIds ??= new List<string>();
            Data.lastOrderId = Mathf.Max(0, Data.lastOrderId);

            var known = new HashSet<(int, string)>();
            Data.missions.RemoveAll(item => !IsUsable(item) || !known.Add((item.assignedDay, item.missionId)));
            MissionSetChanged?.Invoke();
            Changed?.Invoke();
        }

        /// <summary>Missions can disappear or get other objectives when the game is changed later.</summary>
        private bool IsUsable(DailyMissionRuntimeData mission)
        {
            DailyMissionData data = GetData(mission);
            if (data == null) return false;
            mission.objectives ??= new List<MissionObjectiveProgress>();
            if (mission.isCompleted) return true;
            mission.isRewardClaimed = false;
            foreach (MissionObjectiveProgress item in mission.objectives) item.counted ??= new List<string>();
            return mission.objectives.Count == data.Objectives.Count;
        }

        // ---- events of the game

        private void HandleNewGameStarted() => Restore(null);

        private void HandleDayStarted(int day) => EnsureMissions();

        private void HandleOrderCompleted(OrderData order, QualityEvaluationResult result)
        {
            if (order == null || result == null || order.Id <= Data.lastOrderId) return;
            Data.lastOrderId = order.Id;
            Track(MissionEvent.OrderServed(order, result));
        }

        private void HandleUpgradePurchased(UpgradeData upgrade, int level) => Track(MissionEvent.UpgradeBought(upgrade, level));

        private void HandleReputationChanged(ReputationChange change) => Track(MissionEvent.ReputationNow(change.NewPoints));
    }
}
