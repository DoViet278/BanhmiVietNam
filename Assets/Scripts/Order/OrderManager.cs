using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Supplies the current order. Orders cycle through the recipes on the menu and a list of customers; a random
    /// OrderGenerator can replace <see cref="CreateNextOrder"/> without touching any listener.
    /// </summary>
    public class OrderManager : MonoBehaviour
    {
        [SerializeField] private RecipeUnlockManager recipeBook;
        [SerializeField, Tooltip("Customers from the first day on. The reputation adds more.")]
        private List<CustomerData> customers = new List<CustomerData>();
        [SerializeField] private ReputationRewardManager reputationRewards;

        private readonly List<CustomerData> visitors = new List<CustomerData>();

        private readonly List<RecipeData> menu = new List<RecipeData>();

        private int nextIndex;
        private string waitingRecipeId;

        /// <summary>Where the sequence continues after loading. An unserved customer is asked again.</summary>
        public int ResumeIndex => CurrentOrder != null ? nextIndex - 1 : nextIndex;

        public OrderData CurrentOrder { get; private set; }

        public event Action<OrderData> OrderStarted;
        /// <summary>
        /// Raised exactly once per served order, after it was judged and paid. Reputation, missions or
        /// regular customers can build on this event alone.
        /// </summary>
        public event Action<OrderData, QualityEvaluationResult> OrderCompleted;

        /// <summary>A waiting customer was sent away without a sandwich.</summary>
        public event Action<OrderData> OrderCancelled;

        /// <param name="recipeId">What the customer who is already waiting has asked for, if known.</param>
        public void ResetSequence(int index = 0, string recipeId = null)
        {
            nextIndex = Math.Max(0, index);
            waitingRecipeId = recipeId;
            CurrentOrder = null;
        }

        /// <param name="canSupply">Whether the stall could make a recipe. Others are only asked for when nothing else is left.</param>
        public void StartNextOrder(Predicate<RecipeData> canSupply = null)
        {
            CurrentOrder = CreateNextOrder(canSupply);
            if (CurrentOrder != null) OrderStarted?.Invoke(CurrentOrder);
        }

        /// <summary>Closes a served order. Returns false when it was closed before, so nothing happens twice.</summary>
        public bool CompleteOrder(OrderData order)
        {
            if (order == null || order != CurrentOrder || order.Evaluation == null) return false;
            CurrentOrder = null;
            OrderCompleted?.Invoke(order, order.Evaluation);
            return true;
        }

        /// <summary>Sends the customer away without serving. Nothing is judged or paid.</summary>
        public void CancelOrder()
        {
            OrderData order = CurrentOrder;
            CurrentOrder = null;
            if (order != null) OrderCancelled?.Invoke(order);
        }

        /// <summary>The next recipes that will be ordered, starting with the open order.</summary>
        public List<RecipeData> GetUpcoming(int count)
        {
            var upcoming = new List<RecipeData>();
            recipeBook.CollectMenu(menu);
            if (menu.Count == 0) return upcoming;
            int first = ResumeIndex;
            for (int i = 0; i < count; i++)
            {
                upcoming.Add(i == 0 && CurrentOrder != null ? CurrentOrder.Recipe : menu[(first + i) % menu.Count]);
            }
            return upcoming;
        }

        /// <summary>The next customers, in the same order as <see cref="GetUpcoming"/>.</summary>
        public List<CustomerData> GetUpcomingCustomers(int count)
        {
            var upcoming = new List<CustomerData>();
            CollectVisitors();
            if (visitors.Count == 0) return upcoming;
            int first = ResumeIndex;
            for (int i = 0; i < count; i++)
            {
                upcoming.Add(i == 0 && CurrentOrder != null ? CurrentOrder.Customer : visitors[(first + i) % visitors.Count]);
            }
            return upcoming;
        }

        private void CollectVisitors()
        {
            visitors.Clear();
            visitors.AddRange(customers);
            if (reputationRewards != null) reputationRewards.CollectCustomers(visitors);
        }

        private OrderData CreateNextOrder(Predicate<RecipeData> canSupply)
        {
            recipeBook.CollectMenu(menu);
            if (menu.Count == 0 || customers.Count == 0)
            {
                Debug.LogError("OrderManager needs at least one recipe and one customer.", this);
                return null;
            }

            CollectVisitors();
            CustomerData customer = visitors[nextIndex % visitors.Count];
            RecipeData recipe = PickRecipe(canSupply);
            nextIndex++;
            return new OrderData(nextIndex, customer, recipe);
        }

        /// <summary>The next recipe of the menu that the stall can make. Locked recipes are never on the menu.</summary>
        private RecipeData PickRecipe(Predicate<RecipeData> canSupply)
        {
            RecipeData waiting = menu.Find(item => item.Id == waitingRecipeId);
            waitingRecipeId = null;
            if (waiting != null) return waiting;

            for (int i = 0; i < menu.Count; i++)
            {
                RecipeData recipe = menu[(nextIndex + i) % menu.Count];
                if (canSupply == null || canSupply(recipe)) return recipe;
            }
            return menu[nextIndex % menu.Count];
        }
    }
}
