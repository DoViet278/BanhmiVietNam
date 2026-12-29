using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>The page of one recipe in the recipe book. Only shows what it is given.</summary>
    public class RecipePageUI : MonoBehaviour
    {
        [SerializeField] private IngredientCatalog catalog;
        [SerializeField] private Image previewImage;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text factsText;
        [SerializeField] private RecipeIngredientUI[] ingredients;
        [SerializeField] private TMP_Text stepsText;
        [SerializeField] private TMP_Text unlockTitle;
        [SerializeField] private TMP_Text unlockText;

        public void Show(RecipeData recipe, RecipeUnlockManager recipes)
        {
            bool unlocked = recipes.IsUnlocked(recipe);
            previewImage.sprite = recipe.PreviewImage;
            previewImage.enabled = recipe.PreviewImage != null;
            previewImage.color = unlocked ? Color.white : RecipeCardUI.LockedTint;
            lockIcon.SetActive(!unlocked);
            nameText.text = recipe.DisplayName;
            descriptionText.text = recipe.Description;
            factsText.text = $"Giá bán {MoneyFormat.Vnd(recipe.SellPrice)}  ·  Độ khó: {RecipeFormat.Name(recipe.Difficulty)}  ·  " +
                $"{RecipeFormat.Name(recipe.Category)}  ·  Khoảng {recipe.EstimatedSeconds} giây";
            stepsText.text = RecipeFormat.Steps(recipe.PreparationSteps);

            // Every sandwich starts with a baguette, which the recipe does not list.
            ingredients[0].Show(catalog.DefaultBread, "x1");
            IReadOnlyList<RecipeIngredient> content = recipe.Ingredients;
            for (int i = 1; i < ingredients.Length; i++)
            {
                bool used = i <= content.Count && content[i - 1].ingredient != null;
                ingredients[i].Show(used ? content[i - 1].ingredient : null, used ? RecipeFormat.Quantity(content[i - 1]) : string.Empty);
            }

            unlockTitle.text = unlocked ? "Đã mở khóa" : "Điều kiện mở khóa";
            if (!unlocked) unlockText.text = RecipeFormat.Requirements(recipes.GetRequirements(recipe));
            else if (recipe.Unlock == null) unlockText.text = "Có sẵn từ ngày khai trương.";
            else
            {
                unlockText.text = $"Mở từ ngày {recipes.GetUnlockDay(recipe)}." +
                    (recipes.IsOnMenu(recipe) ? " Khách đang gọi món này." : " Khách sẽ gọi món này từ ngày mai.");
            }
        }
    }
}
