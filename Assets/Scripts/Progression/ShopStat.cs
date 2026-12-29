namespace BanhMi
{
    /// <summary>
    /// Everything the shop can improve. Systems ask <see cref="ShopUpgradeManager.GetStat"/> for the current
    /// value; the values without any upgrade are in <see cref="BusinessSettings"/>. Saved in assets as
    /// numbers, so only append.
    /// </summary>
    public enum ShopStat
    {
        None = 0,
        /// <summary>Length of the queue of one day. Used by GameManager.</summary>
        CustomersPerDay = 1,
        /// <summary>1 = normal. How fast bread turns golden. Used by BreadToastingController.</summary>
        ToastingSpeed = 2,
        /// <summary>Pieces of each ingredient that can be kept. Limits buying. Used by IngredientShopManager.</summary>
        StorageCapacity = 3,
        /// <summary>1 = normal. How long bread stays golden before it burns. Used by BreadToastingController.</summary>
        GoldenTime = 4,
        /// <summary>1 = normal. How crooked a cut may be. Used by CucumberCuttingController.</summary>
        CuttingTolerance = 5,
        /// <summary>1 = normal. How far one knife load or squeeze reaches. Used by SpreadingController.</summary>
        SpreadLength = 6,
        /// <summary>1 = normal. How long customers wait happily. Used by OrderEvaluator.</summary>
        CustomerPatience = 7,
        /// <summary>1 = normal. More customers, on top of the reputation. Used by ReputationEffects.</summary>
        CustomerAttraction = 8
    }
}
