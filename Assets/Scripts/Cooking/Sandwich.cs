using System.Collections.Generic;

namespace BanhMi
{
    /// <summary>Contents of the sandwich being prepared. Plain C#, so it can be unit tested.</summary>
    public class Sandwich
    {
        private readonly Dictionary<IngredientData, int> portions = new Dictionary<IngredientData, int>();

        public IReadOnlyDictionary<IngredientData, int> Portions => portions;
        public bool HasBread { get; private set; }
        public int FillingCount { get; private set; }

        public int GetCount(IngredientData ingredient)
        {
            return ingredient != null && portions.TryGetValue(ingredient, out int count) ? count : 0;
        }

        /// <summary>Adds one portion and returns the new count.</summary>
        public int Add(IngredientData ingredient)
        {
            int count = GetCount(ingredient) + 1;
            portions[ingredient] = count;

            if (ingredient.IsBread) HasBread = true;
            else FillingCount++;

            return count;
        }

        /// <summary>Removes one portion. Returns false when the ingredient is not present.</summary>
        public bool Remove(IngredientData ingredient)
        {
            int count = GetCount(ingredient);
            if (count == 0) return false;

            if (count == 1) portions.Remove(ingredient);
            else portions[ingredient] = count - 1;

            if (ingredient.IsBread) HasBread = false;
            else FillingCount--;

            return true;
        }

        public void Clear()
        {
            portions.Clear();
            HasBread = false;
            FillingCount = 0;
        }
    }
}
