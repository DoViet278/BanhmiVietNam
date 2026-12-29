using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>One ingredient that can be dragged out: icon, name, remaining stock and portions already used.</summary>
    public class IngredientButtonUI : MonoBehaviour
    {
        private static readonly Color InStockColor = new Color32(0x3E, 0x8E, 0x41, 0xFF);
        private static readonly Color LowStockColor = new Color32(0xC7, 0x62, 0x0A, 0xFF);
        private static readonly Color EmptyColor = new Color32(0xC6, 0x2F, 0x2A, 0xFF);

        [SerializeField] private Button button;
        [SerializeField] private DragHandle dragHandle;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image stockBadge;
        [SerializeField] private TMP_Text stockText;
        [SerializeField] private GameObject usedBadge;
        [SerializeField] private TMP_Text usedText;

        private Coroutine feedback;

        public IngredientData Ingredient { get; private set; }
        public DragHandle DragHandle => dragHandle;

        public event Action<IngredientData> Clicked;

        private void Awake() => button.onClick.AddListener(HandleClick);

        private void OnDestroy() => button.onClick.RemoveListener(HandleClick);

        public void Setup(IngredientData ingredient)
        {
            Ingredient = ingredient;
            name = $"Ingredient_{ingredient.Id}";
            iconImage.sprite = ingredient.Icon;
            iconImage.enabled = ingredient.Icon != null;
            nameText.text = ingredient.DisplayName;
            SetStock(0);
            SetUsed(0);
        }

        /// <summary>Stays tappable at zero, so the player gets an explanation instead of silence.</summary>
        public void SetStock(int quantity)
        {
            bool empty = quantity <= 0;
            stockText.text = empty ? "Hết" : quantity.ToString();
            stockBadge.color = empty ? EmptyColor : quantity <= Ingredient.LowStockLevel ? LowStockColor : InStockColor;
            iconImage.color = empty ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
        }

        public void SetUsed(int count)
        {
            usedBadge.SetActive(count > 0);
            usedText.text = $"x{count}";
        }

        public void PlayAccepted() => PlayFeedback(false);

        public void PlayRejected() => PlayFeedback(true);

        private void PlayFeedback(bool rejected)
        {
            if (feedback != null) StopCoroutine(feedback);
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
            feedback = StartCoroutine(rejected ? UITween.Shake(transform) : UITween.Punch(transform));
        }

        private void HandleClick()
        {
            if (Ingredient != null) Clicked?.Invoke(Ingredient);
        }
    }
}
