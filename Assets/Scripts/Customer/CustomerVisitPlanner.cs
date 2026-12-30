using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>One visit with everything looked up: who comes and what they will ask for.</summary>
    public class CustomerVisit
    {
        public CustomerData Customer;
        public RecipeData Recipe;
        /// <summary>The recipe with the personal wishes applied.</summary>
        public IReadOnlyList<RecipeIngredient> Ingredients;
        public IReadOnlyList<IngredientPreference> Requests = Array.Empty<IngredientPreference>();
    }

    /// <summary>
    /// Plans the visits of every business day once and keeps to the plan, so the shopping list, the missions and
    /// the orders all see the same future. <see cref="OrderManager"/> asks for visits by position.
    /// </summary>
    public class CustomerVisitPlanner : MonoBehaviour
    {
        [SerializeField] private RegularCustomerConfig config;
        [SerializeField] private GameManager game;
        [SerializeField] private GameProgress progress;
        [SerializeField] private RegularCustomerManager regulars;
        [SerializeField] private BusinessProgressionManager progression;
        [SerializeField, Tooltip("Knows which customers only come with a better reputation.")]
        private ReputationRewardManager reputationRewards;
        [SerializeField] private DailyEventEffects events;

        private readonly System.Random random = new System.Random();

        /// <summary>The plan of the current day for saving, or an empty one.</summary>
        public VisitPlan Plan { get; private set; } = new VisitPlan();

        public void Clear() => Plan = new VisitPlan();

        public void Restore(VisitPlan saved)
        {
            Plan = saved ?? new VisitPlan();
            Plan.visits ??= new List<PlannedVisit>();
            Plan.visits.RemoveAll(item => item == null);
        }

        /// <summary>The visit at a position of the sequence of orders. Asking again gives the same answer.</summary>
        public CustomerVisit GetVisit(int index, IReadOnlyList<RecipeData> menu)
        {
            PlannedVisit planned = GetPlanned(index, menu);
            CustomerData customer = config.Find(planned.customerId);
            if (customer == null) customer = GetPasserby(index);
            RecipeData recipe = menu.FirstOrDefault(item => item.Id == planned.recipeId);
            if (recipe == null) return CreateVisit(customer, menu[index % menu.Count], Array.Empty<IngredientPreference>());
            IEnumerable<IngredientPreference> wishes = customer.IsPersistent && planned.requests != null
                ? customer.Profile.IngredientPreferences.Where(item => item.ingredient != null && planned.requests.Contains(item.ingredient.Id))
                    // What they cannot eat comes before what would be nice.
                    .OrderByDescending(item => item.kind == PreferenceKind.Without)
                : Enumerable.Empty<IngredientPreference>();
            return CreateVisit(customer, recipe, wishes);
        }

        /// <summary>The kitchen cannot make the planned order, so the customer takes something else.</summary>
        public CustomerVisit ChangeOrder(int index, RecipeData recipe, IReadOnlyList<RecipeData> menu)
        {
            PlannedVisit planned = GetPlanned(index, menu);
            planned.recipeId = recipe.Id;
            planned.requests = new List<string>();
            return GetVisit(index, menu);
        }

        /// <summary>Whether this customer could come on that day: known well enough, and not here a moment ago.</summary>
        public bool CanVisit(CustomerData customer, int day)
        {
            if (customer == null || !customer.IsPersistent || reputationRewards.IsStillAway(customer)) return false;
            CustomerRuntimeData record = regulars.GetRecord(customer);
            return record == null || record.totalVisits == 0
                ? day >= customer.Profile.EarliestDay
                : day - record.lastVisitDay >= customer.Profile.MinimumDaysBetweenVisits;
        }

        /// <summary>Customers the player has met who may come back on that day.</summary>
        public List<CustomerData> GetPossibleReturns(int day) =>
            config.Regulars.Where(item => regulars.GetRecord(item) != null && CanVisit(item, day)).ToList();

        private CustomerVisit CreateVisit(CustomerData customer, RecipeData recipe, IEnumerable<IngredientPreference> wishes)
        {
            List<IngredientPreference> requests = CustomerPreferenceRules.ApplyAll(recipe.Ingredients, wishes, config.MaximumRequests,
                progression.IsSupplied, out IReadOnlyList<RecipeIngredient> content);
            return new CustomerVisit { Customer = customer, Recipe = recipe, Ingredients = content, Requests = requests };
        }

        private PlannedVisit GetPlanned(int index, IReadOnlyList<RecipeData> menu)
        {
            if (Plan.day != progress.CurrentDay || index < Plan.firstIndex) CreatePlan(index, menu);
            // More places than in the morning, for example after an upgrade: passers-by fill them.
            while (index >= Plan.firstIndex + Plan.visits.Count) Add(null, menu);
            return Plan.visits[index - Plan.firstIndex];
        }

        private void CreatePlan(int firstIndex, IReadOnlyList<RecipeData> menu)
        {
            Plan = new VisitPlan { day = progress.CurrentDay, firstIndex = firstIndex };
            IEnumerable<VisitCandidate> candidates = config.Regulars
                .Where(item => item != null && !reputationRewards.IsStillAway(item))
                .Select(item => new VisitCandidate
                {
                    Customer = item, Record = regulars.GetRecord(item), ChanceBonus = GetChanceBonus(item)
                });
            int places = Mathf.Max(1, game.RemainingCustomers);
            List<CustomerData> guests = CustomerVisitScheduler.Plan(candidates, Plan.day, places, config, random);
            InviteSpecialGuests(guests);
            foreach (CustomerData customer in guests) Add(customer, menu);
        }

        /// <summary>What the relationship and then the events add to the chance written on the profile.</summary>
        private float GetChanceBonus(CustomerData customer)
        {
            if (!customer.IsPersistent) return 0f;
            float chance = customer.Profile.ReturnChance + regulars.GetLevelData(customer).returnChanceBonus;
            return events.GetReturnChance(chance, customer) - customer.Profile.ReturnChance;
        }

        /// <summary>
        /// Customers an event brings take the place of a passer-by, or of somebody who has been here before when
        /// only one passer-by is left. Nobody comes twice, and nobody comes who could not come anyway.
        /// </summary>
        private void InviteSpecialGuests(List<CustomerData> guests)
        {
            foreach (CustomerData guest in config.Regulars)
            {
                float chance = events.GetSpecialChance(guest);
                if (chance <= 0f || guests.Contains(guest) || !CanVisit(guest, Plan.day) || random.NextDouble() >= chance) continue;
                int place = guests.Count(item => item == null) > 1
                    ? guests.FindLastIndex(item => item == null)
                    : guests.FindLastIndex(item => item != null && regulars.GetRecord(item) != null && events.GetSpecialChance(item) <= 0f);
                if (place >= 0) guests[place] = guest;
            }
        }

        /// <summary>
        /// The recipe at a place of the menu. Without an event the menu is simply repeated; with one, some
        /// recipes are drawn more often than others. Only recipes of the menu are ever drawn.
        /// </summary>
        private int PickRecipe(int index, IReadOnlyList<RecipeData> menu)
        {
            float[] weights = menu.Select(events.GetRequestWeight).ToArray();
            if (weights.All(item => Mathf.Approximately(item, 1f)) || weights.Sum() <= 0f) return index % menu.Count;
            double left = random.NextDouble() * weights.Sum();
            for (int i = 0; i < weights.Length; i++)
            {
                left -= weights[i];
                if (left < 0d && weights[i] > 0f) return i;
            }
            return index % menu.Count;
        }

        /// <param name="customer">Null for a passer-by.</param>
        private void Add(CustomerData customer, IReadOnlyList<RecipeData> menu)
        {
            int index = Plan.firstIndex + Plan.visits.Count;
            if (customer == null) customer = GetPasserby(index);
            int recipe = PickRecipe(index, menu);
            var visit = new PlannedVisit { customerId = customer.Id, recipeId = menu[recipe].Id };
            Plan.visits.Add(visit);

            if (!customer.IsPersistent) return;

            // New faces try what the menu offers. From the second visit on they know what they like.
            CustomerProfileData profile = customer.Profile;
            CustomerRuntimeData record = regulars.GetRecord(customer);
            visit.recipeId = CustomerPreferenceRules.FindAcceptable(profile, record, menu, recipe).Id;
            if (record == null || record.totalVisits == 0) return;
            RecipeData preferred = CustomerPreferenceRules.FindPreferred(profile, menu);
            if (preferred != null && random.NextDouble() < profile.PreferredRecipeChance) visit.recipeId = preferred.Id;
            // Only wishes the player has learned about, so nobody is judged by a secret.
            bool inTheMood = random.NextDouble() < profile.RequestChance;
            visit.requests = profile.IngredientPreferences.Where(item => record.Knows(item) && (inTheMood || item.kind == PreferenceKind.Without))
                .Select(item => item.ingredient.Id).ToList();
        }

        private CustomerData GetPasserby(int index) => config.Passersby.Count > 0
            ? config.Passersby[index % config.Passersby.Count]
            : config.Regulars[index % config.Regulars.Count];
    }
}
