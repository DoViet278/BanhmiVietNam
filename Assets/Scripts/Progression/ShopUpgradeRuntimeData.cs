using System;

namespace BanhMi
{
    /// <summary>What the player owns of one upgrade. Written to the save file.</summary>
    [Serializable]
    public class ShopUpgradeRuntimeData
    {
        public string upgradeId;
        /// <summary>0 = not bought yet.</summary>
        public int level;
        public int moneySpent;
        /// <summary>
        /// Highest level whose requirements were met once. It stays open, so losing reputation later
        /// never locks it again.
        /// </summary>
        public int unlockedLevel;
    }
}
