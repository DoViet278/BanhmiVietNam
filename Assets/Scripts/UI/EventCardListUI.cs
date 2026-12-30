using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Shows any number of events with reused cards.</summary>
    public class EventCardListUI : MonoBehaviour
    {
        [SerializeField] private DailyEventManager events;
        [SerializeField] private EventCardUI cardPrefab;

        private readonly List<EventCardUI> cards = new List<EventCardUI>();

        public void Show(IReadOnlyList<DailyEventRuntimeData> items)
        {
            for (int i = cards.Count; i < items.Count; i++)
            {
                EventCardUI card = Instantiate(cardPrefab, transform);
                // Texts such as the history stay below the cards.
                card.transform.SetSiblingIndex(i);
                cards.Add(card);
            }
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].gameObject.SetActive(i < items.Count);
                if (i < items.Count) cards[i].Show(events.GetData(items[i]), items[i], events.Data.day);
            }
        }
    }
}
