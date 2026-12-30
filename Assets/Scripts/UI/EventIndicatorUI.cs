using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>A line in the kitchen with the event of the day. Hidden until there is anything to tell. Tap for details.</summary>
    public class EventIndicatorUI : MonoBehaviour
    {
        [SerializeField] private DailyEventManager events;
        [SerializeField] private DailyEventsUI screen;
        [SerializeField, Tooltip("Must not be the object with this script.")] private GameObject row;
        [SerializeField] private Button button;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text effectText;
        [SerializeField, Tooltip("On a day without events.")] private Sprite calmIcon;

        private void OnEnable()
        {
            button.onClick.AddListener(screen.Open);
            events.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            button.onClick.RemoveListener(screen.Open);
            events.Changed -= Refresh;
        }

        private void Refresh()
        {
            List<DailyEventRuntimeData> active = events.ActiveEvents
                .OrderByDescending(item => events.GetData(item).Priority).ToList();
            DailyEventRuntimeData next = events.ScheduledEvents.FirstOrDefault();
            row.SetActive(active.Count > 0 || next != null || events.History.Count > 0);
            if (active.Count > 0)
            {
                DailyEventData data = events.GetData(active[0]);
                iconImage.sprite = data.Icon;
                nameText.text = active.Count > 1
                    ? string.Join(" · ", active.Select(item => events.GetData(item).DisplayName))
                    : $"{data.DisplayName} · {EventFormat.Remaining(active[0], events.Data.day)}";
                effectText.text = active.Count > 1 ? $"{active.Count} sự kiện" : EventFormat.Effect(data.Effects[0]);
                return;
            }
            iconImage.sprite = calmIcon;
            nameText.text = "Hôm nay bán như thường";
            effectText.text = next != null ? $"Ngày {next.startDay}: {events.GetData(next).DisplayName}" : "Xem sự kiện đã qua";
        }
    }
}
