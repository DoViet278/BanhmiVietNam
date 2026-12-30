using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Everything about one event. Used by the announcement and by the event screen.</summary>
    public class EventCardUI : MonoBehaviour
    {
        [SerializeField] private Image pictureImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text effectsText;
        [SerializeField] private GameObject objectiveRoot;
        [SerializeField] private RectTransform bar;
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private LayoutElement layout;
        [SerializeField, Tooltip("Height that is only needed with a goal.")] private float objectiveHeight = 64f;

        private float fullHeight;

        public DailyEventRuntimeData Item { get; private set; }

        public void Show(DailyEventData data, DailyEventRuntimeData item, int day)
        {
            Item = item;
            pictureImage.sprite = data.Illustration;
            pictureImage.enabled = data.Illustration != null;
            nameText.text = data.DisplayName;
            timeText.text = EventFormat.Time(item, day);
            statusText.text = EventFormat.Status(item);
            descriptionText.text = data.Description;
            effectsText.text = EventFormat.Effects(data);

            if (fullHeight <= 0f) fullHeight = layout.preferredHeight;
            float height = item.HasObjective ? fullHeight : fullHeight - objectiveHeight;
            layout.minHeight = height;
            layout.preferredHeight = height;
            objectiveRoot.SetActive(item.HasObjective);
            if (!item.HasObjective) return;
            bar.anchorMax = new Vector2(item.objective.Share, 1f);
            bar.gameObject.SetActive(item.objective.current > 0);
            objectiveText.text = EventFormat.Objective(data, item);
        }
    }
}
