using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>How a spread looks and behaves. Lengths are in bread units; the bread face is about 800 wide.</summary>
    [Serializable]
    public class SpreadProfile
    {
        public Color color = Color.white;
        [Tooltip("Used at thin edges and for streaks.")]
        public Color shade = Color.gray;
        [Range(0f, 1f), Tooltip("Amount of dark flecks, e.g. for pate.")]
        public float speckles;
        [Min(4f)] public float brushRadius = 42f;
        [Min(50f), Tooltip("Distance one knife load or squeeze covers before running out.")]
        public float loadLength = 1500f;
        [Range(0.05f, 1f), Tooltip("Share of the bread that counts as fully spread.")]
        public float targetCoverage = 0.6f;
        [Range(0.05f, 1f), Tooltip("Covering more of the bread than this is too much. 1 = the whole bread is fine.")]
        public float maximumCoverage = 1f;
        [Range(0.3f, 1.5f), Tooltip("Average thickness above which it is too much. One pass of the knife is about 1.")]
        public float maximumThickness = 1.39f;
    }
}
