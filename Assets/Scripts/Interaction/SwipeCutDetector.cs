using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Recognises strokes that pass all the way across a horizontal strip, in either direction, so the
    /// player can saw back and forth without lifting. Plain C#, so it can be unit tested.
    /// </summary>
    public class SwipeCutDetector
    {
        private readonly float halfHeight;
        private Vector2? last;
        // Edge through which the blade entered: 1 top, -1 bottom, 0 not (properly) entered.
        private int entrySide;
        private float entryX;

        /// <summary>Raised with the horizontal position of the cut and how far it drifted sideways.</summary>
        public event Action<float, float> Crossed;

        /// <param name="halfHeight">Half the height of the strip, which is centred on y = 0.</param>
        public SwipeCutDetector(float halfHeight) => this.halfHeight = halfHeight;

        public void Begin(Vector2 point)
        {
            last = point;
            entrySide = 0;
        }

        public void MoveTo(Vector2 point)
        {
            if (!last.HasValue)
            {
                Begin(point);
                return;
            }

            Vector2 from = last.Value;
            last = point;
            int fromSide = GetSide(from);
            int toSide = GetSide(point);

            if (fromSide != 0 && toSide != fromSide)
            {
                entrySide = fromSide;
                entryX = XAt(from, point, fromSide * halfHeight);
            }
            if (toSide == 0 || toSide == fromSide) return;

            // The blade left the strip; it only cut if it came in on the other side.
            bool crossed = entrySide == -toSide;
            entrySide = 0;
            if (!crossed) return;

            float exitX = XAt(from, point, toSide * halfHeight);
            Crossed?.Invoke((entryX + exitX) * 0.5f, Mathf.Abs(exitX - entryX));
        }

        private int GetSide(Vector2 point) => point.y > halfHeight ? 1 : point.y < -halfHeight ? -1 : 0;

        private static float XAt(Vector2 from, Vector2 to, float y)
        {
            return Mathf.Lerp(from.x, to.x, Mathf.InverseLerp(from.y, to.y, y));
        }
    }
}
