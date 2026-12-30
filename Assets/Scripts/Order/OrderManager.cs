using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Supplies the current order. Who comes and what they want is planned by <see cref="CustomerVisitPlanner"/>;
    /// this class keeps the sequence and opens and closes orders.
    /// </summary>
    public class OrderManager : MonoBehaviour
    {
        [SerializeField] private RecipeUnlockManager recipeBook;
        [SerializeField] private CustomerVisitPlanner visits;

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

        /// <param name="canSupply">Whether the stall could make a sandwich with this content. Others are only asked for when nothing else is left.</param>
        public void StartNextOrder(Predicate<IReadOnlyList<RecipeIngredient>> canSupply = null)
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
        public List<RecipeData> GetUpcoming(int count) => GetUpcomingVisits(count).Select(item => item.Recipe).ToList();

        /// <summary>The next customers, in the same order as <see cref="GetUpcoming"/>.</summary>
        public List<CustomerData> GetUpcomingCustomers(int count) => GetUpcomingVisits(count).Select(item => item.Customer).ToList();

        /// <summary>Who will come next and what they will ask for, starting with the open order.</summary>
        public List<CustomerVisit> GetUpcomingVisits(int count)
        {
            var upcoming = new List<CustomerVisit>();
            recipeBook.CollectMenu(menu);
            if (menu.Count == 0) return upcoming;
            int first = ResumeIndex;
            for (int i = 0; i < count; i++)
            {
                upcoming.Add(i == 0 && CurrentOrder != null
                    ? new CustomerVisit
                    {
                        Customer = CurrentOrder.Customer, Recipe = CurrentOrder.Recipe,
                        Ingredients = CurrentOrder.Ingredients, Requests = CurrentOrder.Requests
                    }
                    : visits.GetVisit(first + i, menu));
            }
            return upcoming;
        }

        private OrderData CreateNextOrder(Predicate<IReadOnlyList<RecipeIngredient>> canSupply)
        {
            recipeBook.CollectMenu(menu);
            if (menu.Count == 0)
            {
                Debug.LogError("OrderManager needs at least one recipe.", this);
                return null;
            }

            CustomerVisit visit = PickOrder(canSupply);
            nextIndex++;
            return new OrderData(nextIndex, visit);
        }

        /// <summary>
        /// The planned order when the stall can make it, otherwise the next recipe of the menu that it can
        /// make. Locked recipes are never on the menu.
        /// </summary>
        private CustomerVisit PickOrder(Predicate<IReadOnlyList<RecipeIngredient>> canSupply)
        {
            CustomerVisit visit = visits.GetVisit(nextIndex, menu);
            RecipeData waiting = menu.Find(item => item.Id == waitingRecipeId);
            waitingRecipeId = null;
            // The customer who is already waiting keeps the order, whatever happened to the stock.
            if (waiting != null) return waiting == visit.Recipe ? visit : visits.ChangeOrder(nextIndex, waiting, menu);
            if (canSupply == null || canSupply(visit.Ingredients)) return visit;
            if (canSupply(visit.Recipe.Ingredients)) return visits.ChangeOrder(nextIndex, visit.Recipe, menu);

            for (int i = 0; i < menu.Count; i++)
            {
                RecipeData recipe = menu[(nextIndex + i) % menu.Count];
                if (canSupply(recipe.Ingredients)) return visits.ChangeOrder(nextIndex, recipe, menu);
            }
            return visits.ChangeOrder(nextIndex, visit.Recipe, menu);
        }
    }
}
