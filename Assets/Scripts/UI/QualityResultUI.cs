using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>The result of one order: what was made, how it was judged and what it earned.</summary>
    public class QualityResultUI : MonoBehaviour
    {
        private const int MaxFeedbackLines = 3;

        [Header("Systems")]
        [SerializeField] private GameManager game;
        [SerializeField] private CookingManager cooking;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private QualityEvaluationConfig config;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private RegularCustomerManager regulars;
        [SerializeField] private SandwichView sandwichView;

        [Header("Window")]
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField] private SandwichPreviewUI preview;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button continueButton;

        [Header("Customer")]
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text customerNameText;
        [SerializeField] private TMP_Text commentText;

        [Header("Score")]
        [SerializeField] private Image[] stars;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private Image badge;
        [SerializeField] private TMP_Text ratingText;
        [SerializeField] private QualityCriterionRowUI[] rows;
        [SerializeField] private Color earnedStarColor = new Color32(0xFF, 0xB8, 0x1C, 0xFF);
        [SerializeField] private Color missedStarColor = new Color(0.35f, 0.28f, 0.24f, 0.35f);

        [Header("Feedback")]
        [SerializeField] private CanvasGroup feedbackGroup;
        [SerializeField] private TMP_Text positiveText;
        [SerializeField] private TMP_Text negativeText;

        [Header("Reward")]
        [SerializeField] private RectTransform coin;
        [SerializeField] private TMP_Text rewardDetailText;
        [SerializeField] private TMP_Text rewardTotalText;

        private readonly List<QualityCriterionRowUI> shownRows = new List<QualityCriterionRowUI>();
        private Coroutine routine;

        private void Awake() => root.SetActive(false);

        private void OnEnable()
        {
            game.ResultReady += Show;
            cooking.SandwichCleared += Hide;
            continueButton.onClick.AddListener(HandleContinue);
        }

        private void OnDisable()
        {
            game.ResultReady -= Show;
            cooking.SandwichCleared -= Hide;
            continueButton.onClick.RemoveListener(HandleContinue);
        }

        private void HandleContinue()
        {
            Hide();
            game.ContinueAfterResult();
        }

        private void Hide()
        {
            if (!root.activeSelf) return;
            if (routine != null) StopCoroutine(routine);
            routine = null;
            preview.Clear();
            root.SetActive(false);
        }

        private void Show(OrderData order, QualityEvaluationResult result)
        {
            titleText.text = $"Kết quả đơn số {result.orderId}";
            portrait.sprite = order.Customer.GetSprite(result.mood);
            customerNameText.text = order.Customer.DisplayName;
            commentText.text = result.customerComment;

            QualityRatingConfig rating = config.GetRating(result.score);
            ratingText.text = rating != null ? rating.displayName : string.Empty;
            if (rating != null) badge.color = rating.color;
            FillRows(result);
            positiveText.text = BuildList(result.positiveFeedback, "Lần sau cố gắng hơn nhé");
            negativeText.text = BuildList(result.negativeFeedback, "Không có gì để chê!");
            rewardDetailText.text = BuildRewardDetails(result.reward) + BuildReputationLine(order);

            root.SetActive(true);
            preview.Show(sandwichView);
            interaction.PlaySound(GetSound(rating));
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(ShowRoutine(result, rating != null ? rating.stars : 0));
        }

        private static GameSound GetSound(QualityRatingConfig rating)
        {
            switch (rating != null ? rating.rating : QualityRating.Average)
            {
                case QualityRating.Excellent: return GameSound.ScoreExcellent;
                case QualityRating.Good: return GameSound.ScoreGood;
                case QualityRating.Poor: return GameSound.ScorePoor;
                default: return GameSound.ScoreAverage;
            }
        }

        private void FillRows(QualityEvaluationResult result)
        {
            shownRows.Clear();
            foreach (QualityCriterion criterion in result.criteria)
            {
                if (!criterion.applicable || shownRows.Count == rows.Length) continue;
                QualityCriterionRowUI row = rows[shownRows.Count];
                QualityRatingConfig level = config.GetRating(criterion.score);
                row.Setup(criterion, level != null ? level.color : Color.white);
                shownRows.Add(row);
            }
            for (int i = 0; i < rows.Length; i++) rows[i].gameObject.SetActive(i < shownRows.Count);
        }

        // The button works from the beginning, so nobody has to wait for the animations.
        private IEnumerator ShowRoutine(QualityEvaluationResult result, int earnedStars)
        {
            foreach (Image star in stars)
            {
                star.color = missedStarColor;
                star.transform.localScale = Vector3.one;
            }
            scoreText.text = "0";
            badge.transform.localScale = Vector3.zero;
            feedbackGroup.alpha = 0f;
            rewardTotalText.text = MoneyFormat.Signed(0);

            yield return UITween.Pop(window, 0.8f, 0.22f);
            yield return UITween.Run(0.7f, t =>
            {
                float eased = UITween.EaseInOut(t);
                scoreText.text = Mathf.RoundToInt(result.score * eased).ToString();
                foreach (QualityCriterionRowUI row in shownRows) row.SetProgress(eased);
            });
            yield return UITween.Pop(badge.transform, 0f, 0.2f);
            for (int i = 0; i < earnedStars && i < stars.Length; i++)
            {
                stars[i].color = earnedStarColor;
                interaction.PlaySound(GameSound.Star);
                yield return UITween.Pop(stars[i].transform, 0.3f, 0.16f);
            }
            yield return UITween.Run(0.2f, t => feedbackGroup.alpha = t);
            yield return UITween.Run(0.45f, t =>
            {
                rewardTotalText.text = MoneyFormat.Signed(Mathf.RoundToInt(result.reward.Total * UITween.EaseInOut(t)));
                coin.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) * 0.2f);
            });
            coin.localScale = Vector3.one;
            routine = null;
        }

        private static string BuildList(List<string> lines, string fallback)
        {
            if (lines.Count == 0) return fallback;
            var builder = new StringBuilder();
            for (int i = 0; i < lines.Count && i < MaxFeedbackLines; i++)
            {
                if (i > 0) builder.Append('\n');
                builder.Append("· ").Append(lines[i]);
            }
            return builder.ToString();
        }

        private string BuildReputationLine(OrderData order)
        {
            int? change = reputation.GetChange(order.Id);
            string line = change.HasValue ? "\nDanh tiếng: " + ReputationFormat.Signed(change.Value) : string.Empty;
            int eventBonus = reputation.GetEventBonus(order.Id);
            if (eventBonus > 0) line += $" (sự kiện +{eventBonus})";
            int? relationship = regulars.GetChange(order);
            if (relationship.HasValue) line += (line.Length > 0 ? " · " : "\n") + "Tình thân: " + CustomerFormat.Signed(relationship.Value);
            return line;
        }

        private static string BuildRewardDetails(OrderReward reward)
        {
            var builder = new StringBuilder("Giá bán: ").Append(MoneyFormat.Vnd(reward.price));
            if (reward.basePayment < reward.price)
            {
                builder.Append("\nTrừ vì sai món: ").Append(MoneyFormat.Signed(reward.basePayment - reward.price));
            }
            if (reward.qualityBonus > 0) builder.Append("\nThưởng chất lượng: ").Append(MoneyFormat.Signed(reward.qualityBonus));
            if (reward.loyaltyBonus > 0) builder.Append("\nKhách quen gửi thêm: ").Append(MoneyFormat.Signed(reward.loyaltyBonus));
            if (reward.eventBonus > 0) builder.Append("\nThưởng sự kiện: ").Append(MoneyFormat.Signed(reward.eventBonus));
            if (reward.specialBonus > 0) builder.Append("\nThưởng hoàn hảo: ").Append(MoneyFormat.Signed(reward.specialBonus));
            return builder.ToString();
        }
    }
}
