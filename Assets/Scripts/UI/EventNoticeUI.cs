using UnityEngine;

namespace BanhMi
{
    /// <summary>Announces a reached event goal. It only follows events, so nothing is repeated after loading.</summary>
    public class EventNoticeUI : MonoBehaviour
    {
        [SerializeField] private DailyEventManager events;
        [SerializeField] private NoticeBannerUI banner;

        private void OnEnable() => events.EventRewardGranted += HandleRewardGranted;

        private void OnDisable() => events.EventRewardGranted -= HandleRewardGranted;

        private void HandleRewardGranted(DailyEventData data, DailyEventRuntimeData item) =>
            banner.Show(data.Icon, $"{data.DisplayName}: xong mục tiêu!", "Nhận " + MissionFormat.Reward(data.Reward), GameSound.MissionDone);
    }
}
