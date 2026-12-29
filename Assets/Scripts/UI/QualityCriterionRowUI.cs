using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>One line of the breakdown: name, bar and score.</summary>
    public class QualityCriterionRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image bar;
        [SerializeField] private TMP_Text scoreText;

        private int score;

        public void Setup(QualityCriterion criterion, Color color)
        {
            score = criterion.score;
            nameText.text = criterion.name;
            bar.color = color;
            SetProgress(0f);
        }

        /// <param name="progress">0..1 of the counting animation.</param>
        public void SetProgress(float progress)
        {
            float shown = score * progress;
            // Stretching by anchors keeps the bar right at every screen size.
            bar.rectTransform.anchorMax = new Vector2(shown / 100f, 1f);
            scoreText.text = Mathf.RoundToInt(shown).ToString();
        }
    }
}
