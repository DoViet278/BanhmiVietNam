using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Shape of the open bread face: a rectangle with elliptical corners. Placement and spreading
    /// share it, so both agree on where the bread ends.
    /// </summary>
    public class BreadSurface : MonoBehaviour
    {
        [SerializeField, Tooltip("Corner radii as a fraction of the size, for the two top corners.")]
        private Vector2 topCorner = new Vector2(0.26f, 0.72f);
        [SerializeField, Tooltip("Corner radii as a fraction of the size, for the two bottom corners.")]
        private Vector2 bottomCorner = new Vector2(0.13f, 0.27f);

        public RectTransform Rect => (RectTransform)transform;

        /// <param name="local">Point in this object's local space.</param>
        /// <param name="margin">Distance to keep from the edge.</param>
        public bool Contains(Vector2 local, float margin = 0f)
        {
            Rect rect = Rect.rect;
            var normalized = new Vector2(
                (local.x - rect.xMin - margin) / (rect.width - 2f * margin),
                (local.y - rect.yMin - margin) / (rect.height - 2f * margin));
            return ContainsNormalized(normalized, topCorner, bottomCorner);
        }

        /// <param name="point">0..1 across the face, y pointing up.</param>
        public bool ContainsNormalized(Vector2 point) => ContainsNormalized(point, topCorner, bottomCorner);

        private static bool ContainsNormalized(Vector2 point, Vector2 top, Vector2 bottom)
        {
            if (point.x < 0f || point.x > 1f || point.y < 0f || point.y > 1f) return false;

            float fromSide = Mathf.Min(point.x, 1f - point.x);
            bool isTop = point.y > 0.5f;
            Vector2 radius = isTop ? top : bottom;
            float fromEnd = isTop ? 1f - point.y : point.y;
            if (fromSide >= radius.x || fromEnd >= radius.y) return true;

            float x = 1f - fromSide / radius.x;
            float y = 1f - fromEnd / radius.y;
            return x * x + y * y <= 1f;
        }
    }
}
