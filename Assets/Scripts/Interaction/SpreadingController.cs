using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BanhMi
{
    /// <summary>
    /// Butter and pate are picked up with the knife and spread along its path; mayonnaise is squeezed
    /// straight from the bottle. One knife load or squeeze is one portion, taken from stock at the
    /// moment it first touches the bread.
    /// </summary>
    public class SpreadingController : IngredientDragReceiver, IQualityDataSource
    {
        private const float SoundInterval = 140f;

        [SerializeField] private CookingManager cooking;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private BreadToastingController toasting;
        [SerializeField] private IngredientPanelUI ingredientPanel;
        [SerializeField] private DragGhost ghost;
        [SerializeField] private KnifeTool knife;
        [SerializeField] private BreadSurface bread;
        [SerializeField] private DropHighlight breadHighlight;
        [SerializeField] private ShopUpgradeManager upgrades;
        [SerializeField] private SpreadLayer[] layers = Array.Empty<SpreadLayer>();

        // What is on the knife or in the squeezed bottle.
        private IngredientData loaded;
        private float remaining;
        private float fullLoad;
        private bool portionTaken;

        // Current gesture.
        private bool usingBottle;
        private IngredientData hoveredIngredient;
        private IngredientData paintedIngredient;
        private Vector2? lastPoint;
        private bool hintShown;
        private float distanceSinceSound;
        private Vector3 bottleOrigin;

        public IngredientData LoadedIngredient => loaded;

        /// <summary>Raised while spreading and when a spread is thinned or cleared.</summary>
        public event Action<SpreadLayer> SpreadChanged;

        private void Awake() => knife.Handle.Bind(BeginKnife, MoveKnife, _ => EndTool(), EndTool);

        private void OnEnable()
        {
            cooking.PortionRemoved += HandlePortionRemoved;
            cooking.SandwichCleared += HandleSandwichCleared;
        }

        private void OnDisable()
        {
            cooking.PortionRemoved -= HandlePortionRemoved;
            cooking.SandwichCleared -= HandleSandwichCleared;
        }

        public SpreadLayer GetLayer(IngredientData ingredient)
        {
            foreach (SpreadLayer layer in layers) if (layer.Ingredient == ingredient) return layer;
            return null;
        }

        public void WriteQualityData(CookingQualityData data)
        {
            data.Spreads = new List<SpreadSample>();
            foreach (SpreadLayer layer in layers)
            {
                data.Spreads.Add(new SpreadSample
                {
                    Ingredient = layer.Ingredient, Coverage = layer.Coverage,
                    Consistency = layer.Consistency, Distribution = layer.Distribution, Thickness = layer.Thickness
                });
            }
        }

        // ---- from the ingredient panel

        public override bool CanHandle(IngredientData ingredient) => ingredient.IsSpread;

        public override string GetHint(IngredientData ingredient)
        {
            return ingredient.Handling == IngredientHandling.Squeeze
                ? $"Kéo {ingredient.InlineName} dọc theo bánh mì"
                : $"Chấm dao vào {ingredient.InlineName} rồi phết lên bánh";
        }

        public override bool BeginIngredientDrag(IngredientData ingredient, PointerEventData pointer)
        {
            if (!toasting.CheckReadyForFillings() || !TryLoad(ingredient)) return false;

            usingBottle = ingredient.Handling == IngredientHandling.Squeeze;
            if (usingBottle)
            {
                knife.SetLoad(Color.clear, 0f);
                bottleOrigin = pointer.pointerDrag.transform.position;
                ghost.Show(ingredient.Icon, new Vector2(170f, 170f), knife.transform, Color.white, pointer);
                // Upside down, held so that the nozzle is at the pointer.
                ghost.SetPose(new Vector2(0.5f, 0.95f), 155f);
                BeginGesture();
            }
            else
            {
                // Dragging butter or pate directly grabs the knife with a load already on it.
                BeginKnife(pointer);
            }
            return true;
        }

        public override void MoveIngredientDrag(PointerEventData pointer)
        {
            if (usingBottle)
            {
                ghost.Follow(pointer);
                Spread(pointer);
            }
            else
            {
                MoveKnife(pointer);
            }
        }

        public override void EndIngredientDrag(PointerEventData pointer) => EndTool();

        public override void CancelIngredientDrag() => EndTool();

        // ---- gesture

        private bool BeginKnife(PointerEventData pointer)
        {
            usingBottle = false;
            if (loaded != null && loaded.Handling == IngredientHandling.Squeeze) Unload();
            hoveredIngredient = ingredientPanel.FindIngredientAt(pointer);
            knife.PickUp(pointer);
            BeginGesture();
            return true;
        }

        private void BeginGesture()
        {
            interaction.ShowStation(CookingStation.Sandwich);
            interaction.PlaySound(GameSound.PickUp);
            lastPoint = null;
            paintedIngredient = null;
            hintShown = false;
            if (toasting.IsReadyForFillings && loaded != null) breadHighlight.Show();
        }

        private void MoveKnife(PointerEventData pointer)
        {
            knife.Follow(pointer);

            // Passing over a spreadable ingredient dips the knife, once per visit.
            IngredientData hovered = ingredientPanel.FindIngredientAt(pointer);
            if (hovered != hoveredIngredient)
            {
                hoveredIngredient = hovered;
                if (hovered != null && hovered.Handling == IngredientHandling.SpreadWithKnife && TryLoad(hovered)
                    && toasting.IsReadyForFillings)
                {
                    breadHighlight.Show();
                }
            }
            Spread(pointer);
        }

        private void EndTool()
        {
            breadHighlight.Hide();
            lastPoint = null;
            if (usingBottle)
            {
                ghost.ReturnTo(bottleOrigin);
                Unload();
                usingBottle = false;
            }
            else
            {
                // What is left on the blade stays there for the next stroke.
                knife.PutBack();
            }
            if (paintedIngredient != null) interaction.ReportAction(CookingAction.Spread, paintedIngredient);
            paintedIngredient = null;
        }

        private bool TryLoad(IngredientData ingredient)
        {
            bool alreadyFull = loaded == ingredient && !portionTaken;
            if (alreadyFull) return true;
            if (cooking.CheckAdd(ingredient) != CookingResult.Success) return false;

            loaded = ingredient;
            fullLoad = ingredient.Spread.loadLength * upgrades.GetStat(ShopStat.SpreadLength);
            remaining = fullLoad;
            portionTaken = false;
            knife.SetLoad(ingredient.Spread.color, 1f);
            ingredientPanel.PlayAccepted(ingredient);
            interaction.PlaySound(GameSound.KnifeLoad);
            return true;
        }

        private void Unload()
        {
            loaded = null;
            remaining = 0f;
            portionTaken = false;
            knife.SetLoad(Color.clear, 0f);
        }

        private void Spread(PointerEventData pointer)
        {
            Vector2 point = UIPointer.ToLocal(bread.Rect, pointer);
            if (!bread.Contains(point))
            {
                // Finish the stroke up to the edge; the mask cuts off whatever falls outside.
                if (lastPoint.HasValue && loaded != null) Paint(lastPoint.Value, point);
                lastPoint = null;
                breadHighlight.SetHovered(false);
                return;
            }

            breadHighlight.SetHovered(true);
            if (!CanSpreadHere()) return;
            Paint(lastPoint ?? point, point);
            lastPoint = point;
        }

        private bool CanSpreadHere()
        {
            if (loaded != null && toasting.IsReadyForFillings) return true;
            if (hintShown) return false;

            hintShown = true;
            if (toasting.CheckReadyForFillings()) interaction.ShowHint("Chấm dao vào bơ hoặc pate trước đã");
            return false;
        }

        private void Paint(Vector2 from, Vector2 to)
        {
            if (!portionTaken)
            {
                if (cooking.AddIngredient(loaded) != CookingResult.Success)
                {
                    Unload();
                    return;
                }
                portionTaken = true;
            }

            float distance = Vector2.Distance(from, to);
            if (distance > remaining) to = Vector2.Lerp(from, to, remaining / distance);
            distance = Mathf.Min(distance, remaining);

            SpreadLayer layer = GetLayer(loaded);
            layer.Stroke(from, to);
            paintedIngredient = loaded;
            SpreadChanged?.Invoke(layer);
            PlaySpreadSound(distance);

            remaining -= distance;
            if (remaining > 0f)
            {
                if (!usingBottle) knife.SetLoad(loaded.Spread.color, remaining / fullLoad);
                return;
            }

            if (layer.Progress < 1f)
            {
                interaction.ShowHint(usingBottle ? "Bóp thêm lần nữa nếu cần" : $"Chấm dao lần nữa để lấy thêm {loaded.InlineName}");
            }
            breadHighlight.Hide();
            Unload();
        }

        private void PlaySpreadSound(float distance)
        {
            distanceSinceSound += distance;
            if (distanceSinceSound < SoundInterval) return;
            distanceSinceSound = 0f;
            interaction.PlaySound(usingBottle ? GameSound.SqueezeSauce : GameSound.Spread);
        }

        // ---- sandwich changes

        private void HandlePortionRemoved(IngredientData ingredient, int count)
        {
            SpreadLayer layer = GetLayer(ingredient);
            if (layer == null) return;

            // Taking away one of several portions thins the layer proportionally.
            layer.Scale(count / (count + 1f));
            if (loaded == ingredient && portionTaken) Unload();
            SpreadChanged?.Invoke(layer);
        }

        private void HandleSandwichCleared()
        {
            Unload();
            foreach (SpreadLayer layer in layers)
            {
                layer.Scale(0f);
                SpreadChanged?.Invoke(layer);
            }
        }
    }
}
