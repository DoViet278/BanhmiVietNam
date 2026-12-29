using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Ordered list of every ingredient the stall can use.</summary>
    [CreateAssetMenu(fileName = "IngredientCatalog", menuName = "Banh Mi/Ingredient Catalog")]
    public class IngredientCatalog : ScriptableObject
    {
        [SerializeField, Tooltip("Placed automatically at the start of every sandwich.")]
        private IngredientData defaultBread;
        [SerializeField] private List<IngredientData> ingredients = new List<IngredientData>();

        public IngredientData DefaultBread => defaultBread;
        public IReadOnlyList<IngredientData> Ingredients => ingredients;
    }
}
