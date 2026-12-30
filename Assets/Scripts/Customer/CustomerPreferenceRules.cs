using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Turns the taste of a customer into the content of an order. Plain C#, so every rule can be unit
    /// tested. The recipe itself is never changed.
    /// </summary>
    public static class CustomerPreferenceRules
    {
        /// <summary>A sandwich keeps at least this many fillings, whatever is left out.</summary>
        private const int MinimumFillings = 2;

        /// <summary>
        /// The content after one wish, or null when the wish makes no sense for it: nothing to leave out,
        /// no room for more, or an ingredient the shop does not have yet.
        /// </summary>
        public static List<RecipeIngredient> Apply(IReadOnlyList<RecipeIngredient> content, IngredientPreference wish,
            Func<IngredientData, bool> isAvailable)
        {
            if (wish?.ingredient == null || wish.ingredient.IsBread) return null;
            var result = new List<RecipeIngredient>(content);
            int index = result.FindIndex(item => item.ingredient == wish.ingredient);
            if (index < 0)
            {
                if (wish.kind != PreferenceKind.Extra || !isAvailable(wish.ingredient)) return null;
                int added = wish.ingredient.IsSpread ? 1 : Mathf.Min(wish.amount, wish.ingredient.MaxPortions);
                result.Add(new RecipeIngredient { ingredient = wish.ingredient, quantity = added });
                return result;
            }

            RecipeIngredient changed = result[index];
            if (wish.kind == PreferenceKind.Without)
            {
                if (result.Count <= MinimumFillings) return null;
                result.RemoveAt(index);
                return result;
            }
            // Spreads are judged by how they cover the bread, so more or less of them cannot be ordered.
            if (wish.ingredient.IsSpread) return null;
            int wanted = changed.quantity + (wish.kind == PreferenceKind.Extra ? wish.amount : -wish.amount);
            changed.quantity = Mathf.Clamp(wanted, 1, wish.ingredient.MaxPortions);
            if (changed.quantity == result[index].quantity) return null;
            result[index] = changed;
            return result;
        }

        /// <summary>Applies several wishes. The ones that did not fit are left out of the returned list.</summary>
        public static List<IngredientPreference> ApplyAll(IReadOnlyList<RecipeIngredient> recipe,
            IEnumerable<IngredientPreference> wishes, int limit, Func<IngredientData, bool> isAvailable,
            out IReadOnlyList<RecipeIngredient> content)
        {
            content = recipe;
            var applied = new List<IngredientPreference>();
            foreach (IngredientPreference wish in wishes)
            {
                if (applied.Count >= limit) break;
                // Two wishes about the same ingredient would contradict each other.
                if (wish == null || applied.Exists(item => item.ingredient == wish.ingredient)) continue;
                List<RecipeIngredient> changed = Apply(content, wish, isAvailable);
                if (changed == null) continue;
                content = changed;
                applied.Add(wish);
            }
            return applied;
        }

        /// <summary>
        /// The recipe at this place of the menu, or the next one without anything the customer refuses to eat.
        /// Refusals the player knows about do not matter, because the customer will mention them.
        /// </summary>
        public static RecipeData FindAcceptable(CustomerProfileData profile, CustomerRuntimeData record, IReadOnlyList<RecipeData> menu, int index)
        {
            bool IsRefused(RecipeIngredient item)
            {
                foreach (IngredientPreference wish in profile.IngredientPreferences)
                {
                    if (wish.kind == PreferenceKind.Without && wish.ingredient == item.ingredient) return record == null || !record.Knows(wish);
                }
                return false;
            }
            for (int i = 0; i < menu.Count; i++)
            {
                RecipeData recipe = menu[(index + i) % menu.Count];
                bool refused = false;
                foreach (RecipeIngredient item in recipe.Ingredients) refused |= IsRefused(item);
                if (!refused) return recipe;
            }
            return menu[index % menu.Count];
        }

        /// <summary>The best liked recipe that is on the menu, or null.</summary>
        public static RecipeData FindPreferred(CustomerProfileData profile, IReadOnlyList<RecipeData> menu)
        {
            foreach (RecipeData liked in profile.PreferredRecipes)
            {
                if (liked == null) continue;
                foreach (RecipeData offered in menu) if (offered == liked) return liked;
            }
            return null;
        }
    }
}
