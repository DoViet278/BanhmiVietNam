using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>The tabs of the upgrade screen. Saved in assets as numbers, so only append.</summary>
    public enum UpgradeCategory
    {
        Facilities,
        Equipment,
        CustomerService,
        Expansion
    }

    [Serializable]
    public struct ShopStatBonus
    {
        public ShopStat stat;
        [Tooltip("Added to the statistic. 0.2 = +20 % for statistics whose normal value is 1.")] public float amount;
    }

    [Serializable]
    public struct RequiredUpgrade
    {
        public UpgradeData upgrade;
        [Min(1)] public int level;
    }

    /// <summary>What must be true before a level can be bought. Zero or empty means "does not matter".</summary>
    [Serializable]
    public class UpgradeRequirements
    {
        [Min(0)] public int reputation;
        [Min(0)] public int businessDay;
        [Min(0), Tooltip("Stage of the shop, 1 to 5.")] public int shopLevel;
        public List<RequiredUpgrade> upgrades = new List<RequiredUpgrade>();
        public List<RecipeData> recipes = new List<RecipeData>();
    }

    /// <summary>One level that can be bought.</summary>
    [Serializable]
    public class UpgradeLevelData
    {
        [Min(0), Tooltip("In VND.")] public int price;
        [Tooltip("What this level adds on top of the levels before it.")]
        public List<ShopStatBonus> bonuses = new List<ShopStatBonus>();
        public UpgradeRequirements requirements = new UpgradeRequirements();
        public List<IngredientData> unlockedIngredients = new List<IngredientData>();
        public List<RecipeData> unlockedRecipes = new List<RecipeData>();
    }

    /// <summary>
    /// Something the player can buy to improve the business, in one or more levels. Holds no progress;
    /// that is <see cref="ShopUpgradeRuntimeData"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "Upgrade", menuName = "Banh Mi/Shop Upgrade")]
    public class UpgradeData : ScriptableObject
    {
        [SerializeField, Tooltip("Stable unique ID, stored in save files.")] private string id;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField, Tooltip("Used on the card.")] private Sprite icon;
        [SerializeField, Tooltip("Large picture after buying. Empty = the icon.")] private Sprite previewImage;
        [SerializeField] private UpgradeCategory category;
        [SerializeField, Tooltip("Off: shown as \"Coming soon\" and cannot be bought.")] private bool available = true;
        [SerializeField, Tooltip("The number of entries is the maximum level.")]
        private List<UpgradeLevelData> levels = new List<UpgradeLevelData>();

        [SerializeField, Tooltip("How it looks in the scene: entry 0 for level 1, and so on. A missing entry keeps the "
            + "picture of the level before. Only used when ShopVisuals has a picture for this upgrade.")]
        private List<Sprite> sceneSprites = new List<Sprite>();

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public Sprite PreviewImage => previewImage != null ? previewImage : icon;
        public UpgradeCategory Category => category;
        public bool Available => available && levels.Count > 0;
        public int MaxLevel => levels.Count;

        /// <summary>Picture for the scene at this level, or null when the scene keeps its own.</summary>
        public Sprite GetSceneSprite(int level)
        {
            for (int i = Mathf.Min(level, sceneSprites.Count) - 1; i >= 0; i--) if (sceneSprites[i] != null) return sceneSprites[i];
            return null;
        }

        /// <param name="level">Counts from 1.</param>
        public UpgradeLevelData GetLevel(int level) => level >= 1 && level <= levels.Count ? levels[level - 1] : null;
    }
}
