using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Opens the mission screen and shows how many rewards are waiting there.</summary>
    public class MissionButtonUI : MonoBehaviour
    {
        [SerializeField] private DailyMissionManager missions;
        [SerializeField] private DailyMissionsUI screen;
        [SerializeField] private Button button;
        [SerializeField] private GameObject badge;
        [SerializeField] private TMP_Text countText;

        private void OnEnable()
        {
            button.onClick.AddListener(screen.Open);
            missions.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            button.onClick.RemoveListener(screen.Open);
            missions.Changed -= Refresh;
        }

        private void Refresh()
        {
            int count = missions.ClaimableCount;
            badge.SetActive(count > 0);
            countText.text = count.ToString();
        }
    }
}
