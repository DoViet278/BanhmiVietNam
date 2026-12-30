using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Short message that pops up and fades out by itself.</summary>
    public class ToastUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text messageText;
        [SerializeField, Min(0.1f)] private float visibleDuration = 1.4f;
        [SerializeField] private Color successColor = new Color32(0x3E, 0x8E, 0x41, 0xFF);
        [SerializeField] private Color warningColor = new Color32(0xC6, 0x2F, 0x2A, 0xFF);

        [SerializeField] private Color infoColor = new Color32(0xE8, 0x75, 0x2A, 0xFF);
        [SerializeField, Tooltip("Optional: lets a warning be heard.")] private GameSoundPlayer sounds;

        private Coroutine routine;

        private void Awake() => group.alpha = 0f;

        // Closing the window around the toast stops its coroutine halfway.
        private void OnDisable()
        {
            group.alpha = 0f;
            routine = null;
        }

        public void ShowSuccess(string message) => Show(message, successColor);

        public void ShowWarning(string message)
        {
            if (sounds != null) sounds.Play(GameSound.Error);
            Show(message, warningColor);
        }

        public void ShowInfo(string message) => Show(message, infoColor);

        private void Show(string message, Color color)
        {
            messageText.text = message;
            background.color = color;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(ShowRoutine());
        }

        private IEnumerator ShowRoutine()
        {
            group.alpha = 1f;
            yield return UITween.Pop(group.transform, 0.7f, 0.2f);
            yield return new WaitForSeconds(visibleDuration);
            yield return UITween.Run(0.25f, t => group.alpha = 1f - t);
            routine = null;
        }
    }
}
