using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Rings a control and points a hand at it. Optionally darkens and blocks everything else, so the
    /// player can only use the marked control.
    /// </summary>
    public class TutorialHighlightUI : MonoBehaviour
    {
        private static readonly Vector3[] Corners = new Vector3[4];

        [SerializeField] private RectTransform root;
        [SerializeField] private RectTransform ring;
        [SerializeField] private RectTransform hand;
        [SerializeField, Tooltip("Left, right, bottom and top of the target.")]
        private RectTransform[] blockers;
        [SerializeField] private float padding = 14f;

        public RectTransform Target { get; private set; }

        private void Awake() => Hide();

        public void Show(RectTransform target, bool blockRest)
        {
            if (target == null)
            {
                Hide();
                return;
            }
            Target = target;
            root.gameObject.SetActive(true);
            foreach (RectTransform blocker in blockers) blocker.gameObject.SetActive(blockRest);
            enabled = true;
            LateUpdate();
        }

        public void Hide()
        {
            Target = null;
            root.gameObject.SetActive(false);
            enabled = false;
        }

        // Only enabled while something is highlighted; layouts and scrolling may move the target.
        private void LateUpdate()
        {
            if (Target == null || !Target.gameObject.activeInHierarchy)
            {
                Hide();
                return;
            }

            Target.GetWorldCorners(Corners);
            Vector2 min = root.InverseTransformPoint(Corners[0]);
            Vector2 max = root.InverseTransformPoint(Corners[2]);
            min -= Vector2.one * padding;
            max += Vector2.one * padding;

            float pulse = Mathf.Sin(Time.unscaledTime * 5f);
            SetArea(ring, min - Vector2.one * (3f + pulse * 3f), max + Vector2.one * (3f + pulse * 3f));

            Rect screen = root.rect;
            // The hand points up from below, or down from above near the bottom edge.
            bool below = min.y - 150f > screen.yMin;
            hand.localRotation = Quaternion.Euler(0f, 0f, below ? 0f : 180f);
            float x = Mathf.Clamp((min.x + max.x) * 0.5f, screen.xMin + 70f, screen.xMax - 70f);
            hand.anchoredPosition = new Vector2(x, below ? min.y - 62f - pulse * 10f : max.y + 62f + pulse * 10f);

            SetArea(blockers[0], screen.min, new Vector2(min.x, screen.yMax));
            SetArea(blockers[1], new Vector2(max.x, screen.yMin), screen.max);
            SetArea(blockers[2], new Vector2(min.x, screen.yMin), new Vector2(max.x, min.y));
            SetArea(blockers[3], new Vector2(min.x, max.y), new Vector2(max.x, screen.yMax));
        }

        private static void SetArea(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchoredPosition = (min + max) * 0.5f;
            rect.sizeDelta = Vector2.Max(Vector2.zero, max - min);
        }
    }
}
