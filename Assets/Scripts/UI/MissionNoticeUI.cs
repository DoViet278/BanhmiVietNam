using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Announces completed missions. It only follows the event, which loading does not raise, so old news is
    /// not repeated.
    /// </summary>
    public class MissionNoticeUI : MonoBehaviour
    {
        [SerializeField] private DailyMissionManager missions;
        [SerializeField] private NoticeBannerUI banner;

        private void OnEnable()
        {
            missions.MissionCompleted += HandleMissionCompleted;
            missions.MissionSetChanged += banner.Clear;
        }

        private void OnDisable()
        {
            missions.MissionCompleted -= HandleMissionCompleted;
            missions.MissionSetChanged -= banner.Clear;
        }

        private void HandleMissionCompleted(DailyMissionRuntimeData mission)
        {
            DailyMissionData data = missions.GetData(mission);
            banner.Show(data.Icon, "Xong nhiệm vụ, nhận thưởng thôi!", data.DisplayName, GameSound.MissionDone);
        }
    }
}
