using UnityEngine;

namespace BanhMi
{
    /// <summary>Oven timing and bread colours.</summary>
    [CreateAssetMenu(fileName = "ToastSettings", menuName = "Banh Mi/Toast Settings")]
    public class ToastSettings : ScriptableObject
    {
        [Header("Seconds in the oven")]
        [SerializeField, Min(0.1f)] private float toastedAfter = 4f;
        [SerializeField, Min(0.2f)] private float burntAfter = 8f;
        [SerializeField, Min(0.3f), Tooltip("Heating stops here; also the end of the progress bar.")]
        private float maximum = 10f;

        [Header("How the result is judged")]
        [SerializeField, Range(0f, 1f), Tooltip("From this share of the toasting time the bread is only slightly pale.")]
        private float slightlyUnderShare = 0.7f;
        [SerializeField, Range(0f, 1f), Tooltip("Share of the golden window that is perfect. After it the bread darkens visibly.")]
        private float perfectShare = 0.6f;

        [Header("Crust")]
        [SerializeField] private Color rawCrust = Color.white;
        [SerializeField] private Color toastedCrust = new Color32(0xF2, 0xB0, 0x5C, 0xFF);
        [SerializeField] private Color burntCrust = new Color32(0x5E, 0x42, 0x34, 0xFF);

        [Header("Inside")]
        [SerializeField] private Color rawCrumb = Color.white;
        [SerializeField] private Color toastedCrumb = new Color32(0xFF, 0xE9, 0xB4, 0xFF);
        [SerializeField] private Color burntCrumb = new Color32(0x9A, 0x78, 0x58, 0xFF);

        public float ToastedAfter => toastedAfter;
        public float BurntAfter => burntAfter;
        public float Maximum => maximum;
        // Golden for most of the toasted window, then darkens quickly as a warning.
        private float DarkenFrom => Mathf.Lerp(toastedAfter, burntAfter, perfectShare);

        public BreadState GetState(float seconds, bool inOven)
        {
            if (seconds >= burntAfter) return BreadState.Burnt;
            if (seconds >= toastedAfter) return BreadState.Toasted;
            return inOven ? BreadState.Toasting : BreadState.Raw;
        }

        public Color GetCrustColor(float seconds) => Blend(seconds, rawCrust, toastedCrust, burntCrust);

        public Color GetCrumbColor(float seconds) => Blend(seconds, rawCrumb, toastedCrumb, burntCrumb);

        public ToastQuality GetQuality(float seconds)
        {
            if (seconds <= 0f) return ToastQuality.Raw;
            if (seconds >= burntAfter) return ToastQuality.Burnt;
            if (seconds > DarkenFrom) return ToastQuality.SlightlyOver;
            if (seconds >= toastedAfter) return ToastQuality.Perfect;
            return seconds >= toastedAfter * slightlyUnderShare ? ToastQuality.SlightlyUnder : ToastQuality.ClearlyUnder;
        }

        private Color Blend(float seconds, Color raw, Color toasted, Color burnt)
        {
            if (seconds <= toastedAfter) return Color.Lerp(raw, toasted, seconds / toastedAfter);
            return Color.Lerp(toasted, burnt, Mathf.InverseLerp(DarkenFrom, burntAfter, seconds));
        }
    }
}
