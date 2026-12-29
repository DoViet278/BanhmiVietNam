using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    public static class QualityScoreCalculator
    {
        /// <summary>
        /// Weighted average of the applicable criteria: Sum(weight * score) / Sum(weight), 0..100.
        /// Criteria that did not apply change neither side of the division.
        /// </summary>
        public static int Calculate(IEnumerable<QualityCriterion> criteria)
        {
            float sum = 0f;
            float weights = 0f;
            foreach (QualityCriterion criterion in criteria)
            {
                if (!criterion.applicable || criterion.weight <= 0f) continue;
                sum += criterion.weight * Mathf.Clamp(criterion.score, 0, 100);
                weights += criterion.weight;
            }
            return weights > 0f ? Mathf.RoundToInt(sum / weights) : 0;
        }
    }
}
