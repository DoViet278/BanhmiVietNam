using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>One mission on the mission screen.</summary>
    public class MissionCardUI : MonoBehaviour
    {
        private static readonly Color InProgressColor = new Color32(0xB9, 0x5A, 0x17, 0xFF);
        private static readonly Color CompletedColor = new Color32(0x3E, 0x8E, 0x41, 0xFF);
        private static readonly Color ClaimedColor = new Color32(0x8A, 0x6A, 0x55, 0xFF);

        [SerializeField] private Image background;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private Image difficultyBackground;
        [SerializeField] private TMP_Text difficultyText;
        [SerializeField] private RectTransform bar;
        [SerializeField] private Image barImage;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private GameObject completedMark;
        [SerializeField] private MissionRewardUI reward;
        [SerializeField] private Image rewardBackground;
        [SerializeField] private Button claimButton;
        [SerializeField] private TMP_Text claimLabel;

        [Header("Colours")]
        [SerializeField, Tooltip("Easy, medium, hard.")] private Color[] difficultyColors =
        {
            new Color32(0x3E, 0x8E, 0x41, 0xFF), new Color32(0xE8, 0x75, 0x2A, 0xFF), new Color32(0xD6, 0x45, 0x3D, 0xFF)
        };
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color completedColor = new Color32(0xE6, 0xF5, 0xD8, 0xFF);
        [SerializeField] private Color claimedColor = new Color32(0xEE, 0xE4, 0xD2, 0xFF);
        [SerializeField] private Color normalRewardColor = new Color32(0xFA, 0xE6, 0xD2, 0xFF);
        [SerializeField] private Color highlightedRewardColor = new Color32(0xFF, 0xE0, 0x7A, 0xFF);

        private DailyMissionRuntimeData mission;

        public event Action<DailyMissionRuntimeData> ClaimRequested;

        private void Awake() => claimButton.onClick.AddListener(HandleClaim);

        private void OnDestroy() => claimButton.onClick.RemoveListener(HandleClaim);

        public void Show(DailyMissionData data, DailyMissionRuntimeData runtime, bool isFromToday)
        {
            mission = runtime;
            name = $"Mission_{runtime.assignedDay}_{runtime.missionId}";
            iconImage.sprite = data.Icon;
            iconImage.enabled = data.Icon != null;
            nameText.text = data.DisplayName;
            descriptionText.text = data.Description;
            difficultyText.text = MissionFormat.Difficulty(data.Difficulty);
            difficultyBackground.color = difficultyColors[Mathf.Clamp((int)data.Difficulty, 0, difficultyColors.Length - 1)];
            reward.Show(data.Reward);

            bar.anchorMax = new Vector2(runtime.Progress, 1f);
            // The rounded picture cannot be drawn narrower than its corners.
            bar.gameObject.SetActive(runtime.Progress > 0.05f);
            barImage.color = runtime.isCompleted ? new Color32(0x8F, 0xCB, 0x6B, 0xFF) : new Color32(0xFF, 0xB8, 0x1C, 0xFF);
            progressText.text = MissionFormat.Progress(data, runtime);

            if (runtime.isRewardClaimed) ShowStatus("Đã nhận thưởng", ClaimedColor, claimedColor);
            else if (runtime.isCompleted)
            {
                ShowStatus(isFromToday ? "Hoàn thành!" : $"Xong từ ngày {runtime.assignedDay}", CompletedColor, completedColor);
            }
            else ShowStatus("Đang làm", InProgressColor, normalColor);
            completedMark.SetActive(runtime.isCompleted);
            rewardBackground.color = runtime.CanClaim ? highlightedRewardColor : normalRewardColor;
            claimButton.interactable = runtime.CanClaim;
            claimLabel.text = runtime.isRewardClaimed ? "Đã nhận" : "Nhận";
        }

        private void ShowStatus(string text, Color color, Color card)
        {
            statusText.text = text;
            statusText.color = color;
            background.color = card;
        }

        private void HandleClaim()
        {
            if (mission != null) ClaimRequested?.Invoke(mission);
        }
    }
}
