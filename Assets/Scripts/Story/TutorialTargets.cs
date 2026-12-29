using UnityEngine;

namespace BanhMi
{
    /// <summary>Knows which object on screen belongs to a cooking step.</summary>
    public class TutorialTargets : MonoBehaviour
    {
        [SerializeField] private IngredientCatalog catalog;
        [SerializeField] private IngredientPanelUI ingredients;
        [SerializeField] private KnifeTool knife;
        [SerializeField] private RectTransform wholeBread;
        [SerializeField] private RectTransform oven;
        [SerializeField] private RectTransform sliceBowl;
        [SerializeField] private RectTransform completeButton;
        [SerializeField] private RectTransform money;
        [SerializeField] private RectTransform shop;

        public RectTransform Money => money;
        public RectTransform Shop => shop;

        /// <summary>The object to use for this step, or null when there is nothing to point at.</summary>
        public RectTransform Find(CookingStep step)
        {
            switch (step.Kind)
            {
                case CookingStepKind.PlaceBread: return ingredients.GetButton(catalog.DefaultBread);
                case CookingStepKind.Toast: return wholeBread;
                case CookingStepKind.TakeBreadOut: return oven;
                case CookingStepKind.Spread:
                    return step.Ingredient.Handling == IngredientHandling.SpreadWithKnife
                        ? (RectTransform)knife.transform : ingredients.GetButton(step.Ingredient);
                case CookingStepKind.Place:
                    RectTransform button = ingredients.GetButton(step.Ingredient);
                    // Slices are not in the panel, they wait in the bowl.
                    return button != null ? button : sliceBowl;
                case CookingStepKind.FetchCucumber:
                    foreach (IngredientData ingredient in catalog.Ingredients)
                    {
                        if (ingredient.Handling == IngredientHandling.CutFirst) return ingredients.GetButton(ingredient);
                    }
                    return null;
                case CookingStepKind.Serve: return completeButton;
                default: return null;
            }
        }
    }
}
