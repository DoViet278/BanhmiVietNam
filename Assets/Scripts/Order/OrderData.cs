using System;
using System.Collections.Generic;
using System.Text;

namespace BanhMi
{
    /// <summary>Runtime state of one order: who wants what, how long it took and how it turned out.</summary>
    public class OrderData
    {
        /// <summary>Counts up from 1 during one game.</summary>
        public int Id { get; }
        public CustomerData Customer { get; }
        public RecipeData Recipe { get; }
        /// <summary>What belongs into this sandwich: the recipe with the personal wishes of the customer.</summary>
        public IReadOnlyList<RecipeIngredient> Ingredients { get; }
        /// <summary>The wishes that are part of <see cref="Ingredients"/>. Empty for most orders.</summary>
        public IReadOnlyList<IngredientPreference> Requests { get; }
        /// <summary>Time since the order was accepted, without pauses.</summary>
        public float PreparationSeconds { get; private set; }
        /// <summary>Null until the sandwich was handed over. An order is judged only once.</summary>
        public QualityEvaluationResult Evaluation { get; private set; }

        public OrderData(int id, CustomerData customer, RecipeData recipe)
        {
            Id = id;
            Customer = customer;
            Recipe = recipe;
            Ingredients = recipe.Ingredients;
            Requests = Array.Empty<IngredientPreference>();
        }

        public OrderData(int id, CustomerVisit visit) : this(id, visit.Customer, visit.Recipe)
        {
            Ingredients = visit.Ingredients;
            Requests = visit.Requests;
        }

        public void AddPreparationTime(float seconds) => PreparationSeconds += seconds;

        public void SetEvaluation(QualityEvaluationResult result) => Evaluation ??= result;

        /// <summary>Readable filling list, e.g. "Pate, Chili x3".</summary>
        public string BuildIngredientSummary()
        {
            var builder = new StringBuilder();
            foreach (RecipeIngredient item in Ingredients)
            {
                if (item.ingredient == null) continue;
                if (builder.Length > 0) builder.Append(", ");
                builder.Append(item.ingredient.DisplayName);
                // Spreads are judged by how well they cover the bread, not by a count.
                // The non-breaking space keeps a quantity on the same line as its ingredient.
                if (!item.ingredient.IsSpread) builder.Append("\u00A0x").Append(item.quantity);
            }
            return builder.ToString();
        }
    }
}
