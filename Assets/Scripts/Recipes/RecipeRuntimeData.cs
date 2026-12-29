using System;

namespace BanhMi
{
    /// <summary>
    /// What the game remembers about a recipe that was unlocked while playing. Written to the save file.
    /// Whether a recipe is unlocked is kept in one place only, <see cref="BusinessProgressionManager"/>.
    /// </summary>
    [Serializable]
    public class RecipeRuntimeData
    {
        public string recipeId;
        public int unlockedDay = 1;
        /// <summary>Customers ask for it from this day on.</summary>
        public int menuDay = 1;
        /// <summary>The unlock message was confirmed.</summary>
        public bool announced;
        /// <summary>The player has not looked at its page yet.</summary>
        public bool isNew;
    }
}
