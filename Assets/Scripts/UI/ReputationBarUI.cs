using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// The strip under the top bar: level, points and the way to the next level. After an order a small
    /// note drops out of it and disappears again. Tapping the strip opens the details.
    /// </summary>
    public class ReputationBarUI : MonoBehaviour
    {
        private const float NoteOffset = 40f;

        [SerializeField] private ReputationManager reputation;
        [SerializeField] private QualityEvaluationConfig quality;
        [SerializeField] private ReputationDetailsUI details;
        [SerializeField] private Button button;
        [SerializeField] private Transform star;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private RectTransform bar;
        [SerializeField] private TMP_Text pointsText;

        [Header("Note after an order")]
        [SerializeField] private CanvasGroup note;
        [SerializeField] private Image noteBackground;
        [SerializeField] private TMP_Text noteText;
        [SerializeField, Min(0.1f)] private float noteDuration = 1.6f;
        [SerializeField] private Color gainColor = new Color32(0x3E, 0x8E, 0x41, 0xFF);
        [SerializeField] private Color lossColor = new Color32(0xC6, 0x2F, 0x2A, 0xFF);

        private RectTransform noteRect;
        private Vector2 noteHome;
        private Coroutine noteRoutine;
        private Coroutine barRoutine;

        private void Awake()
        {
            noteRect = (RectTransform)note.transform;
            noteHome = noteRect.anchoredPosition;
            note.alpha = 0f;
        }

        private void OnEnable()
        {
            reputation.Changed += Refresh;
            reputation.ReputationChanged += HandleReputationChanged;
            button.onClick.AddListener(details.Open);
            Refresh();
        }

        private void OnDisable()
        {
            reputation.Changed -= Refresh;
            reputation.ReputationChanged -= HandleReputationChanged;
            button.onClick.RemoveListener(details.Open);
            note.alpha = 0f;
        }

        private void Refresh()
        {
            ReputationLevelData level = reputation.LevelData;
            levelText.text = level != null ? level.displayName : string.Empty;
            pointsText.text = ReputationFormat.Progress(reputation.Points, reputation.NextLevelData);
            if (barRoutine != null) StopCoroutine(barRoutine);
            float from = bar.anchorMax.x;
            float to = reputation.LevelProgress;
            barRoutine = StartCoroutine(UITween.Run(0.4f, t => SetBar(Mathf.Lerp(from, to, UITween.EaseInOut(t)))));
        }

        private void SetBar(float share)
        {
            bar.anchorMax = new Vector2(share, 1f);
            // The rounded picture cannot be drawn narrower than its corners.
            bar.gameObject.SetActive(share > 0.03f);
        }

        private void HandleReputationChanged(ReputationChange change)
        {
            if (change.Amount == 0) return;

            string reason = change.Reason == ReputationReason.MissionReward ? "Thưởng nhiệm vụ" : "Khách bỏ về";
            if (change.Reason == ReputationReason.OrderServed)
            {
                QualityEvaluationResult result = change.Order.Evaluation;
                QualityRatingConfig rating = result != null ? quality.GetRating(result.score) : null;
                reason = rating != null ? rating.displayName : "Đơn hàng";
            }
            noteText.text = $"{reason}: {ReputationFormat.Signed(change.Amount)} danh tiếng";
            // A new level gets its own screen; a lost one must not pass unnoticed.
            if (change.NewLevel < change.OldLevel) noteText.text += $", xuống cấp {change.NewLevel}";
            noteBackground.color = change.Amount > 0 ? gainColor : lossColor;
            if (noteRoutine != null) StopCoroutine(noteRoutine);
            noteRoutine = StartCoroutine(NoteRoutine());
        }

        private IEnumerator NoteRoutine()
        {
            yield return UITween.Run(0.25f, t =>
            {
                note.alpha = t;
                noteRect.anchoredPosition = noteHome + Vector2.up * (NoteOffset * (1f - UITween.EaseOutBack(t)));
            });
            yield return UITween.Punch(star, 0.35f, 0.3f);
            yield return new WaitForSeconds(noteDuration);
            yield return UITween.Run(0.25f, t => note.alpha = 1f - t);
            noteRoutine = null;
        }
    }
}
