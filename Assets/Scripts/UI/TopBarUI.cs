using TMPro;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Displays money, current day and customers served today.</summary>
    public class TopBarUI : MonoBehaviour
    {
        [SerializeField] private MoneyManager money;
        [SerializeField] private GameProgress progress;
        [SerializeField] private ShopUpgradeManager upgrades;
        [SerializeField] private GameManager game;
        [SerializeField] private TMP_Text moneyText;
        [SerializeField] private TMP_Text dayText;
        [SerializeField] private TMP_Text servedText;

        private int shownServed;

        private void OnEnable()
        {
            money.BalanceChanged += HandleBalanceChanged;
            progress.ProgressChanged += HandleProgressChanged;
            upgrades.Changed += HandleProgressChanged;
            game.PhaseChanged += HandlePhaseChanged;
            HandleBalanceChanged(money.Balance);
            HandleProgressChanged();
        }

        private void OnDisable()
        {
            money.BalanceChanged -= HandleBalanceChanged;
            progress.ProgressChanged -= HandleProgressChanged;
            upgrades.Changed -= HandleProgressChanged;
            game.PhaseChanged -= HandlePhaseChanged;
        }

        // By then it is certain how many customers the events of the day bring.
        private void HandlePhaseChanged(GamePhase phase) => HandleProgressChanged();

        private void HandleBalanceChanged(int balance)
        {
            moneyText.text = MoneyFormat.Vnd(balance);
            StartCoroutine(UITween.Punch(moneyText.transform));
        }

        private void HandleProgressChanged()
        {
            dayText.text = $"Ngày {progress.CurrentDay}";
            servedText.text = $"{progress.CustomersServed}/{game.CustomersPerDay}";
            if (progress.CustomersServed > shownServed) StartCoroutine(UITween.Punch(servedText.transform, 0.3f));
            shownServed = progress.CustomersServed;
        }
    }
}
