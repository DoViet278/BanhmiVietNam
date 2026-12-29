using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Watches the cooking mechanics and tells the player what comes next. It only reads state and never
    /// changes it. The finished sandwich is judged by <see cref="OrderEvaluator"/>.
    /// </summary>
    public class CookingProgressEvaluator : MonoBehaviour
    {
        [SerializeField] private CookingManager cooking;
        [SerializeField] private OrderManager orders;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private BreadToastingController toasting;
        [SerializeField] private SpreadingController spreading;
        [SerializeField] private CucumberCuttingController cutting;
        [SerializeField] private SliceBowl bowl;

        public CookingStep CurrentStep { get; private set; }
        public string NextStep => CurrentStep.Text ?? string.Empty;

        public event Action<string> NextStepChanged;

        private void OnEnable()
        {
            cooking.PortionAdded += HandlePortionChanged;
            cooking.PortionRemoved += HandlePortionChanged;
            cooking.SandwichCompleted += HandleSandwichCompleted;
            orders.OrderStarted += HandleOrderStarted;
            interaction.StationChanged += HandleStationChanged;
            toasting.StateChanged += UpdateNextStep;
            spreading.SpreadChanged += HandleSpreadChanged;
            cutting.BoardChanged += UpdateNextStep;
        }

        private void OnDisable()
        {
            cooking.PortionAdded -= HandlePortionChanged;
            cooking.PortionRemoved -= HandlePortionChanged;
            cooking.SandwichCompleted -= HandleSandwichCompleted;
            orders.OrderStarted -= HandleOrderStarted;
            interaction.StationChanged -= HandleStationChanged;
            toasting.StateChanged -= UpdateNextStep;
            spreading.SpreadChanged -= HandleSpreadChanged;
            cutting.BoardChanged -= UpdateNextStep;
        }

        private void HandleSandwichCompleted()
        {
            SetNextStep(new CookingStep(CookingStepKind.Served, "Bánh mì xong rồi đây!"));
        }

        private void HandlePortionChanged(IngredientData ingredient, int count) => UpdateNextStep();

        private void HandleOrderStarted(OrderData order) => UpdateNextStep();

        private void HandleStationChanged(CookingStation station) => UpdateNextStep();

        private void HandleSpreadChanged(SpreadLayer layer) => UpdateNextStep();

        private void UpdateNextStep()
        {
            if (!cooking.IsLocked) SetNextStep(FindNextStep());
        }

        private void SetNextStep(CookingStep step)
        {
            bool changed = step.Text != NextStep;
            CurrentStep = step;
            if (changed) NextStepChanged?.Invoke(step.Text);
        }

        private CookingStep FindNextStep()
        {
            if (toasting.IsInOven) return DescribeOven();
            if (interaction.Station == CookingStation.Cutting)
            {
                return cutting.HasCucumber
                    ? new CookingStep(CookingStepKind.Cut, "Vuốt xuống theo đường nét đứt")
                    : new CookingStep(CookingStepKind.FetchCucumber, "Kéo dưa leo vào thớt");
            }
            if (!cooking.Sandwich.HasBread) return new CookingStep(CookingStepKind.PlaceBread, "Kéo bánh mì vào khay gỗ");
            if (!toasting.IsReadyForFillings) return new CookingStep(CookingStepKind.Toast, "Kéo bánh mì vào lò nướng");
            return FindMissingFilling() ?? new CookingStep(CookingStepKind.Serve, "Xong! Nhấn Giao bánh");
        }

        private CookingStep DescribeOven()
        {
            switch (toasting.State)
            {
                case BreadState.Toasted: return new CookingStep(CookingStepKind.TakeBreadOut, "Vàng giòn! Kéo bánh về khay gỗ");
                case BreadState.Burnt: return new CookingStep(CookingStepKind.TakeBreadOut, "Cháy rồi! Lấy bánh ra");
                default: return new CookingStep(CookingStepKind.WaitForToast, "Đang nướng… chờ đến vùng xanh");
            }
        }

        private CookingStep? FindMissingFilling()
        {
            RecipeData recipe = orders.CurrentOrder?.Recipe;
            if (recipe == null) return null;

            foreach (RecipeIngredient item in recipe.Ingredients)
            {
                if (item.ingredient == null) continue;

                int count = cooking.Sandwich.GetCount(item.ingredient);
                SpreadLayer layer = spreading.GetLayer(item.ingredient);
                if (layer != null)
                {
                    // Once the player moves on to solid fillings, a thin spread is their choice.
                    bool movedOn = count > 0 && HasPlacedFilling();
                    if (layer.Progress < 1f && !movedOn)
                    {
                        return new CookingStep(CookingStepKind.Spread,
                            $"Phết {item.ingredient.InlineName}: {Mathf.FloorToInt(layer.Progress * 100f)}%", item.ingredient);
                    }
                }
                else if (count < item.quantity)
                {
                    bool needsCutting = item.ingredient == bowl.SliceIngredient && bowl.Slices.Count == 0;
                    return needsCutting
                        ? new CookingStep(CookingStepKind.FetchCucumber, "Cắt dưa leo trên thớt")
                        : new CookingStep(CookingStepKind.Place, $"Thêm {item.ingredient.InlineName}: {count}/{item.quantity}", item.ingredient);
                }
            }
            return null;
        }

        private bool HasPlacedFilling()
        {
            foreach (IngredientData ingredient in cooking.Sandwich.Portions.Keys)
            {
                if (ingredient.Handling == IngredientHandling.Place) return true;
            }
            return false;
        }
    }
}
