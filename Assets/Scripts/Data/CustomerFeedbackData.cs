using UnityEngine;

namespace BanhMi
{
    /// <summary>What one customer says about each rating.</summary>
    [CreateAssetMenu(fileName = "CustomerFeedback", menuName = "Banh Mi/Customer Feedback")]
    public class CustomerFeedbackData : ScriptableObject
    {
        [SerializeField, TextArea(1, 2)] private string[] excellent = new string[0];
        [SerializeField, TextArea(1, 2)] private string[] good = new string[0];
        [SerializeField, TextArea(1, 2)] private string[] average = new string[0];
        [SerializeField, TextArea(1, 2)] private string[] poor = new string[0];

        /// <param name="turn">Picks the line, so a returning customer varies without randomness.</param>
        public string GetComment(QualityRating rating, int turn)
        {
            string[] lines = rating == QualityRating.Excellent ? excellent
                : rating == QualityRating.Good ? good
                : rating == QualityRating.Average ? average : poor;
            return lines.Length == 0 ? null : lines[Mathf.Abs(turn) % lines.Length];
        }
    }
}
