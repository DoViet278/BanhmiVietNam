using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Draws the shrinking cucumber, the guide for the next cut and short feedback words.</summary>
    public class CucumberView : MonoBehaviour
    {
        [SerializeField] private Image body;
        [SerializeField] private RectTransform face;
        [SerializeField] private RectTransform guide;
        [SerializeField] private TMP_Text feedback;
        [SerializeField] private GameObject emptyHint;

        private Coroutine feedbackRoutine;
        private Vector2 feedbackPosition;

        /// <summary>Space in which cuts are measured; its origin is the centre of the whole cucumber.</summary>
        public RectTransform Rect => body.rectTransform;
        public float LeftEnd => Rect.rect.xMin;
        public float RightEnd => Rect.rect.xMax;
        public float HalfHeight => Rect.rect.height * 0.5f;

        private void Awake()
        {
            feedbackPosition = feedback.rectTransform.anchoredPosition;
            feedback.alpha = 0f;
            Hide();
        }

        public void Hide()
        {
            body.enabled = false;
            face.gameObject.SetActive(false);
            guide.gameObject.SetActive(false);
            emptyHint.SetActive(true);
        }

        public void Show(float cutEnd, float nextCut)
        {
            emptyHint.SetActive(false);
            body.enabled = true;
            body.fillAmount = (cutEnd - LeftEnd) / Rect.rect.width;
            face.gameObject.SetActive(cutEnd < RightEnd);
            face.anchoredPosition = new Vector2(cutEnd, 0f);
            guide.gameObject.SetActive(true);
            guide.anchoredPosition = new Vector2(nextCut, 0f);
        }

        public void ShowFeedback(string text, Color color)
        {
            feedback.text = text;
            feedback.color = color;
            if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
            feedbackRoutine = StartCoroutine(UITween.Run(0.9f, t =>
            {
                feedback.rectTransform.anchoredPosition = feedbackPosition + Vector2.up * (30f * t);
                feedback.alpha = 1f - Mathf.InverseLerp(0.6f, 1f, t);
            }));
        }
    }
}
