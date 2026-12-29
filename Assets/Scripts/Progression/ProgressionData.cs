using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Everything the business can grow into. Recipes without unlock data are available from the start.
    /// Ingredients of a higher unlock level come with the first recipe or upgrade that needs them.
    /// </summary>
    [CreateAssetMenu(fileName = "BusinessProgression", menuName = "Banh Mi/Business Progression")]
    public class ProgressionData : ScriptableObject
    {
        [SerializeField] private List<RecipeData> recipes = new List<RecipeData>();
        [SerializeField, Tooltip("Shown in this order, sorted into the tabs by category.")]
        private List<UpgradeData> upgrades = new List<UpgradeData>();

        [Header("Stages of the shop")]
        [SerializeField, Tooltip("The first one is the start of the game.")]
        private List<ShopStageData> stages = new List<ShopStageData>();
        [SerializeField, Tooltip("Its level 1 leads to the second stage, and so on. Must also be in the list of upgrades.")]
        private UpgradeData stageUpgrade;

        public IReadOnlyList<RecipeData> Recipes => recipes;
        public IReadOnlyList<UpgradeData> Upgrades => upgrades;
        public IReadOnlyList<ShopStageData> Stages => stages;
        public UpgradeData StageUpgrade => stageUpgrade;
    }
}
