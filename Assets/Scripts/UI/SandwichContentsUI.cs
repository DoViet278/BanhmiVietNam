using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Lists what is in the sandwich and lets the player take portions back out.</summary>
    public class SandwichContentsUI : MonoBehaviour
    {
        [SerializeField] private CookingManager cooking;
        [SerializeField] private RectTransform itemContainer;
        [SerializeField] private SandwichItemUI itemPrefab;

        private readonly Dictionary<IngredientData, SandwichItemUI> items =
            new Dictionary<IngredientData, SandwichItemUI>();

        private void OnEnable()
        {
            cooking.PortionAdded += HandlePortionChanged;
            cooking.PortionRemoved += HandlePortionChanged;
            cooking.SandwichCleared += HandleSandwichCleared;
        }

        private void OnDisable()
        {
            cooking.PortionAdded -= HandlePortionChanged;
            cooking.PortionRemoved -= HandlePortionChanged;
            cooking.SandwichCleared -= HandleSandwichCleared;
        }

        private void HandlePortionChanged(IngredientData ingredient, int count)
        {
            // One chip per ingredient type; it is kept inactive for reuse when the count hits zero.
            if (!items.TryGetValue(ingredient, out SandwichItemUI item))
            {
                item = Instantiate(itemPrefab, itemContainer);
                item.Setup(ingredient);
                item.RemoveClicked += HandleRemoveClicked;
                items.Add(ingredient, item);
            }

            if (count <= 0)
            {
                item.gameObject.SetActive(false);
                return;
            }

            if (!item.gameObject.activeSelf)
            {
                item.gameObject.SetActive(true);
                item.transform.SetAsLastSibling();
            }
            item.SetCount(count);
        }

        private void HandleSandwichCleared()
        {
            foreach (SandwichItemUI item in items.Values) item.gameObject.SetActive(false);
        }

        private void HandleRemoveClicked(IngredientData ingredient) => cooking.RemoveIngredient(ingredient);
    }
}
