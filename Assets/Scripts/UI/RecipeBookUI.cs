using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>The recipe book: a list of all recipes and one page for each of them.</summary>
    public class RecipeBookUI : MonoBehaviour
    {
        [SerializeField] private RecipeUnlockManager recipes;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField] private GameObject listView;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private RecipeCardUI cardPrefab;
        [SerializeField] private RecipePageUI page;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text backLabel;

        private readonly List<RecipeCardUI> cards = new List<RecipeCardUI>();
        private RecipeData selected;

        /// <summary>The player opened the page of a recipe.</summary>
        public event Action<RecipeData> RecipeSelected;

        private void Awake()
        {
            root.SetActive(false);
            foreach (RecipeData recipe in recipes.AllRecipes)
            {
                if (recipe == null) continue;
                RecipeCardUI card = Instantiate(cardPrefab, scroll.content);
                card.Setup(recipe);
                card.Clicked += Select;
                cards.Add(card);
            }
        }

        private void OnEnable()
        {
            recipes.BookUpdated += Refresh;
            recipes.ProgressChanged += Refresh;
            backButton.onClick.AddListener(HandleBack);
        }

        private void OnDisable()
        {
            recipes.BookUpdated -= Refresh;
            recipes.ProgressChanged -= Refresh;
            backButton.onClick.RemoveListener(HandleBack);
        }

        public void Open()
        {
            selected = null;
            interaction.SetPaused(this, true);
            root.SetActive(true);
            scroll.verticalNormalizedPosition = 1f;
            Refresh();
            StartCoroutine(UITween.Pop(window, 0.85f, 0.2f));
        }

        private void Select(RecipeData recipe)
        {
            selected = recipe;
            recipes.MarkSeen(recipe);
            Refresh();
            RecipeSelected?.Invoke(recipe);
        }

        private void HandleBack()
        {
            if (selected != null)
            {
                selected = null;
                Refresh();
                return;
            }
            root.SetActive(false);
            interaction.SetPaused(this, false);
        }

        private void Refresh()
        {
            if (!root.activeSelf) return;

            bool showPage = selected != null;
            listView.SetActive(!showPage);
            page.gameObject.SetActive(showPage);
            backLabel.text = showPage ? "Xem các món khác" : "Đóng sổ";
            if (showPage)
            {
                page.Show(selected, recipes);
                return;
            }
            countText.text = $"Đã mở {cards.Count(card => recipes.IsUnlocked(card.Recipe))}/{cards.Count} món";
            foreach (RecipeCardUI card in cards)
            {
                card.Show(recipes.IsUnlocked(card.Recipe), recipes.IsNew(card.Recipe), recipes.IsOnMenu(card.Recipe),
                    recipes.GetRequirements(card.Recipe));
            }
        }
    }
}
