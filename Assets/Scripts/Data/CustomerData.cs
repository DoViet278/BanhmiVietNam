using UnityEngine;

namespace BanhMi
{
    [CreateAssetMenu(fileName = "Customer", menuName = "Banh Mi/Customer")]
    public class CustomerData : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite neutralSprite;
        [SerializeField] private Sprite happySprite;
        [SerializeField, Tooltip("Shown after a poor sandwich. Falls back to the neutral picture.")]
        private Sprite unhappySprite;
        [SerializeField, TextArea, Tooltip("Used when the feedback has no line for a rating.")]
        private string thankYouLine;
        [SerializeField] private CustomerFeedbackData feedback;
        [SerializeField, Min(0.1f), Tooltip("Multiplies the time limits of the evaluation. 1 = average, higher waits longer.")]
        private float patience = 1f;

        [SerializeField, Min(0f), Tooltip("Multiplies the reputation an order wins or loses. 2 = many people read their opinion.")]
        private float reputationInfluence = 1f;

        public float ReputationInfluence => reputationInfluence;
        public string Id => id;
        public string DisplayName => displayName;
        public Sprite NeutralSprite => neutralSprite;
        public Sprite HappySprite => happySprite != null ? happySprite : neutralSprite;
        public float Patience => patience;

        public Sprite GetSprite(CustomerMood mood)
        {
            if (mood == CustomerMood.Happy) return HappySprite;
            return mood == CustomerMood.Unhappy && unhappySprite != null ? unhappySprite : neutralSprite;
        }

        public string GetComment(QualityRating rating, int turn)
        {
            string comment = feedback != null ? feedback.GetComment(rating, turn) : null;
            return string.IsNullOrEmpty(comment) ? thankYouLine : comment;
        }
    }
}
