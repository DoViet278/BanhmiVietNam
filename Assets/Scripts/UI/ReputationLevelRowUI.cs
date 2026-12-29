using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>One level in the reputation details: reached, current or still locked.</summary>
    public class ReputationLevelRowUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image background;
        [SerializeField] private Image badge;
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text pointsText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject checkIcon;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color currentColor = new Color32(0xFF, 0xE3, 0xA6, 0xFF);
        [SerializeField] private Color reachedBadge = new Color32(0xE8, 0x75, 0x2A, 0xFF);
        [SerializeField] private Color lockedBadge = new Color32(0x9A, 0x8C, 0x82, 0xFF);

        /// <param name="next">The level above, or null for the highest one.</param>
        public void Show(int number, ReputationLevelData level, ReputationLevelData next, bool current, bool reached, bool claimed)
        {
            numberText.text = number.ToString();
            nameText.text = level.displayName;
            pointsText.text = next != null ? $"{level.requiredPoints}–{next.requiredPoints - 1} điểm" : $"Từ {level.requiredPoints} điểm";
            string attraction = ReputationFormat.Attraction(level);
            descriptionText.text = attraction.Length > 0 ? $"{level.description} {attraction}." : level.description;

            string rewards = ReputationFormat.Rewards(level, ", ");
            rewardText.text = rewards.Length == 0 ? "Cấp khởi đầu" : (claimed ? "Đã mở: " : "Phần thưởng: ") + rewards;
            background.color = current ? currentColor : normalColor;
            badge.color = reached ? reachedBadge : lockedBadge;
            lockIcon.SetActive(!claimed);
            checkIcon.SetActive(claimed);
            group.alpha = reached ? 1f : 0.9f;
        }
    }
}
