using System;
using System.Collections.Generic;

namespace BanhMi
{
    /// <summary>One finished visit, for the customer book.</summary>
    [Serializable]
    public class CustomerVisitRecord
    {
        public int day;
        public int orderId;
        public string recipeId;
        /// <summary>-1 when the customer was sent away.</summary>
        public int score;
        public bool satisfied;
        public int moneySpent;
        public int points;
    }

    /// <summary>
    /// What the shop remembers about one customer. Refers to its <see cref="CustomerData"/> by ID. The
    /// level is not stored: it always follows from the points.
    /// </summary>
    [Serializable]
    public class CustomerRuntimeData
    {
        /// <summary>Older visits are dropped, so the save file stays small.</summary>
        public const int HistoryLimit = 5;

        public string customerId;
        /// <summary>Counted when they arrive. Every visit is one order.</summary>
        public int totalVisits;
        /// <summary>Orders that were served and paid.</summary>
        public int completedOrders;
        public int satisfiedOrders;
        /// <summary>Poor sandwiches, and visits without any.</summary>
        public int dissatisfiedOrders;
        /// <summary>How often they had their favourite recipe.</summary>
        public int favoriteOrders;
        public int moneySpent;
        public int points;
        /// <summary>The best level so far. Rewards are paid for new best levels only.</summary>
        public int highestLevel = 1;
        public List<int> claimedLevels = new List<int>();
        public int firstVisitDay;
        public int lastVisitDay;
        /// <summary>Satisfied orders in a row.</summary>
        public int goodStreak;
        /// <summary>Empty until the player knows it.</summary>
        public string favoriteRecipeId = string.Empty;
        /// <summary>IDs of the ingredients whose preference the player knows.</summary>
        public List<string> knownIngredients = new List<string>();
        /// <summary>Oldest first.</summary>
        public List<CustomerVisitRecord> history = new List<CustomerVisitRecord>();

        public CustomerVisitRecord LastResult => history.Count > 0 ? history[history.Count - 1] : null;

        public bool Knows(IngredientPreference preference) =>
            preference?.ingredient != null && knownIngredients.Contains(preference.ingredient.Id);

        public void AddToHistory(CustomerVisitRecord visit)
        {
            history.Add(visit);
            if (history.Count > HistoryLimit) history.RemoveAt(0);
        }
    }

    /// <summary>Everything about the regular customers that is written to the save file.</summary>
    [Serializable]
    public class CustomerSaveData
    {
        /// <summary>Order numbers only count up. The visit of this one was already counted.</summary>
        public int lastVisitOrderId;
        /// <summary>Anything up to this order was already judged.</summary>
        public int lastResultOrderId;
        /// <summary>Only customers the player has met.</summary>
        public List<CustomerRuntimeData> records = new List<CustomerRuntimeData>();
    }

    /// <summary>Who comes when on one business day. Saved, so that a restart brings the same people.</summary>
    [Serializable]
    public class VisitPlan
    {
        /// <summary>0 = no plan.</summary>
        public int day;
        /// <summary>Position of the first visit in the endless sequence of orders.</summary>
        public int firstIndex;
        public List<PlannedVisit> visits = new List<PlannedVisit>();
    }

    [Serializable]
    public class PlannedVisit
    {
        public string customerId;
        public string recipeId;
        /// <summary>Ingredients of the personal wishes. What is wished for is in the profile.</summary>
        public List<string> requests = new List<string>();
    }
}
