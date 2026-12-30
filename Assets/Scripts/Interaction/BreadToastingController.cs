using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BanhMi
{
    /// <summary>
    /// Follows the baguette from board to oven and back. Heating time decides its state; once it has
    /// been in the oven it is served cut open, ready for fillings.
    /// </summary>
    public class BreadToastingController : IngredientDragReceiver, IQualityDataSource
    {
        private enum Location { None, Board, Oven }

        [SerializeField] private CookingManager cooking;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private ToastSettings settings;
        [SerializeField] private ShopUpgradeManager upgrades;
        [SerializeField] private DragGhost ghost;

        [Header("Board")]
        [SerializeField] private SandwichView view;
        [SerializeField] private DragHandle boardHandle;
        [SerializeField] private RectTransform boardZone;
        [SerializeField] private DropHighlight boardHighlight;
        [SerializeField] private Sprite breadSprite;

        [Header("Oven")]
        [SerializeField] private OvenView oven;
        [SerializeField] private DragHandle ovenHandle;
        [SerializeField] private RectTransform ovenZone;
        [SerializeField] private DropHighlight ovenHighlight;

        private Location location;
        private Coroutine heatingRoutine;
        private IngredientData newBread;
        private Vector3 newBreadOrigin;

        public float HeatedSeconds { get; private set; }
        public BreadState State { get; private set; }
        public bool IsInOven => location == Location.Oven;
        public bool IsReadyForFillings => location == Location.Board && HeatedSeconds > 0f;

        public event Action StateChanged;

        private void Awake()
        {
            oven.SetZones(settings.ToastedAfter / settings.Maximum, settings.BurntAfter / settings.Maximum);
            boardHandle.Bind(TryBeginFromBoard, MoveBread, EndFromBoard, CancelFromBoard);
            ovenHandle.Bind(TryBeginFromOven, MoveBread, EndFromOven, CancelFromOven);
        }

        private void OnEnable()
        {
            cooking.PortionAdded += HandlePortionAdded;
            cooking.PortionRemoved += HandlePortionRemoved;
            cooking.SandwichCleared += ClearBread;
        }

        private void OnDisable()
        {
            cooking.PortionAdded -= HandlePortionAdded;
            cooking.PortionRemoved -= HandlePortionRemoved;
            cooking.SandwichCleared -= ClearBread;
        }

        public void WriteQualityData(CookingQualityData data) => data.HeatedSeconds = HeatedSeconds;

        /// <summary>Tells the player what to do when the bread cannot take fillings yet.</summary>
        public bool CheckReadyForFillings()
        {
            if (IsReadyForFillings) return true;
            interaction.ShowHint(location == Location.Oven ? "Lấy bánh mì ra khỏi lò trước đã"
                : location == Location.Board ? "Nướng bánh mì trong lò trước đã" : "Đặt bánh mì lên khay gỗ trước đã");
            return false;
        }

        // ---- a new baguette from the ingredient panel

        public override bool CanHandle(IngredientData ingredient) => ingredient.Handling == IngredientHandling.Bread;

        public override string GetHint(IngredientData ingredient) => "Kéo bánh mì vào khay gỗ hoặc lò nướng";

        public override bool BeginIngredientDrag(IngredientData ingredient, PointerEventData pointer)
        {
            if (cooking.CheckAdd(ingredient) != CookingResult.Success) return false;
            newBread = ingredient;
            newBreadOrigin = pointer.pointerDrag.transform.position;
            HeatedSeconds = 0f;
            BeginCarry(pointer);
            return true;
        }

        public override void MoveIngredientDrag(PointerEventData pointer) => MoveBread(pointer);

        public override void EndIngredientDrag(PointerEventData pointer)
        {
            HideHighlights();
            bool toOven = UIPointer.IsOver(ovenZone, pointer);
            if (!toOven && !UIPointer.IsOver(boardZone, pointer))
            {
                ghost.ReturnTo(newBreadOrigin);
                return;
            }

            ghost.Hide();
            if (cooking.AddIngredient(newBread) == CookingResult.Success && toOven) PutInOven();
        }

        public override void CancelIngredientDrag()
        {
            HideHighlights();
            ghost.ReturnTo(newBreadOrigin);
        }

        // ---- board to oven

        private bool TryBeginFromBoard(PointerEventData pointer)
        {
            if (location != Location.Board) return false;
            if (cooking.Sandwich.FillingCount > 0)
            {
                interaction.ShowHint("Trong bánh đã có nhân rồi");
                return false;
            }
            view.HideBread(false);
            BeginCarry(pointer);
            return true;
        }

        private void EndFromBoard(PointerEventData pointer)
        {
            HideHighlights();
            if (UIPointer.IsOver(ovenZone, pointer))
            {
                ghost.Hide();
                PutInOven();
            }
            else
            {
                ReturnToBoard();
            }
        }

        private void CancelFromBoard()
        {
            HideHighlights();
            ReturnToBoard();
        }

        private void ReturnToBoard()
        {
            ghost.ReturnTo(boardZone.position, () =>
            {
                if (location == Location.Board) ShowOnBoard();
            });
        }

        // ---- oven to board

        private bool TryBeginFromOven(PointerEventData pointer)
        {
            if (location != Location.Oven) return false;
            // Out of the heat while carried, so a slow drag never burns the bread.
            StopHeating();
            oven.SetBreadTaken();
            BeginCarry(pointer);
            return true;
        }

        private void EndFromOven(PointerEventData pointer)
        {
            HideHighlights();
            if (!UIPointer.IsOver(boardZone, pointer))
            {
                ReturnToOven();
                return;
            }

            ghost.Hide();
            oven.SetEmpty();
            location = Location.Board;
            ShowOnBoard();
            interaction.PlaySound(GameSound.Place);
            RefreshState(true);
            interaction.ReportAction(CookingAction.Toast, null);
        }

        private void CancelFromOven()
        {
            HideHighlights();
            ReturnToOven();
        }

        private void ReturnToOven()
        {
            ghost.ReturnTo(ovenZone.position, () =>
            {
                if (location == Location.Oven) StartHeating();
            });
        }

        // ---- shared

        private void BeginCarry(PointerEventData pointer)
        {
            interaction.ShowStation(CookingStation.Sandwich);
            ghost.Show(breadSprite, breadSprite.rect.size * 0.5f, boardHandle.transform,
                settings.GetCrustColor(HeatedSeconds), pointer);
            if (location != Location.Oven) ovenHighlight.Show();
            if (location != Location.Board) boardHighlight.Show();
            interaction.PlaySound(GameSound.PickUp);
        }

        private void MoveBread(PointerEventData pointer)
        {
            ghost.Follow(pointer);
            ovenHighlight.SetHovered(UIPointer.IsOver(ovenZone, pointer));
            boardHighlight.SetHovered(UIPointer.IsOver(boardZone, pointer));
        }

        private void HideHighlights()
        {
            ovenHighlight.Hide();
            boardHighlight.Hide();
        }

        private void PutInOven()
        {
            location = Location.Oven;
            view.HideBread(false);
            StartHeating();
            interaction.PlaySound(GameSound.OvenStart);
            RefreshState(true);
        }

        private void StartHeating()
        {
            StopHeating();
            heatingRoutine = StartCoroutine(HeatRoutine());
        }

        private void StopHeating()
        {
            if (heatingRoutine != null) StopCoroutine(heatingRoutine);
            heatingRoutine = null;
            oven.StopSmoke();
            interaction.SetOvenSound(false);
        }

        private IEnumerator HeatRoutine()
        {
            if (State == BreadState.Burnt) oven.StartSmoke();
            while (true)
            {
                oven.SetHeating(HeatedSeconds / settings.Maximum, settings.GetCrustColor(HeatedSeconds));
                interaction.SetOvenSound(!interaction.IsPaused);
                yield return null;
                if (interaction.IsPaused) continue;
                // A better oven browns faster and then burns later. How the bread is judged does not change.
                float speed = HeatedSeconds < settings.ToastedAfter
                    ? upgrades.GetStat(ShopStat.ToastingSpeed)
                    : 1f / upgrades.GetStat(ShopStat.GoldenTime);
                HeatedSeconds = Mathf.Min(HeatedSeconds + Time.deltaTime * speed, settings.Maximum);
                RefreshState(false);
            }
        }

        private void RefreshState(bool forceNotify)
        {
            BreadState previous = State;
            State = settings.GetState(HeatedSeconds, location == Location.Oven);
            if (State == previous && !forceNotify) return;

            if (State != previous && State == BreadState.Toasted)
            {
                interaction.PlaySound(GameSound.ToastReady);
                interaction.ShowHint("Vàng giòn rồi! Lấy bánh ra thôi");
            }
            else if (State != previous && State == BreadState.Burnt)
            {
                oven.StartSmoke();
                interaction.PlaySound(GameSound.ToastBurnt);
                interaction.ShowHint("Ôi không, bánh mì đang cháy!");
            }
            StateChanged?.Invoke();
        }

        private void ShowOnBoard()
        {
            view.SetBreadColors(settings.GetCrustColor(HeatedSeconds), settings.GetCrumbColor(HeatedSeconds));
            if (HeatedSeconds > 0f) view.ShowOpenBread();
            else view.ShowWholeBread();
        }

        private void HandlePortionAdded(IngredientData ingredient, int count)
        {
            if (!ingredient.IsBread) return;
            HeatedSeconds = 0f;
            location = Location.Board;
            ShowOnBoard();
            RefreshState(true);
        }

        private void HandlePortionRemoved(IngredientData ingredient, int count)
        {
            if (ingredient.IsBread) ClearBread();
        }

        private void ClearBread()
        {
            StopHeating();
            location = Location.None;
            HeatedSeconds = 0f;
            State = BreadState.Raw;
            view.HideBread(true);
            oven.SetEmpty();
            StateChanged?.Invoke();
        }
    }
}
