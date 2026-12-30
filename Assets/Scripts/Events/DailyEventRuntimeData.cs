using System;
using System.Collections.Generic;

namespace BanhMi
{
    /// <summary>Stored in save files, so only append.</summary>
    public enum DailyEventStatus
    {
        Inactive = 0,
        /// <summary>Known in advance, begins on its start day.</summary>
        Scheduled = 1,
        Active = 2,
        Expired = 3,
        /// <summary>Was scheduled, but its conditions were not met on the day.</summary>
        Cancelled = 4
    }

    /// <summary>One appearance of an event. Refers to its <see cref="DailyEventData"/> by ID.</summary>
    [Serializable]
    public class DailyEventRuntimeData
    {
        public string eventId;
        public int startDay;
        /// <summary>The last business day it is active.</summary>
        public int endDay;
        public DailyEventStatus status;
        /// <summary>The player has closed the announcement.</summary>
        public bool isAnnounced;
        /// <summary>The goal was reached.</summary>
        public bool isCompleted;
        public bool isRewardGranted;
        /// <summary>Target 0 = this appearance has no goal.</summary>
        public MissionObjectiveProgress objective = new MissionObjectiveProgress { target = 0 };

        public bool HasObjective => objective != null && objective.target > 0;
        public int GetDaysLeft(int day) => Math.Max(0, endDay - Math.Max(day, startDay) + 1);
    }

    /// <summary>Everything about the events that is written to the save file.</summary>
    [Serializable]
    public class DailyEventSaveData
    {
        /// <summary>The business day whose events were picked. 0 = none yet, also in older files.</summary>
        public int day;
        /// <summary>Order numbers only count up, so anything up to this one was already counted.</summary>
        public int lastOrderId;
        /// <summary>Customers the events bring or keep away on that day.</summary>
        public int extraCustomers;
        /// <summary>Scheduled and active events.</summary>
        public List<DailyEventRuntimeData> events = new List<DailyEventRuntimeData>();
        /// <summary>Past events, oldest first. Also used for the cooldowns.</summary>
        public List<DailyEventRuntimeData> history = new List<DailyEventRuntimeData>();
        /// <summary>Events that were active before and must not repeat. Never shortened, unlike the history.</summary>
        public List<string> finishedIds = new List<string>();
    }
}
