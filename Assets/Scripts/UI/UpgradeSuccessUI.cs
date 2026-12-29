using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Congratulates on a bought upgrade or a new stage of the shop.</summary>
    public class UpgradeSuccessUI : MonoBehaviour
    {
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField] private RectTransform glow;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Image previewImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text benefitsText;
        [SerializeField] private Button continueButton;

        private void Awake() => root.SetActive(false);

        private void OnEnable() => continueButton.onClick.AddListener(Close);

        private void OnDisable() => continueButton.onClick.RemoveListener(Close);

        public void Show(string title, Sprite picture, string displayName, string level, string benefits)
        {
            titleText.text = title;
            previewImage.sprite = picture;
            previewImage.enabled = picture != null;
            nameText.text = displayName;
            levelText.text = level;
            benefitsText.text = benefits;
            interaction.SetPaused(this, true);
            interaction.PlaySound(CookingSound.OrderScored);
            root.SetActive(true);
            StartCoroutine(ShowRoutine());
        }

        private void Close()
        {
            StopAllCoroutines();
            root.SetActive(false);
            interaction.SetPaused(this, false);
        }

        // The button works from the beginning, so nobody has to wait for the animation.
        private IEnumerator ShowRoutine()
        {
            Transform picture = previewImage.transform;
            picture.localScale = Vector3.zero;
            yield return UITween.Pop(window, 0.8f, 0.22f);
            yield return UITween.Pop(picture, 0.3f, 0.35f);
            yield return UITween.Run(1.5f, t => glow.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI * 3f) * 0.06f));
        }
    }
}
