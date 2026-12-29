using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// Shows the sandwich exactly as the player made it, by copying its pictures. The spread textures
    /// are shared with the board, so clear the preview before the next sandwich begins.
    /// </summary>
    public class SandwichPreviewUI : MonoBehaviour
    {
        [SerializeField] private RectTransform container;

        public void Show(SandwichView view)
        {
            Clear();
            foreach (RectTransform part in view.OpenParts)
            {
                // The serving animation squeezed the open part; show it in its original shape.
                Copy(part, container).localScale = Vector3.one;
            }
        }

        public void Clear()
        {
            for (int i = container.childCount - 1; i >= 0; i--) Destroy(container.GetChild(i).gameObject);
        }

        private static RectTransform Copy(RectTransform source, RectTransform parent)
        {
            var copy = (RectTransform)new GameObject("Preview_" + source.name, typeof(RectTransform)).transform;
            copy.SetParent(parent, false);
            copy.anchorMin = source.anchorMin;
            copy.anchorMax = source.anchorMax;
            copy.pivot = source.pivot;
            copy.sizeDelta = source.sizeDelta;
            copy.anchoredPosition = source.anchoredPosition;
            copy.localRotation = source.localRotation;
            copy.localScale = source.localScale;

            if (source.TryGetComponent(out Image image) && image.enabled)
            {
                var target = copy.gameObject.AddComponent<Image>();
                target.sprite = image.sprite;
                target.color = image.color;
                target.raycastTarget = false;
            }
            else if (source.TryGetComponent(out RawImage raw) && raw.enabled)
            {
                var target = copy.gameObject.AddComponent<RawImage>();
                target.texture = raw.texture;
                target.color = raw.color;
                target.raycastTarget = false;
            }
            foreach (Transform child in source)
            {
                if (child.gameObject.activeSelf && child is RectTransform rect) Copy(rect, copy);
            }
            return copy;
        }
    }
}
