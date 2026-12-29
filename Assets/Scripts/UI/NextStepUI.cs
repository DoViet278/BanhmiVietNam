using TMPro;
using UnityEngine;

namespace BanhMi
{
    /// <summary>One line under the board that says what to do next.</summary>
    public class NextStepUI : MonoBehaviour
    {
        [SerializeField] private CookingProgressEvaluator evaluator;
        [SerializeField] private TMP_Text label;

        private void OnEnable()
        {
            evaluator.NextStepChanged += Show;
            Show(evaluator.NextStep);
        }

        private void OnDisable() => evaluator.NextStepChanged -= Show;

        private void Show(string step) => label.text = step;
    }
}
