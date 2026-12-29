using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    [Serializable]
    public struct QualityFeedbackText
    {
        public FeedbackCode code;
        [TextArea(1, 2)] public string text;
    }

    /// <summary>
    /// The sentence for every observation. {ingredient}, {actual} and {expected} are replaced. An
    /// observation without a sentence is scored but not mentioned.
    /// </summary>
    [CreateAssetMenu(fileName = "QualityFeedback", menuName = "Banh Mi/Quality Feedback")]
    public class QualityFeedbackData : ScriptableObject
    {
        [SerializeField] private List<QualityFeedbackText> texts = new List<QualityFeedbackText>();

        public string GetText(FeedbackCode code)
        {
            foreach (QualityFeedbackText item in texts) if (item.code == code) return item.text;
            return null;
        }
    }
}
