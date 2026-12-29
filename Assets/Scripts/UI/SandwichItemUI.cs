using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Chip for an ingredient in the sandwich. Tapping it removes one portion.</summary>
    public class SandwichItemUI : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text countText;

        private Coroutine feedback;

        public IngredientData Ingredient { get; private set; }

        public event Action<IngredientData> RemoveClicked;

        private void Awake() => button.onClick.AddListener(HandleClick);

        private void OnDestroy() => button.onClick.RemoveListener(HandleClick);

        public void Setup(IngredientData ingredient)
        {
            Ingredient = ingredient;
            name = $"Item_{ingredient.Id}";
            iconImage.sprite = ingredient.Icon;
        }

        public void SetCount(int count)
        {
            countText.text = $"x{count}";
            if (feedback != null) StopCoroutine(feedback);
            feedback = StartCoroutine(UITween.Punch(transform));
        }

        private void HandleClick() => RemoveClicked?.Invoke(Ingredient);
    }
}
