using TMPro;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Points of one customer and how far the next level is.</summary>
    public class RelationshipBarUI : MonoBehaviour
    {
        [SerializeField] private RectTransform bar;
        [SerializeField] private TMP_Text pointsText;

        public void Show(RegularCustomerConfig config, int points)
        {
            int level = config.GetLevelFor(points);
            RelationshipLevelData next = config.GetLevel(level + 1);
            int start = config.GetLevel(level).requiredPoints;
            float share = next != null ? Mathf.InverseLerp(start, next.requiredPoints, points) : 1f;
            pointsText.text = next != null ? $"{points}/{next.requiredPoints}" : $"{points} điểm, thân nhất rồi!";
            bar.anchorMax = new Vector2(share, 1f);
            // The rounded picture cannot be drawn narrower than its corners.
            bar.gameObject.SetActive(share > 0.06f);
        }
    }
}
