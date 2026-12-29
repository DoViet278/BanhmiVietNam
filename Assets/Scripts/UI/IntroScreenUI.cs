using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>The two opening pages: the story, and the money the player starts with.</summary>
    public class IntroScreenUI : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform welcomePage;
        [SerializeField] private RectTransform cart;
        [SerializeField] private TMP_Text welcomeText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button skipButton;
        [SerializeField] private RectTransform capitalPage;
        [SerializeField] private RectTransform coin;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private TMP_Text capitalText;
        [SerializeField] private Button takeButton;

        private bool confirmed;

        /// <summary>The player chose to play without the tutorial.</summary>
        public bool SkipChosen { get; private set; }

        private void Awake() => root.SetActive(false);

        private void OnEnable()
        {
            startButton.onClick.AddListener(Confirm);
            takeButton.onClick.AddListener(Confirm);
            skipButton.onClick.AddListener(Skip);
        }

        private void OnDisable()
        {
            startButton.onClick.RemoveListener(Confirm);
            takeButton.onClick.RemoveListener(Confirm);
            skipButton.onClick.RemoveListener(Skip);
        }

        public IEnumerator ShowWelcome(string text)
        {
            SkipChosen = false;
            welcomeText.text = text;
            Open(welcomePage);
            Vector2 parked = cart.anchoredPosition;
            // The cart rolls in from the left.
            yield return UITween.Run(0.7f, t => cart.anchoredPosition =
                new Vector2(Mathf.Lerp(-1300f, 0f, UITween.EaseInOut(t)), parked.y));
            while (!confirmed) yield return null;
        }

        public IEnumerator ShowCapital(string text, int amount)
        {
            capitalText.text = text.Replace("{money}", MoneyFormat.Vnd(amount));
            Open(capitalPage);
            yield return UITween.Pop(coin, 0.3f, 0.3f);
            yield return UITween.Run(0.8f, t =>
                amountText.text = MoneyFormat.Vnd(Mathf.RoundToInt(amount * UITween.EaseInOut(t) / 1000f) * 1000));
            amountText.text = MoneyFormat.Vnd(amount);
            yield return UITween.Punch(amountText.transform, 0.25f);
            while (!confirmed) yield return null;
        }

        public void Hide() => root.SetActive(false);

        private void Open(RectTransform page)
        {
            confirmed = false;
            root.SetActive(true);
            welcomePage.gameObject.SetActive(page == welcomePage);
            capitalPage.gameObject.SetActive(page == capitalPage);
        }

        private void Confirm() => confirmed = true;

        private void Skip()
        {
            SkipChosen = true;
            confirmed = true;
        }
    }
}
