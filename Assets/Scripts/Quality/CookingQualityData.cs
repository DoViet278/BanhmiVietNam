using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>One spread as it lies on the bread. Only the area inside the bread is ever measured.</summary>
    public struct SpreadSample
    {
        public IngredientData Ingredient;
        /// <summary>0..1 share of the bread that is covered.</summary>
        public float Coverage;
        /// <summary>0..1, 1 = the covered part is equally thick everywhere.</summary>
        public float Consistency;
        /// <summary>0..1, 1 = all regions of the bread got the same share.</summary>
        public float Distribution;
        /// <summary>Average thickness of the covered part; one pass of the knife is about 1.</summary>
        public float Thickness;
    }

    /// <summary>One piece that was placed by hand.</summary>
    public struct PlacedPiece
    {
        public IngredientData Ingredient;
        /// <summary>Centre, in bread units.</summary>
        public Vector2 Position;
        /// <summary>0..1 share of the piece that lies on the bread.</summary>
        public float InsideShare;
    }

    /// <summary>
    /// What really happened while one sandwich was made. Each mechanic fills in its own part; a part that
    /// stays null was not measured and is never scored.
    /// </summary>
    public class CookingQualityData
    {
        public Dictionary<IngredientData, int> Contents;
        public float? HeatedSeconds;
        public List<SpreadSample> Spreads;
        /// <summary>The ingredient that only exists after cutting.</summary>
        public IngredientData SliceIngredient;
        public List<float> SliceThicknesses;
        public List<PlacedPiece> Pieces;
        public float BreadWidth;

        public int GetCount(IngredientData ingredient)
        {
            return Contents != null && ingredient != null && Contents.TryGetValue(ingredient, out int count) ? count : 0;
        }
    }

    /// <summary>
    /// Implemented by cooking mechanics whose work can be judged. This is all the evaluation knows about
    /// them, so a new mechanic only needs to implement it and be listed in <see cref="OrderEvaluator"/>.
    /// </summary>
    public interface IQualityDataSource
    {
        void WriteQualityData(CookingQualityData data);
    }
}
