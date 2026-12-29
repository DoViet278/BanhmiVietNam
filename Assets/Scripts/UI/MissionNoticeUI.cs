using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// A small sign that drops from the top edge when a mission is completed. It never blocks a touch. It only
    /// follows the event, which loading does not raise, so old news is not repeated.
    /// </summary>
    public class MissionNoticeUI : MonoBehaviour
    {
        [SerializeField] private DailyMissionManager missions;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform panel;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField, Min(0.1f)] private float visibleDuration = 2f;

        private readonly Queue<DailyMissionData> waiting = new Queue<DailyMissionData>();
        private Vector2 home;
        private Coroutine routine;

        private void Awake()
        {
            home = panel.anchoredPosition;
            group.alpha = 0f;
        }

        private void OnEnable()
        {
            missions.MissionCompleted += HandleMissionCompleted;
            missions.MissionSetChanged += Clear;
        }

        private void OnDisable()
        {
            missions.MissionCompleted -= HandleMissionCompleted;
            missions.MissionSetChanged -= Clear;
            Clear();
        }

        private void HandleMissionCompleted(DailyMissionRuntimeData mission)
        {
            waiting.Enqueue(missions.GetData(mission));
            routine ??= StartCoroutine(ShowRoutine());
        }

        private void Clear()
        {
            waiting.Clear();
            if (routine != null) StopCoroutine(routine);
            routine = null;
            group.alpha = 0f;
        }

        private IEnumerator ShowRoutine()
        {
            while (waiting.Count > 0)
            {
                DailyMissionData mission = waiting.Dequeue();
                iconImage.sprite = mission.Icon;
                iconImage.enabled = mission.Icon != null;
                nameText.text = mission.DisplayName;
                Vector2 hidden = home + Vector2.up * 220f;
                yield return UITween.Run(0.35f, t =>
                {
                    group.alpha = t;
                    panel.anchoredPosition = Vector2.LerpUnclamped(hidden, home, UITween.EaseOutBack(t));
                });
                yield return new WaitForSeconds(visibleDuration);
                yield return UITween.Run(0.25f, t =>
                {
                    group.alpha = 1f - t;
                    panel.anchoredPosition = Vector2.Lerp(home, hidden, UITween.EaseIn(t));
                });
            }
            routine = null;
        }
    }
}
