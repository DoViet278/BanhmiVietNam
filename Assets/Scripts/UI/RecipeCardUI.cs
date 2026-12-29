using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>One recipe in the list of the recipe book.</summary>
    public class RecipeCardUI : MonoBehaviour
    {
        /// <summary>Tint of the picture of a locked recipe: a dark shape that hints at what is coming.</summary>
        public static readonly Color LockedTint = new Color(0.3f, 0.24f, 0.22f, 1f);

        [SerializeField] private Button button;
        [SerializeField] private Image iconImage;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject newBadge;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private Image[] difficultyStars;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private GameObject progressRoot;
        [SerializeField] private RectTransform progressBar;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private Color starColor = new Color32(0xFF, 0xB8, 0x1C, 0xFF);
        [SerializeField] private Color emptyStarColor = new Color32(0xD8, 0xCC, 0xBE, 0xFF);
        [SerializeField] private Color unlockedColor = new Color32(0x3E, 0x8E, 0x41, 0xFF);
        [SerializeField] private Color lockedColor = new Color32(0xC7, 0x62, 0x0A, 0xFF);

        public RecipeData Recipe { get; private set; }

        public event Action<RecipeData> Clicked;

        private void Awake() => button.onClick.AddListener(HandleClick);

        private void OnDestroy() => button.onClick.RemoveListener(HandleClick);

        public void Setup(RecipeData recipe)
        {
            Recipe = recipe;
            name = "Recipe_" + recipe.Id;
            iconImage.sprite = recipe.Icon;
            iconImage.enabled = recipe.Icon != null;
            nameText.text = recipe.DisplayName;
            priceText.text = MoneyFormat.Vnd(recipe.SellPrice);
            for (int i = 0; i < difficultyStars.Length; i++)
            {
                difficultyStars[i].color = i < (int)recipe.Difficulty ? starColor : emptyStarColor;
            }
        }

        /// <param name="requirements">Only used while the recipe is locked.</param>
        public void Show(bool unlocked, bool isNew, bool onMenu, IReadOnlyList<RecipeRequirement> requirements)
        {
            iconImage.color = unlocked ? Color.white : LockedTint;
            lockIcon.SetActive(!unlocked);
            newBadge.SetActive(isNew);
            statusText.color = unlocked ? unlockedColor : lockedColor;
            progressRoot.SetActive(!unlocked && requirements.Count > 0);
            if (unlocked)
            {
                statusText.text = onMenu ? "Đã mở, đang bán" : "Đã mở, bán từ ngày mai";
                return;
            }
            if (requirements.Count == 0)
            {
                statusText.text = RecipeFormat.Requirements(requirements);
                return;
            }
            // The list has room for one line: the first thing that is still missing.
            RecipeRequirement shown = requirements[0];
            foreach (RecipeRequirement item in requirements)
            {
                if (item.IsMet) continue;
                shown = item;
                break;
            }
            statusText.text = RecipeFormat.Requirement(shown);
            progressText.text = RecipeFormat.Progress(shown);
            progressBar.anchorMax = new Vector2(shown.Progress, 1f);
            // The rounded picture cannot be drawn narrower than its corners.
            progressBar.gameObject.SetActive(shown.Progress > 0.08f);
        }

        private void HandleClick() => Clicked?.Invoke(Recipe);
    }
}
