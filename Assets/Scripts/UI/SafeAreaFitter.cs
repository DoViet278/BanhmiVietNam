using UnityEngine;
using UnityEngine.EventSystems;

namespace BanhMi
{
    /// <summary>
    /// Keeps this full-screen RectTransform inside the device safe area (notches, home indicator).
    /// Must be a direct child of the Canvas.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : UIBehaviour
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            ApplyDeviceSafeArea();
        }

        // Called when the canvas is resized, e.g. on fold/unfold or split screen; no polling needed.
        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (isActiveAndEnabled) ApplyDeviceSafeArea();
        }

        public void Apply(Rect safeArea, Vector2 screenSize)
        {
            if (screenSize.x <= 0f || screenSize.y <= 0f) return;

            var rect = (RectTransform)transform;
            Vector2 min = safeArea.min / screenSize;
            Vector2 max = safeArea.max / screenSize;
            // Skipping identical values also stops this from re-triggering itself.
            if (rect.anchorMin == min && rect.anchorMax == max) return;

            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void ApplyDeviceSafeArea() => Apply(Screen.safeArea, new Vector2(Screen.width, Screen.height));
    }
}
