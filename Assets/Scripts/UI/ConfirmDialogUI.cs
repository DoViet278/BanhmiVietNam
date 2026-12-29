using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Yes/no question used for purchases and other steps that cannot be undone.</summary>
    public class ConfirmDialogUI : MonoBehaviour
    {
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TMP_Text confirmLabel;
        [SerializeField] private Button cancelButton;

        private Action confirmed;

        public bool IsOpen => root.activeSelf;
        public RectTransform ConfirmButton => (RectTransform)confirmButton.transform;

        private void Awake() => root.SetActive(false);

        private void OnEnable()
        {
            confirmButton.onClick.AddListener(HandleConfirm);
            cancelButton.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            confirmButton.onClick.RemoveListener(HandleConfirm);
            cancelButton.onClick.RemoveListener(Close);
        }

        public void Show(string title, string message, string confirm, Action onConfirmed, bool canCancel = true)
        {
            titleText.text = title;
            messageText.text = message;
            confirmLabel.text = confirm;
            confirmed = onConfirmed;
            cancelButton.gameObject.SetActive(canCancel);
            interaction.SetPaused(this, true);
            root.SetActive(true);
            StartCoroutine(UITween.Pop(window, 0.8f, 0.2f));
        }

        public void Close()
        {
            confirmed = null;
            root.SetActive(false);
            interaction.SetPaused(this, false);
        }

        private void HandleConfirm()
        {
            // The answer may open the next dialog, so close this one first.
            Action answer = confirmed;
            Close();
            answer?.Invoke();
        }
    }
}
