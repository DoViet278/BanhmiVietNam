using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>A small sign that drops from the top edge. News wait for each other, and it never blocks a touch.</summary>
    public class NoticeBannerUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform panel;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text captionText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField, Min(0.1f)] private float visibleDuration = 1.8f;
        [SerializeField, Tooltip("Optional: lets the sign be heard when it drops.")] private GameSoundPlayer sounds;

        private readonly Queue<(Sprite icon, string caption, string title, GameSound sound)> waiting =
            new Queue<(Sprite, string, string, GameSound)>();
        private Vector2 home;
        private Coroutine routine;

        private void Awake()
        {
            home = panel.anchoredPosition;
            group.alpha = 0f;
        }

        private void OnDisable() => Clear();

        public void Show(Sprite icon, string caption, string title, GameSound sound = GameSound.Notice)
        {
            waiting.Enqueue((icon, caption, title, sound));
            routine ??= StartCoroutine(ShowRoutine());
        }

        public void Clear()
        {
            waiting.Clear();
            if (routine != null) StopCoroutine(routine);
            routine = null;
            group.alpha = 0f;
        }

        private IEnumerator ShowRoutine()
        {
            while (waiting.Count > 0)
            {
                (Sprite icon, string caption, string title, GameSound sound) = waiting.Dequeue();
                if (sounds != null) sounds.Play(sound);
                iconImage.sprite = icon;
                iconImage.enabled = icon != null;
                captionText.text = caption;
                nameText.text = title;
                Vector2 hidden = home + Vector2.up * 220f;
                yield return UITween.Run(0.35f, t =>
                {
                    group.alpha = t;
                    panel.anchoredPosition = Vector2.LerpUnclamped(hidden, home, UITween.EaseOutBack(t));
                });
                yield return new WaitForSeconds(visibleDuration);
                yield return UITween.Run(0.25f, t =>
                {
                    group.alpha = 1f - t;
                    panel.anchoredPosition = Vector2.Lerp(home, hidden, UITween.EaseIn(t));
                });
            }
            routine = null;
        }
    }
}
