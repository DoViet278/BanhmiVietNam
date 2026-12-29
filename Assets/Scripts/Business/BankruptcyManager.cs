using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Steps in when the player can neither sell nor buy anything: first a friend helps out, after
    /// that the business is over.
    /// </summary>
    public class BankruptcyManager : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private IngredientShopManager shop;
        [SerializeField] private DailyReportManager accounts;
        [SerializeField] private BusinessSettings settings;
        [SerializeField] private StoryData story;
        [SerializeField] private DialogueUI dialogue;
        [SerializeField] private ConfirmDialogUI confirm;

        public int RescuesUsed { get; private set; }

        private void OnEnable()
        {
            game.PhaseChanged += HandlePhaseChanged;
            game.NewGameStarted += HandleNewGameStarted;
            shop.Purchased += HandlePurchased;
        }

        private void OnDisable()
        {
            game.PhaseChanged -= HandlePhaseChanged;
            game.NewGameStarted -= HandleNewGameStarted;
            shop.Purchased -= HandlePurchased;
        }

        public void Restore(int rescuesUsed) => RescuesUsed = Mathf.Max(0, rescuesUsed);

        private void HandleNewGameStarted()
        {
            StopAllCoroutines();
            RescuesUsed = 0;
        }

        private void HandlePhaseChanged(GamePhase phase) => Check();

        private void HandlePurchased(int amount) => Check();

        private void Check()
        {
            // During the day the last customer may still pay; the next morning decides.
            if (game.Phase != GamePhase.Preparing || shop.CanContinue()) return;

            if (RescuesUsed < settings.RescueLimit)
            {
                RescuesUsed++;
                accounts.ReceiveGift(settings.RescueMoney);
                StartCoroutine(dialogue.Play(story.rescue, settings.RescueMoney));
            }
            else
            {
                confirm.Show("Phá sản rồi", "Hết nguyên liệu và cũng hết tiền. Ông chủ nào cũng từng thất bại một lần. Làm lại nhé!",
                    "Làm lại", game.StartNewGame, false);
            }
        }
    }
}
