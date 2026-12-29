using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Settings popup: close the stall for today, or start all over.</summary>
    public class SettingsPanelUI : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private OrderManager orders;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private ConfirmDialogUI confirm;
        [SerializeField] private Button openButton;
        [SerializeField] private GameObject popup;
        [SerializeField] private RectTransform window;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button closeStallButton;
        [SerializeField] private Button restartButton;

        private void Awake() => popup.SetActive(false);

        private void OnEnable()
        {
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            closeStallButton.onClick.AddListener(HandleCloseStall);
            restartButton.onClick.AddListener(HandleRestart);
        }

        private void OnDisable()
        {
            openButton.onClick.RemoveListener(Open);
            closeButton.onClick.RemoveListener(Close);
            closeStallButton.onClick.RemoveListener(HandleCloseStall);
            restartButton.onClick.RemoveListener(HandleRestart);
        }

        private void Open()
        {
            interaction.SetPaused(this, true);
            popup.SetActive(true);
            StartCoroutine(UITween.Pop(window, 0.8f, 0.2f));
        }

        private void Close()
        {
            popup.SetActive(false);
            interaction.SetPaused(this, false);
        }

        private void HandleCloseStall()
        {
            Close();
            string message = "Những khách còn lại sẽ ra về. Bạn sẽ xem kết quả của hôm nay.";
            int change = reputation.Config.CancelledChange;
            if (orders.CurrentOrder != null && change < 0) message += $"\n\nKhách đang chờ sẽ không vui: {change} danh tiếng.";
            confirm.Show("Đóng quầy?", message, "Đóng quầy", game.CloseEarly);
        }

        private void HandleRestart()
        {
            Close();
            confirm.Show("Chơi lại từ đầu?", "Bạn sẽ mất hết tiền, nguyên liệu và tiến trình.", "Chơi lại", game.StartNewGame);
        }
    }
}
