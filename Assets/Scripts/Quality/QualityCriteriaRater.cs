using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Compares the measurements of a sandwich with the order and scores every criterion. Plain C#
    /// without scene access, so every rule can be unit tested.
    /// </summary>
    public class QualityCriteriaRater
    {
        private readonly QualityEvaluationConfig config;
        private readonly ToastSettings toast;
        private readonly CuttingSettings cutting;

        private IReadOnlyList<RecipeIngredient> ordered;
        private CookingQualityData data;
        private QualityCriterion current;
        private List<QualityFinding> findings;

        public QualityCriteriaRater(QualityEvaluationConfig config, ToastSettings toast, CuttingSettings cutting)
        {
            this.config = config;
            this.toast = toast;
            this.cutting = cutting;
        }

        /// <param name="content">The fillings the customer wants.</param>
        /// <param name="seconds">Preparation time, or null when it was not measured.</param>
        /// <param name="patience">1 = average customer, higher waits longer.</param>
        /// <param name="observations">Receives the reasons behind the scores.</param>
        public List<QualityCriterion> Rate(IReadOnlyList<RecipeIngredient> content, CookingQualityData measured, float? seconds, float patience,
            List<QualityFinding> observations)
        {
            ordered = content;
            data = measured;
            findings = observations;
            var result = new List<QualityCriterion>();
            foreach (QualityCriterionConfig item in config.Criteria)
            {
                current = new QualityCriterion { id = item.id, name = item.displayName, weight = item.weight };
                float? score = item.weight > 0f ? RateCriterion(item, seconds, patience) : null;
                current.applicable = score.HasValue;
                current.score = Mathf.RoundToInt(Mathf.Clamp(score ?? 0f, 0f, 100f));
                result.Add(current);
            }
            return result;
        }

        /// <summary>Null when the criterion does not apply to this order or was not measured.</summary>
        private float? RateCriterion(QualityCriterionConfig item, float? seconds, float patience)
        {
            switch (item.id)
            {
                case QualityCriterionId.IngredientAccuracy: return RateAccuracy();
                case QualityCriterionId.Quantity: return RateQuantity();
                case QualityCriterionId.Toasting: return RateToasting();
                case QualityCriterionId.Butter:
                case QualityCriterionId.Pate:
                case QualityCriterionId.Sauce: return RateSpread(item.spread);
                case QualityCriterionId.Vegetables: return RateVegetables();
                case QualityCriterionId.Placement: return RatePlacement();
                case QualityCriterionId.Time: return seconds.HasValue ? RateTime(seconds.Value, patience) : (float?)null;
                default: return null;
            }
        }

        // ---- the right ingredients

        private float? RateAccuracy()
        {
            if (data.Contents == null) return null;

            int required = 0;
            int present = 0;
            var wanted = new HashSet<IngredientData>();
            foreach (RecipeIngredient item in ordered)
            {
                if (item.ingredient == null || !wanted.Add(item.ingredient)) continue;
                required++;
                if (data.GetCount(item.ingredient) > 0) present++;
                else Notice(FeedbackCode.IngredientMissing, item.ingredient);
            }
            if (required == 0) return null;

            int unwanted = 0;
            foreach (KeyValuePair<IngredientData, int> portion in data.Contents)
            {
                if (portion.Key.IsBread || wanted.Contains(portion.Key) || portion.Value <= config.ExtraPieceTolerance) continue;
                unwanted++;
                Notice(FeedbackCode.IngredientUnwanted, portion.Key, portion.Value);
            }
            if (present == required && unwanted == 0) Praise(FeedbackCode.AllIngredientsRight);
            return 100f * present / required - unwanted * config.ExtraIngredientPenalty;
        }

        /// <summary>Counts pieces. Spreads are judged by how they cover the bread, not by knife dips.</summary>
        private float? RateQuantity()
        {
            if (data.Contents == null) return null;

            float sum = 0f;
            int kinds = 0;
            bool exact = true;
            foreach (RecipeIngredient item in ordered)
            {
                if (item.ingredient == null || item.ingredient.IsSpread) continue;
                kinds++;
                int count = data.GetCount(item.ingredient);
                int error = Mathf.Max(0, Mathf.Abs(count - item.quantity) - config.QuantityTolerance);
                sum += 100f * Mathf.Clamp01(1f - error / (float)Mathf.Max(1, item.quantity));
                if (error == 0) continue;
                exact = false;
                // A missing ingredient was already mentioned.
                if (count > item.quantity) Notice(FeedbackCode.TooMany, item.ingredient, count, item.quantity);
                else if (count > 0) Notice(FeedbackCode.TooFew, item.ingredient, count, item.quantity);
            }
            if (kinds == 0) return null;
            if (exact) Praise(FeedbackCode.QuantitiesRight);
            return sum / kinds;
        }

        // ---- cooking

        private float? RateToasting()
        {
            if (!data.HeatedSeconds.HasValue) return null;

            ToastQuality quality = toast.GetQuality(data.HeatedSeconds.Value);
            switch (quality)
            {
                case ToastQuality.Raw: Notice(FeedbackCode.BreadRaw); break;
                case ToastQuality.ClearlyUnder: Notice(FeedbackCode.BreadClearlyUnder); break;
                case ToastQuality.SlightlyUnder: Notice(FeedbackCode.BreadSlightlyUnder); break;
                case ToastQuality.SlightlyOver: Notice(FeedbackCode.BreadSlightlyOver); break;
                case ToastQuality.Burnt: Notice(FeedbackCode.BreadBurnt); break;
                default: Praise(FeedbackCode.ToastPerfect); break;
            }
            return config.GetToastScore(quality);
        }

        private float? RateSpread(IngredientData spread)
        {
            // Only judged when it was ordered; unordered spreads already count as unwanted.
            if (spread == null || data.Spreads == null || !IsOrdered(spread)) return null;
            int index = data.Spreads.FindIndex(sample => sample.Ingredient == spread);
            if (index < 0) return null;

            SpreadSample sample = data.Spreads[index];
            if (data.GetCount(spread) == 0) return 0f;

            SpreadProfile profile = spread.Spread;
            float share = sample.Coverage / Mathf.Max(0.01f, profile.targetCoverage);
            if (share < config.AlmostNoneShare)
            {
                Notice(FeedbackCode.SpreadAlmostNone, spread);
                return config.PoorSpreadScore;
            }
            if (sample.Coverage > profile.maximumCoverage || sample.Thickness > profile.maximumThickness)
            {
                Notice(FeedbackCode.SpreadTooMuch, spread);
                return config.AverageSpreadScore;
            }
            if (share < config.SlightlyThinShare)
            {
                Notice(FeedbackCode.SpreadThin, spread);
                return config.AverageSpreadScore;
            }
            if (sample.Consistency < config.EvenConsistency || sample.Distribution < config.EvenDistribution)
            {
                Notice(FeedbackCode.SpreadUneven, spread);
                return config.AverageSpreadScore;
            }
            if (share < 1f)
            {
                Notice(FeedbackCode.SpreadSlightlyThin, spread);
                return config.GoodSpreadScore;
            }
            Praise(FeedbackCode.SpreadExcellent, spread);
            return config.ExcellentSpreadScore;
        }

        private float? RateVegetables()
        {
            if (data.SliceIngredient == null || data.SliceThicknesses == null || !IsOrdered(data.SliceIngredient)) return null;
            // Ordered but never cut. The missing ingredient was already mentioned.
            if (data.GetCount(data.SliceIngredient) == 0) return 0f;
            if (data.SliceThicknesses.Count == 0) return null;

            float sum = 0f;
            int thin = 0;
            int thick = 0;
            foreach (float thickness in data.SliceThicknesses)
            {
                CutQuality quality = cutting.GetQuality(thickness);
                sum += config.GetCutScore(quality);
                if (quality == CutQuality.TooThin || quality == CutQuality.MuchTooThin) thin++;
                if (quality == CutQuality.TooThick || quality == CutQuality.MuchTooThick) thick++;
            }
            int count = data.SliceThicknesses.Count;
            if (thin > 0) Notice(FeedbackCode.CutsTooThin, data.SliceIngredient, thin, count);
            if (thick > 0) Notice(FeedbackCode.CutsTooThick, data.SliceIngredient, thick, count);
            if (thin + thick == 0) Praise(FeedbackCode.CutsGood, data.SliceIngredient);
            return sum / count;
        }

        // ---- presentation

        private float? RatePlacement()
        {
            if (data.Pieces == null || data.Pieces.Count == 0) return null;

            int count = data.Pieces.Count;
            int outside = 0;
            int piled = 0;
            float left = float.MaxValue;
            float right = float.MinValue;
            for (int i = 0; i < count; i++)
            {
                PlacedPiece piece = data.Pieces[i];
                if (piece.InsideShare < config.RequiredInsideShare) outside++;
                if (LiesOnTwin(i)) piled++;
                left = Mathf.Min(left, piece.Position.x);
                right = Mathf.Max(right, piece.Position.x);
            }

            float score = 100f;
            if (outside > 0)
            {
                score -= config.OutsidePenalty * outside / count;
                Notice(FeedbackCode.PiecesOutside, null, outside, count);
            }
            float pileShare = piled / (float)count;
            if (pileShare > config.ToleratedPileShare)
            {
                score -= config.PilePenalty * Mathf.InverseLerp(config.ToleratedPileShare, 1f, pileShare);
                Notice(FeedbackCode.PiecesPiled, null, piled, count);
            }
            if (count >= config.MinimumPiecesForWidth && data.BreadWidth > 0f)
            {
                float reach = (right - left) / data.BreadWidth;
                if (reach < config.RequiredSpreadWidth)
                {
                    score -= config.NarrowPenalty * (1f - reach / config.RequiredSpreadWidth);
                    Notice(FeedbackCode.PiecesNarrow);
                }
            }
            if (score >= 100f) Praise(FeedbackCode.PlacementNeat);
            return score;
        }

        /// <summary>Different fillings may overlap, that is how a sandwich works; the same one twice is a pile.</summary>
        private bool LiesOnTwin(int index)
        {
            PlacedPiece piece = data.Pieces[index];
            for (int i = 0; i < index; i++)
            {
                if (data.Pieces[i].Ingredient == piece.Ingredient
                    && Vector2.Distance(data.Pieces[i].Position, piece.Position) < config.PileDistance) return true;
            }
            return false;
        }

        private float RateTime(float seconds, float patience)
        {
            ServiceSpeed speed = config.GetSpeed(seconds, patience);
            int rounded = Mathf.RoundToInt(seconds);
            if (speed == ServiceSpeed.Fast) Praise(FeedbackCode.ServiceFast, null, rounded);
            else if (speed == ServiceSpeed.Slow) Notice(FeedbackCode.ServiceSlow, null, rounded);
            else if (speed == ServiceSpeed.Expired) Notice(FeedbackCode.PatienceExpired, null, rounded);
            return config.GetSpeedScore(speed);
        }

        // ---- shared

        private bool IsOrdered(IngredientData ingredient)
        {
            foreach (RecipeIngredient item in ordered) if (item.ingredient == ingredient) return true;
            return false;
        }

        private void Praise(FeedbackCode code, IngredientData ingredient = null, int actual = 0)
        {
            Add(code, true, ingredient, actual, 0);
        }

        private void Notice(FeedbackCode code, IngredientData ingredient = null, int actual = 0, int expected = 0)
        {
            Add(code, false, ingredient, actual, expected);
        }

        private void Add(FeedbackCode code, bool positive, IngredientData ingredient, int actual, int expected)
        {
            findings.Add(new QualityFinding
            {
                code = code,
                criterion = current.id,
                positive = positive,
                ingredientId = ingredient != null ? ingredient.Id : string.Empty,
                ingredientName = ingredient != null ? ingredient.InlineName : string.Empty,
                actual = actual,
                expected = expected
            });
        }
    }
}
