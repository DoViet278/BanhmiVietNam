using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// Celebrates a level that was reached for the first time. The reward is already paid at that moment;
    /// this screen waits until the result of the order was closed and only shows it.
    /// </summary>
    public class ReputationLevelUpUI : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField] private Transform star;
        [SerializeField] private Image customer;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text oldLevelText;
        [SerializeField] private TMP_Text newLevelText;
        [SerializeField] private TMP_Text pointsText;
        [SerializeField] private RectTransform bar;
        [SerializeField] private CanvasGroup rewardGroup;
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private Button continueButton;

        /// <summary>New levels that were not shown yet. Several when one order skipped a level.</summary>
        private readonly List<ReputationLevelData> reached = new List<ReputationLevelData>();
        private ReputationLevelData previous;
        private CustomerData guest;
        private bool fromReward;
        private Coroutine routine;

        /// <summary>Open, or about to open once the result is closed. Other messages should wait.</summary>
        public bool IsBusy => reached.Count > 0 || root.activeSelf;
        public event System.Action Closed;

        private void Awake() => root.SetActive(false);

        private void OnEnable()
        {
            reputation.LevelChanged += HandleLevelChanged;
            reputation.MilestoneReached += HandleMilestoneReached;
            game.ResultClosed += ShowPending;
            game.PhaseChanged += HandlePhaseChanged;
            game.NewGameStarted += Discard;
            continueButton.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            reputation.LevelChanged -= HandleLevelChanged;
            reputation.MilestoneReached -= HandleMilestoneReached;
            game.ResultClosed -= ShowPending;
            game.PhaseChanged -= HandlePhaseChanged;
            game.NewGameStarted -= Discard;
            continueButton.onClick.RemoveListener(Close);
        }

        // Raised just before the milestones of the same order.
        private void HandleLevelChanged(ReputationChange change)
        {
            fromReward = change.Order == null;
            if (reached.Count > 0) return;
            previous = reputation.Config.GetLevel(change.OldLevel);
            guest = change.Order?.Customer;
        }

        private void HandleMilestoneReached(int number, ReputationLevelData level)
        {
            reached.Add(level);
            // A customer who comes because of the new level should be the one to celebrate.
            foreach (ReputationUnlock unlock in level.unlocks) if (unlock.available && unlock.customer != null) guest = unlock.customer;
            // No result will be closed after a reward, so there is nothing to wait for except further levels.
            if (fromReward && !game.IsServing && reached.Count == 1) StartCoroutine(ShowNextFrame());
        }

        private IEnumerator ShowNextFrame()
        {
            yield return null;
            ShowPending();
        }

        // The stall can be closed before the result was shown.
        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Report) ShowPending();
        }

        private void Discard()
        {
            reached.Clear();
            if (root.activeSelf) Close();
        }

        private void Close()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            root.SetActive(false);
            interaction.SetPaused(this, false);
            Closed?.Invoke();
        }

        private void ShowPending()
        {
            if (reached.Count == 0) return;

            ReputationLevelData newest = reached[reached.Count - 1];
            var rewards = new StringBuilder();
            foreach (ReputationLevelData level in reached)
            {
                string text = ReputationFormat.Rewards(level, "\n· ");
                if (text.Length > 0) rewards.Append(rewards.Length > 0 ? "\n· " : "· ").Append(text);
            }
            string attraction = ReputationFormat.Attraction(newest);
            if (attraction.Length > 0) rewards.Append(rewards.Length > 0 ? "\n· " : "· ").Append(attraction);
            reached.Clear();

            messageText.text = newest.congratulation;
            oldLevelText.text = previous != null ? $"Từ {previous.displayName}" : string.Empty;
            newLevelText.text = newest.displayName;
            pointsText.text = "Danh tiếng: " + ReputationFormat.Progress(reputation.Points, reputation.NextLevelData);
            rewardText.text = rewards.ToString();
            if (guest != null) customer.sprite = guest.HappySprite;

            interaction.SetPaused(this, true);
            interaction.PlaySound(CookingSound.OrderScored);
            root.SetActive(true);
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(ShowRoutine());
        }

        // The button works from the beginning, so nobody has to wait for the animations.
        private IEnumerator ShowRoutine()
        {
            RectTransform guestRect = customer.rectTransform;
            rewardGroup.alpha = 0f;
            star.localScale = Vector3.zero;
            newLevelText.transform.localScale = Vector3.zero;
            SetBar(0f);

            yield return UITween.Pop(window, 0.8f, 0.22f);
            yield return UITween.Run(0.45f, t =>
            {
                star.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, UITween.EaseOutBack(t));
                star.localRotation = Quaternion.Euler(0f, 0f, 180f * (1f - t));
            });
            yield return UITween.Pop(newLevelText.transform, 0.3f, 0.25f);
            float progress = reputation.LevelProgress;
            yield return UITween.Run(0.5f, t => SetBar(progress * UITween.EaseInOut(t)));
            yield return UITween.Run(0.3f, t =>
            {
                rewardGroup.alpha = t;
                rewardGroup.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, t);
            });
            yield return UITween.Run(1.2f, t =>
                guestRect.localScale = new Vector3(1f, 1f + Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) * 0.07f, 1f));
            routine = null;
        }

        private void SetBar(float share)
        {
            bar.anchorMax = new Vector2(share, 1f);
            bar.gameObject.SetActive(share > 0.03f);
        }
    }
}
