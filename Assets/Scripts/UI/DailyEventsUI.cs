using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>The event screen: what is going on, what comes next and what has been. Opening it changes nothing.</summary>
    public class DailyEventsUI : MonoBehaviour
    {
        private const int HistoryLines = 10;

        [SerializeField] private DailyEventManager events;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField] private TMP_Text dayText;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private EventCardListUI cards;
        [SerializeField] private GameObject emptyText;
        [SerializeField] private GameObject historyRoot;
        [SerializeField] private TMP_Text historyText;
        [SerializeField] private Button closeButton;

        private void Awake() => root.SetActive(false);

        private void OnEnable()
        {
            closeButton.onClick.AddListener(Close);
            events.Changed += Refresh;
        }

        private void OnDisable()
        {
            closeButton.onClick.RemoveListener(Close);
            events.Changed -= Refresh;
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
            List<DailyEventRuntimeData> current = events.ActiveEvents.Concat(events.ScheduledEvents).ToList();
            dayText.text = $"Ngày {events.Data.day}";
            cards.Show(current);
            emptyText.SetActive(!events.ActiveEvents.Any());

            var text = new StringBuilder();
            foreach (DailyEventRuntimeData item in events.History.Reverse().Take(HistoryLines))
            {
                if (text.Length > 0) text.Append('\n');
                text.Append($"{EventFormat.Days(item)}: {events.GetData(item).DisplayName} · {EventFormat.Status(item)}");
            }
            historyText.text = text.ToString();
            historyRoot.SetActive(text.Length > 0);
            historyText.gameObject.SetActive(text.Length > 0);
        }
    }
}
