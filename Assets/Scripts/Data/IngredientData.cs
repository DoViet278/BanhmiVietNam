using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Static definition of one ingredient. Runtime stock lives in <see cref="InventoryManager"/>,
    /// so playing the game never modifies this asset.
    /// </summary>
    [CreateAssetMenu(fileName = "Ingredient", menuName = "Banh Mi/Ingredient")]
    public class IngredientData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("Stable unique ID. Used as the inventory key.")]
        private string id;
        [SerializeField] private string displayName;
        [SerializeField] private IngredientType type;

        [Header("Economy")]
        [SerializeField, Min(0), Tooltip("Cost of one portion, in VND.")]
        private int purchasePrice;
        [SerializeField, Min(1), Tooltip("1 = sold from the start. Higher ones come with a recipe or upgrade that needs them.")]
        private int unlockLevel = 1;
        [SerializeField, Min(0), Tooltip("What a new player already owns.")] private int startingQuantity;
        [SerializeField, Min(0), Tooltip("At this quantity or below, the player is warned.")] private int lowStockLevel = 3;

        [Header("Cooking")]
        [SerializeField] private IngredientHandling handling;
        [SerializeField, Min(1), Tooltip("Maximum portions allowed in one sandwich.")]
        private int maxPortions = 5;

        [SerializeField, Tooltip("What cutting produces. Only used by CutFirst ingredients.")]
        private IngredientData preparedForm;
        [SerializeField, Min(1), Tooltip("Pieces the shop expects from cutting one. Only used for the shopping list.")]
        private int preparedYield = 8;
        [SerializeField, Tooltip("Only used by ingredients that are spread or squeezed.")]
        private SpreadProfile spread = new SpreadProfile();

        [Header("Visuals")]
        [SerializeField] private Sprite icon;
        [SerializeField, Tooltip("One piece as it lies on the bread.")]
        private Sprite layerSprite;
        [SerializeField, Min(0.1f)] private float layerScale = 1f;

        public string Id => id;
        public string DisplayName => displayName;
        /// <summary>The name for use inside a sentence, where Vietnamese writes it in lower case.</summary>
        public string InlineName => string.IsNullOrEmpty(displayName) ? displayName : char.ToLowerInvariant(displayName[0]) + displayName.Substring(1);
        public IngredientType Type => type;
        public bool IsBread => type == IngredientType.Bread;
        public int PurchasePrice => purchasePrice;
        public int UnlockLevel => unlockLevel;
        public int StartingQuantity => startingQuantity;
        public int LowStockLevel => lowStockLevel;
        public IngredientHandling Handling => handling;
        public int MaxPortions => maxPortions;
        public IngredientData PreparedForm => preparedForm;
        public int PreparedYield => preparedYield;
        public SpreadProfile Spread => spread;
        public bool IsSpread => handling == IngredientHandling.SpreadWithKnife || handling == IngredientHandling.Squeeze;
        public Sprite Icon => icon;
        public Sprite LayerSprite => layerSprite;
        public float LayerScale => layerScale;
    }
}
