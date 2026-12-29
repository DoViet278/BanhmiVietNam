using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// The mission screen. Opening and closing it changes nothing; all rules are in
    /// <see cref="DailyMissionManager"/>.
    /// </summary>
    public class DailyMissionsUI : MonoBehaviour
    {
        [SerializeField] private DailyMissionManager missions;
        [SerializeField] private GameProgress progress;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private ToastUI toast;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField] private TMP_Text dayText;
        [SerializeField] private RectTransform bar;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private GameObject rewardNote;
        [SerializeField] private TMP_Text rewardNoteText;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private MissionCardUI cardPrefab;
        [SerializeField] private GameObject emptyText;
        [SerializeField] private Button closeButton;

        private readonly List<MissionCardUI> cards = new List<MissionCardUI>();

        private void Awake() => root.SetActive(false);

        private void OnEnable()
        {
            closeButton.onClick.AddListener(Close);
            missions.Changed += Refresh;
        }

        private void OnDisable()
        {
            closeButton.onClick.RemoveListener(Close);
            missions.Changed -= Refresh;
        }

        private void OnDestroy()
        {
            foreach (MissionCardUI card in cards) if (card != null) card.ClaimRequested -= HandleClaimRequested;
        }

        public void Open()
        {
            interaction.SetPaused(this, true);
            root.SetActive(true);
            Refresh();
            scroll.StopMovement();
            scroll.content.anchoredPosition = Vector2.zero;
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

            List<DailyMissionRuntimeData> today = missions.TodaysMissions.ToList();
            int completed = today.Count(item => item.isCompleted);
            dayText.text = $"Ngày {progress.CurrentDay}";
            summaryText.text = $"Đã xong {completed}/{today.Count} nhiệm vụ";
            float share = today.Count > 0 ? completed / (float)today.Count : 0f;
            bar.anchorMax = new Vector2(share, 1f);
            bar.gameObject.SetActive(share > 0f);
            int waiting = missions.ClaimableCount;
            rewardNote.SetActive(waiting > 0);
            rewardNoteText.text = $"{waiting} phần thưởng đang chờ bạn nhận";
            emptyText.SetActive(missions.Missions.Count == 0);

            for (int i = cards.Count; i < missions.Missions.Count; i++)
            {
                MissionCardUI card = Instantiate(cardPrefab, scroll.content);
                card.ClaimRequested += HandleClaimRequested;
                cards.Add(card);
            }
            for (int i = 0; i < cards.Count; i++)
            {
                bool used = i < missions.Missions.Count;
                cards[i].gameObject.SetActive(used);
                if (!used) continue;
                DailyMissionRuntimeData mission = missions.Missions[i];
                cards[i].Show(missions.GetData(mission), mission, today.Contains(mission));
            }
        }

        private void HandleClaimRequested(DailyMissionRuntimeData mission)
        {
            // Refused for a second tap, so the message only appears for a paid reward.
            if (!missions.TryClaim(mission)) return;
            interaction.PlaySound(CookingSound.OrderScored);
            toast.ShowSuccess($"Đã nhận {MissionFormat.Reward(missions.GetData(mission).Reward)}!");
        }
    }
}
