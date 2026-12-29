using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// What a mission can ask for. Every value needs a rule in <see cref="MissionObjectiveRules"/>.
    /// Assets store the numbers, so only append.
    /// </summary>
    public enum MissionObjectiveType
    {
        CompleteOrders = 0,
        EarnMoney = 1,
        QualityOrders = 2,
        PrepareRecipe = 3,
        DifferentRecipes = 4,
        ServeCustomer = 5,
        FlawlessOrders = 6,
        ReachReputationLevel = 7,
        PurchaseUpgrades = 8
    }

    /// <summary>One thing to do. The optional limits work with every objective that is about orders.</summary>
    [Serializable]
    public class MissionObjective
    {
        public MissionObjectiveType type;

        [Min(0), Tooltip("Orders, customers, recipes, upgrades or VND. For Reach Reputation Level: the level, 0 = the next one.")]
        public int target = 1;

        [Tooltip("Only orders of this recipe count. Needed for Prepare Recipe.")]
        public RecipeData recipe;

        [Tooltip("Only orders of this customer count. Needed for Serve Customer.")]
        public CustomerData customer;

        [Range(0, 100), Tooltip("Only orders with at least this score count. 0 = any.")]
        public int minimumScore;

        [Tooltip("Only orders with at least this rating count. Poor = any.")]
        public QualityRating minimumRating = QualityRating.Poor;

        [Tooltip("Only for Purchase Upgrades. Empty = any upgrade.")]
        public UpgradeData upgrade;

        [Tooltip("Shown behind the numbers, e.g. \"đơn đã xong\". Empty = the normal text of the type.")]
        public string unit = string.Empty;

        public string RequiredRecipeId => recipe != null ? recipe.Id : string.Empty;
        public string RequiredCustomerId => customer != null ? customer.Id : string.Empty;
        public bool HasQualityLimit => minimumScore > 0 || minimumRating > QualityRating.Poor;

        /// <summary>Whether an order of this recipe and customer could count.</summary>
        public bool Fits(RecipeData orderedRecipe, CustomerData guest) =>
            (recipe == null || recipe == orderedRecipe) && (customer == null || customer == guest);

        /// <summary>Whether a finished order counts. The quality is only read from its evaluation.</summary>
        public bool Accepts(OrderData order, QualityEvaluationResult result) =>
            Fits(order.Recipe, order.Customer) && result.score >= minimumScore && result.rating >= minimumRating;
    }
}
