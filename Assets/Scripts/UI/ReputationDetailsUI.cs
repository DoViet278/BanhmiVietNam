using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Everything about the reputation: where the stall stands and what each level brings.</summary>
    public class ReputationDetailsUI : MonoBehaviour
    {
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private ReputationRewardManager rewards;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text pointsText;
        [SerializeField] private RectTransform bar;
        [SerializeField] private TMP_Text percentText;
        [SerializeField] private TMP_Text nextText;
        [SerializeField] private ReputationLevelRowUI[] rows;
        [SerializeField] private Button closeButton;

        private void Awake() => root.SetActive(false);

        private void OnEnable()
        {
            closeButton.onClick.AddListener(Close);
            reputation.Changed += Refresh;
        }

        private void OnDisable()
        {
            closeButton.onClick.RemoveListener(Close);
            reputation.Changed -= Refresh;
        }

        public void Open()
        {
            interaction.SetPaused(this, true);
            root.SetActive(true);
            Refresh();
            StartCoroutine(UITween.Pop(window, 0.85f, 0.2f));
        }

        private void Close()
        {
            root.SetActive(false);
            interaction.SetPaused(this, false);
        }

        private void Refresh()
        {
            if (!root.activeSelf) return;

            ReputationConfig config = reputation.Config;
            ReputationLevelData level = reputation.LevelData;
            ReputationLevelData next = reputation.NextLevelData;
            float progress = reputation.LevelProgress;
            levelText.text = level != null ? $"Cấp {reputation.Level}: {level.displayName}" : string.Empty;
            pointsText.text = ReputationFormat.Progress(reputation.Points, next);
            percentText.text = next != null ? $"{Mathf.FloorToInt(progress * 100f)}%" : "Tối đa";
            nextText.text = next != null
                ? $"Còn {next.requiredPoints - reputation.Points} điểm nữa để thành {next.displayName}"
                : "Quán đã đạt cấp cao nhất!";
            bar.anchorMax = new Vector2(progress, 1f);
            bar.gameObject.SetActive(progress > 0.03f);

            for (int i = 0; i < rows.Length; i++)
            {
                int number = i + 1;
                ReputationLevelData data = config.GetLevel(number);
                rows[i].gameObject.SetActive(data != null);
                if (data == null) continue;
                rows[i].Show(number, data, config.GetLevel(number + 1), number == reputation.Level,
                    number <= reputation.HighestLevel, rewards.IsClaimed(number));
            }
        }
    }
}
