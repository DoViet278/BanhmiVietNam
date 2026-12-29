using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Shows one customer character and plays its enter / reaction / leave animations.</summary>
    public class CustomerController : MonoBehaviour
    {
        private const float OffscreenOffset = 700f;

        [SerializeField] private Image characterImage;

        private RectTransform rect;
        private Vector2 homePosition;
        private CustomerData customer;
        private Coroutine enterRoutine;

        private void Awake()
        {
            rect = characterImage.rectTransform;
            homePosition = rect.anchoredPosition;
        }

        public void Enter(CustomerData newCustomer)
        {
            customer = newCustomer;
            if (customer == null) return;

            characterImage.sprite = customer.NeutralSprite;
            if (enterRoutine != null) StopCoroutine(enterRoutine);
            enterRoutine = StartCoroutine(SlideRoutine(-OffscreenOffset, 0f));
        }

        /// <summary>Happy customers hop, unhappy ones shake their head, the others just nod.</summary>
        public IEnumerator PlayReactionRoutine(CustomerMood mood, float duration)
        {
            if (customer != null) characterImage.sprite = customer.GetSprite(mood);

            yield return UITween.Run(0.5f, t =>
            {
                float swing = Mathf.Sin(t * Mathf.PI * 2f);
                Vector2 offset = mood == CustomerMood.Happy ? new Vector2(0f, Mathf.Abs(swing) * 34f)
                    : mood == CustomerMood.Unhappy ? new Vector2(Mathf.Sin(t * Mathf.PI * 6f) * 16f * (1f - t), 0f)
                    : new Vector2(0f, -Mathf.Abs(swing) * 12f);
                rect.anchoredPosition = homePosition + offset;
            });
            yield return new WaitForSeconds(duration);
        }

        public IEnumerator PlayLeaveRoutine() => SlideRoutine(0f, -OffscreenOffset);

        private IEnumerator SlideRoutine(float fromOffset, float toOffset)
        {
            return UITween.Run(0.35f, t => rect.anchoredPosition =
                homePosition + Vector2.right * Mathf.Lerp(fromOffset, toOffset, UITween.EaseInOut(t)));
        }
    }
}
