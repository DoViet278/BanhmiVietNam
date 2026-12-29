using UnityEngine;

namespace BanhMi
{
    /// <summary>What counts as a clean cut. Lengths are in board units; a whole cucumber is about 580 long.</summary>
    [CreateAssetMenu(fileName = "CuttingSettings", menuName = "Banh Mi/Cutting Settings")]
    public class CuttingSettings : ScriptableObject
    {
        [SerializeField, Min(1f)] private float idealThickness = 40f;
        [SerializeField, Min(1f)] private float minThickness = 14f;
        [SerializeField, Min(1f)] private float maxThickness = 85f;
        [SerializeField, Min(1f), Tooltip("How far a swipe may drift sideways while crossing.")]
        private float maxSlant = 70f;
        [SerializeField, Min(0f), Tooltip("The end piece that is thrown away.")]
        private float leftover = 90f;

        [Header("How a slice is judged, as a share of the way from ideal to the limits")]
        [SerializeField, Range(0f, 1f)] private float goodDeviation = 0.2f;
        [SerializeField, Range(0f, 1f), Tooltip("Up to here a slice is slightly off, beyond it clearly wrong.")]
        private float slightDeviation = 0.55f;

        public float IdealThickness => idealThickness;
        public float MinThickness => minThickness;
        public float MaxThickness => maxThickness;
        public float MaxSlant => maxSlant;
        public float Leftover => leftover;

        public CutQuality GetQuality(float thickness)
        {
            bool thin = thickness < idealThickness;
            float range = thin ? idealThickness - minThickness : maxThickness - idealThickness;
            float error = Mathf.Abs(thickness - idealThickness) / Mathf.Max(1f, range);
            if (error <= goodDeviation) return CutQuality.Good;
            if (error <= slightDeviation) return thin ? CutQuality.TooThin : CutQuality.TooThick;
            return thin ? CutQuality.MuchTooThin : CutQuality.MuchTooThick;
        }
    }
}
