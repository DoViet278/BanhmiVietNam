using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Grid storing how thickly each spot of the bread is covered. Cells outside the bread never
    /// receive anything. Plain C#, so it can be unit tested.
    /// </summary>
    public class SpreadMask
    {
        /// <summary>Thickness from which a cell counts as covered.</summary>
        public const float CoveredThreshold = 0.3f;
        private const float MaxAmount = 1.5f;
        // Stamps overlap about six times along a stroke; this makes one pass add roughly 1.
        private const float StampAmount = 0.3f;
        private const float StampSpacing = 0.35f;

        private readonly float[] amounts;
        private readonly bool[] inside;
        private readonly int insideCount;
        private int coveredCount;

        public int Width { get; }
        public int Height { get; }

        /// <summary>0..1 share of the bread that is covered.</summary>
        public float Coverage => insideCount == 0 ? 0f : coveredCount / (float)insideCount;

        /// <param name="isInside">Receives the cell centre as 0..1 coordinates.</param>
        public SpreadMask(int width, int height, Func<Vector2, bool> isInside)
        {
            Width = width;
            Height = height;
            amounts = new float[width * height];
            inside = new bool[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool value = isInside(new Vector2((x + 0.5f) / width, (y + 0.5f) / height));
                    inside[y * width + x] = value;
                    if (value) insideCount++;
                }
            }
        }

        public float GetAmount(int x, int y) => amounts[y * Width + x];

        /// <summary>Average thickness of the covered part. One pass of the knife is about 1.</summary>
        public float GetThickness()
        {
            if (coveredCount == 0) return 0f;
            float sum = 0f;
            foreach (float amount in amounts) if (amount >= CoveredThreshold) sum += amount;
            return sum / coveredCount;
        }

        /// <summary>Spreads along a line, in cells. Returns the changed area.</summary>
        public RectInt Stroke(Vector2 from, Vector2 to, float radius)
        {
            int stamps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / (radius * StampSpacing)));
            for (int i = 1; i <= stamps; i++) Stamp(Vector2.Lerp(from, to, i / (float)stamps), radius);

            Vector2 min = Vector2.Min(from, to) - Vector2.one * (radius + 1f);
            Vector2 max = Vector2.Max(from, to) + Vector2.one * (radius + 1f);
            var area = new RectInt();
            area.SetMinMax(
                new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(min.x), 0, Width), Mathf.Clamp(Mathf.FloorToInt(min.y), 0, Height)),
                new Vector2Int(Mathf.Clamp(Mathf.CeilToInt(max.x), 0, Width), Mathf.Clamp(Mathf.CeilToInt(max.y), 0, Height)));
            return area;
        }

        /// <summary>Thins everything out, e.g. when a portion is taken away.</summary>
        public void Scale(float factor)
        {
            coveredCount = 0;
            for (int i = 0; i < amounts.Length; i++)
            {
                amounts[i] *= factor;
                if (amounts[i] >= CoveredThreshold) coveredCount++;
            }
        }

        /// <summary>
        /// 1 when every region of the bread is covered to the same degree, towards 0 when everything lies
        /// in one corner. Says nothing about how much there is.
        /// </summary>
        public float GetDistribution()
        {
            const int columns = 4;
            const int rows = 2;
            if (coveredCount == 0) return 0f;

            var covered = new int[columns * rows];
            var total = new int[columns * rows];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int index = y * Width + x;
                    if (!inside[index]) continue;
                    int region = y * rows / Height * columns + x * columns / Width;
                    total[region]++;
                    if (amounts[index] >= CoveredThreshold) covered[region]++;
                }
            }

            float sum = 0f;
            float squares = 0f;
            int regions = 0;
            for (int i = 0; i < total.Length; i++)
            {
                if (total[i] == 0) continue;
                float share = covered[i] / (float)total[i];
                sum += share;
                squares += share * share;
                regions++;
            }
            float mean = sum / regions;
            float deviation = Mathf.Sqrt(Mathf.Max(0f, squares / regions - mean * mean));
            return Mathf.Clamp01(1f - deviation / mean);
        }

        /// <summary>1 when the covered part is equally thick everywhere, towards 0 when it is lumpy.</summary>
        public float GetConsistency()
        {
            if (coveredCount == 0) return 0f;

            float sum = 0f;
            float squares = 0f;
            foreach (float amount in amounts)
            {
                if (amount < CoveredThreshold) continue;
                sum += amount;
                squares += amount * amount;
            }
            float mean = sum / coveredCount;
            float deviation = Mathf.Sqrt(Mathf.Max(0f, squares / coveredCount - mean * mean));
            return Mathf.Clamp01(1f - deviation / mean);
        }

        private void Stamp(Vector2 center, float radius)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - radius));
            int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(center.x + radius));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - radius));
            int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(center.y + radius));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int index = y * Width + x;
                    if (!inside[index]) continue;

                    float dx = (x + 0.5f - center.x) / radius;
                    float dy = (y + 0.5f - center.y) / radius;
                    float falloff = 1f - (dx * dx + dy * dy);
                    if (falloff <= 0f) continue;

                    float before = amounts[index];
                    float after = Mathf.Min(MaxAmount, before + StampAmount * falloff);
                    amounts[index] = after;
                    if (before < CoveredThreshold && after >= CoveredThreshold) coveredCount++;
                }
            }
        }
    }
}
