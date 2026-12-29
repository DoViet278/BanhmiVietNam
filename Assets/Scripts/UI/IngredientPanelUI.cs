using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Builds one button per catalog ingredient and forwards its drags to the cooking mechanics.</summary>
    public class IngredientPanelUI : MonoBehaviour
    {
        [SerializeField] private IngredientCatalog catalog;
        [SerializeField] private CookingManager cooking;
        [SerializeField] private BusinessProgressionManager progression;
        [SerializeField] private InventoryManager inventory;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private DragCoordinator drags;
        [SerializeField] private RectTransform buttonContainer;
        [SerializeField] private IngredientButtonUI buttonPrefab;

        private const int Rows = 2;
        private const float NarrowSpacing = 7f;

        private readonly Dictionary<IngredientData, IngredientButtonUI> buttons =
            new Dictionary<IngredientData, IngredientButtonUI>();
        private GridLayoutGroup grid;
        private int normalColumns;
        private float normalWidth;
        private float normalSpacing;

        private void Awake()
        {
            grid = buttonContainer.GetComponent<GridLayoutGroup>();
            normalColumns = grid.constraintCount;
            normalWidth = grid.cellSize.x;
            normalSpacing = grid.spacing.x;

            foreach (IngredientData ingredient in catalog.Ingredients)
            {
                if (ingredient == null || buttons.ContainsKey(ingredient)) continue;

                IngredientButtonUI button = Instantiate(buttonPrefab, buttonContainer);
                button.Setup(ingredient);
                BindDrag(button, ingredient);
                button.Clicked += HandleButtonClicked;
                buttons.Add(ingredient, button);
            }
        }

        private void OnEnable()
        {
            inventory.QuantityChanged += HandleQuantityChanged;
            cooking.PortionAdded += HandlePortionChanged;
            cooking.PortionRemoved += HandlePortionChanged;
            cooking.SandwichCleared += HandleSandwichCleared;
            progression.Changed += HandleProgressionChanged;
        }

        private void OnDisable()
        {
            inventory.QuantityChanged -= HandleQuantityChanged;
            cooking.PortionAdded -= HandlePortionChanged;
            cooking.PortionRemoved -= HandlePortionChanged;
            cooking.SandwichCleared -= HandleSandwichCleared;
            progression.Changed -= HandleProgressionChanged;
        }

        /// <summary>The ingredient whose button is under the pointer, or null.</summary>
        public IngredientData FindIngredientAt(PointerEventData pointer)
        {
            foreach (KeyValuePair<IngredientData, IngredientButtonUI> entry in buttons)
            {
                if (UIPointer.IsOver((RectTransform)entry.Value.transform, pointer)) return entry.Key;
            }
            return null;
        }

        public RectTransform GetButton(IngredientData ingredient)
        {
            return ingredient != null && buttons.TryGetValue(ingredient, out IngredientButtonUI button)
                ? (RectTransform)button.transform : null;
        }

        public void PlayAccepted(IngredientData ingredient)
        {
            if (buttons.TryGetValue(ingredient, out IngredientButtonUI button)) button.PlayAccepted();
        }

        private void BindDrag(IngredientButtonUI button, IngredientData ingredient)
        {
            button.DragHandle.SetCoordinator(drags);
            button.DragHandle.Bind(pointer => TryBeginDrag(button, ingredient, pointer),
                interaction.MoveIngredientDrag, interaction.EndIngredientDrag, interaction.CancelIngredientDrag);
        }

        private bool TryBeginDrag(IngredientButtonUI button, IngredientData ingredient, PointerEventData pointer)
        {
            bool accepted = interaction.BeginIngredientDrag(ingredient, pointer);
            if (accepted) button.PlayAccepted();
            else button.PlayRejected();
            return accepted;
        }

        private void HandleButtonClicked(IngredientData ingredient)
        {
            buttons[ingredient].PlayAccepted();
            interaction.ShowTapHint(ingredient);
        }

        private void HandleQuantityChanged(IngredientData ingredient, int quantity)
        {
            if (buttons.TryGetValue(ingredient, out IngredientButtonUI button)) button.SetStock(quantity);
        }

        private void HandlePortionChanged(IngredientData ingredient, int count)
        {
            if (buttons.TryGetValue(ingredient, out IngredientButtonUI button)) button.SetUsed(count);
        }

        private void HandleProgressionChanged()
        {
            int visible = 0;
            foreach (KeyValuePair<IngredientData, IngredientButtonUI> entry in buttons)
            {
                bool unlocked = progression.IsUnlocked(entry.Key);
                entry.Value.gameObject.SetActive(unlocked);
                if (unlocked) visible++;
            }
            FitColumns(visible);
        }

        /// <summary>New ingredients make the buttons narrower, so the panel always keeps its two rows.</summary>
        private void FitColumns(int visible)
        {
            int columns = Mathf.Max(normalColumns, Mathf.CeilToInt(visible / (float)Rows));
            float spacing = columns > normalColumns ? NarrowSpacing : normalSpacing;
            float total = normalColumns * normalWidth + (normalColumns - 1) * normalSpacing;
            grid.constraintCount = columns;
            grid.spacing = new Vector2(spacing, grid.spacing.y);
            grid.cellSize = new Vector2((total - (columns - 1) * spacing) / columns, grid.cellSize.y);
        }

        private void HandleSandwichCleared()
        {
            foreach (IngredientButtonUI button in buttons.Values) button.SetUsed(0);
        }
    }
}
