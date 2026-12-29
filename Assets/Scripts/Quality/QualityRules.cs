using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>The price rule for wrong orders. Independent of the quality score.</summary>
    public static class QualityRules
    {
        /// <summary>
        /// 0..1 share of correct fillings, which decides the price. Missing pieces cost their full share,
        /// unwanted ones half of it. Spreads count once, however often the knife was dipped.
        /// </summary>
        public static float RateOrder(IReadOnlyList<RecipeIngredient> recipe, IReadOnlyDictionary<IngredientData, int> contents)
        {
            int required = 0;
            int correct = 0;
            int unwanted = 0;
            var wanted = new HashSet<IngredientData>();
            foreach (RecipeIngredient item in recipe)
            {
                if (item.ingredient == null) continue;
                wanted.Add(item.ingredient);
                int quantity = item.ingredient.IsSpread ? 1 : item.quantity;
                int count = CountOf(item.ingredient, contents.TryGetValue(item.ingredient, out int portions) ? portions : 0);
                required += quantity;
                correct += Mathf.Min(count, quantity);
                unwanted += Mathf.Max(0, count - quantity);
            }
            foreach (KeyValuePair<IngredientData, int> portion in contents)
            {
                if (!portion.Key.IsBread && !wanted.Contains(portion.Key)) unwanted += CountOf(portion.Key, portion.Value);
            }
            return required == 0 ? 1f : Mathf.Clamp01((correct - unwanted * 0.5f) / required);
        }

        private static int CountOf(IngredientData ingredient, int portions)
        {
            return ingredient.IsSpread ? Mathf.Min(portions, 1) : portions;
        }
    }
}
