using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>One ingredient on a recipe page: picture, name and how much of it.</summary>
    public class RecipeIngredientUI : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text quantityText;

        public void Show(IngredientData ingredient, string quantity)
        {
            gameObject.SetActive(ingredient != null);
            if (ingredient == null) return;
            iconImage.sprite = ingredient.Icon;
            iconImage.enabled = ingredient.Icon != null;
            nameText.text = ingredient.DisplayName;
            quantityText.text = quantity;
        }
    }
}
