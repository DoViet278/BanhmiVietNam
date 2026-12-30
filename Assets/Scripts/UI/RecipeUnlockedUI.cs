using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// Presents new recipes one after the other. It waits until the result of the order and the level-up
    /// screen are closed. A message that was confirmed once never comes back, also after loading.
    /// </summary>
    public class RecipeUnlockedUI : MonoBehaviour
    {
        [SerializeField] private RecipeUnlockManager recipes;
        [SerializeField] private GameManager game;
        [SerializeField] private ReputationLevelUpUI levelUp;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField] private RectTransform glow;
        [SerializeField] private Image previewImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private TMP_Text noteText;
        [SerializeField] private Button confirmButton;

        private RecipeData shown;
        private Coroutine routine;

        /// <summary>A message is open. Others should wait.</summary>
        public bool IsBusy => shown != null;

        private void Awake() => root.SetActive(false);

        private void OnEnable()
        {
            recipes.RecipeUnlocked += HandleRecipeUnlocked;
            game.ResultClosed += ShowNext;
            // Also raised after loading: a game that was closed before the message was confirmed shows it then.
            game.PhaseChanged += HandlePhaseChanged;
            game.NewGameStarted += Hide;
            levelUp.Closed += ShowNext;
            confirmButton.onClick.AddListener(HandleConfirm);
        }

        private void OnDisable()
        {
            recipes.RecipeUnlocked -= HandleRecipeUnlocked;
            game.ResultClosed -= ShowNext;
            game.PhaseChanged -= HandlePhaseChanged;
            game.NewGameStarted -= Hide;
            levelUp.Closed -= ShowNext;
            confirmButton.onClick.RemoveListener(HandleConfirm);
        }

        // While an order is being finished, the result comes first.
        private void HandleRecipeUnlocked(RecipeData recipe)
        {
            if (!game.IsServing) ShowNext();
        }

        private void HandlePhaseChanged(GamePhase phase) => ShowNext();

        private void HandleConfirm()
        {
            RecipeData confirmed = shown;
            Hide();
            recipes.MarkAnnounced(confirmed);
            ShowNext();
        }

        private void Hide()
        {
            shown = null;
            if (routine != null) StopCoroutine(routine);
            routine = null;
            root.SetActive(false);
            interaction.SetPaused(this, false);
        }

        private void ShowNext()
        {
            if (shown != null || levelUp.IsBusy || game.IsShowingResult) return;
            RecipeData recipe = recipes.GetUnannounced();
            if (recipe == null) return;

            shown = recipe;
            previewImage.sprite = recipe.PreviewImage;
            previewImage.enabled = recipe.PreviewImage != null;
            nameText.text = recipe.DisplayName;
            descriptionText.text = recipe.Description;
            priceText.text = "Giá bán: " + MoneyFormat.Vnd(recipe.SellPrice);
            noteText.text = BuildNote(recipe);

            interaction.SetPaused(this, true);
            interaction.PlaySound(GameSound.RecipeUnlocked);
            root.SetActive(true);
            routine = StartCoroutine(ShowRoutine());
        }

        private string BuildNote(RecipeData recipe)
        {
            string note = recipes.IsOnMenu(recipe) ? "Hôm nay khách bắt đầu gọi món này." : "Từ ngày mai khách sẽ gọi món này.";
            string[] special = recipe.Ingredients.Where(item => item.ingredient != null && item.ingredient.UnlockLevel > 1)
                .Select(item => item.ingredient.InlineName).ToArray();
            return special.Length == 0 ? note : $"{note}\nNhớ mua thêm {string.Join(", ", special)} ở cửa hàng!";
        }

        // The button works from the beginning, so nobody has to wait for the animation.
        private IEnumerator ShowRoutine()
        {
            Transform picture = previewImage.transform;
            picture.localScale = Vector3.zero;
            yield return UITween.Pop(window, 0.8f, 0.22f);
            yield return UITween.Pop(picture, 0.3f, 0.35f);
            yield return UITween.Run(1.5f, t => glow.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI * 3f) * 0.06f));
            routine = null;
        }
    }
}
