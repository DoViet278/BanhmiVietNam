using UnityEngine;

namespace BanhMi
{
    /// <summary>Turns what happens in the business into sounds. Windows and hand movements play their own.</summary>
    public class GameSoundTriggers : MonoBehaviour
    {
        [SerializeField] private GameSoundPlayer sounds;
        [SerializeField] private GameManager game;
        [SerializeField] private OrderManager orders;
        [SerializeField] private IngredientShopManager shop;
        [SerializeField, Min(0f), Tooltip("The customer reacts just after the coins.")] private float reactionDelay = 0.3f;

        private int openedFrame = -1;

        private void OnEnable()
        {
            game.PhaseChanged += HandlePhaseChanged;
            game.DayEnded += HandleDayEnded;
            orders.OrderStarted += HandleOrderStarted;
            orders.OrderCompleted += HandleOrderCompleted;
            shop.Purchased += HandlePurchased;
        }

        private void OnDisable()
        {
            game.PhaseChanged -= HandlePhaseChanged;
            game.DayEnded -= HandleDayEnded;
            orders.OrderStarted -= HandleOrderStarted;
            orders.OrderCompleted -= HandleOrderCompleted;
            shop.Purchased -= HandlePurchased;
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase != GamePhase.Open) return;
            openedFrame = Time.frameCount;
            sounds.Play(GameSound.DayOpen);
        }

        private void HandleDayEnded(DailyReport report) => sounds.Play(GameSound.DayEnd);

        // The first customer walks in while the stall is being opened, and one melody is enough.
        private void HandleOrderStarted(OrderData order)
        {
            if (Time.frameCount != openedFrame) sounds.Play(GameSound.CustomerArrive);
        }

        private void HandleOrderCompleted(OrderData order, QualityEvaluationResult result)
        {
            if (result.reward.Total > 0) sounds.Play(GameSound.Coins);
            if (result.mood == CustomerMood.Happy) sounds.Play(GameSound.CustomerHappy, reactionDelay);
            else if (result.mood == CustomerMood.Unhappy) sounds.Play(GameSound.CustomerSad, reactionDelay);
        }

        private void HandlePurchased(int total) => sounds.Play(GameSound.Purchase);
    }
}
