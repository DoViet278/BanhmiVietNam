using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BanhMi
{
    /// <summary>
    /// A whole cucumber is dragged onto the board and sliced from its open end by swiping the knife
    /// across it. Where the player swipes decides how thick the slice becomes.
    /// </summary>
    public class CucumberCuttingController : IngredientDragReceiver
    {
        [SerializeField] private GameManager game;
        [SerializeField] private CookingManager cooking;
        [SerializeField] private InventoryManager inventory;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private CuttingSettings settings;
        [SerializeField] private ShopUpgradeManager upgrades;
        [SerializeField] private DragGhost ghost;
        [SerializeField] private CucumberView view;
        [SerializeField] private SliceBowl bowl;
        [SerializeField] private KnifeTool knife;
        [SerializeField] private DragHandle boardHandle;
        [SerializeField] private RectTransform boardZone;
        [SerializeField] private DropHighlight boardHighlight;
        [SerializeField] private Sprite wholeSprite;
        [SerializeField] private Color goodColor = new Color32(0x3C, 0x8E, 0x3A, 0xFF);
        [SerializeField] private Color badColor = new Color32(0xC6, 0x3A, 0x30, 0xFF);

        private SwipeCutDetector detector;
        private IngredientData carried;
        private Vector3 origin;
        private float cutEnd;

        public bool HasCucumber { get; private set; }
        /// <summary>Right end of what is left, in the local space of <see cref="CucumberView.Rect"/>.</summary>
        public float CutEnd => cutEnd;
        public CucumberView View => view;
        /// <summary>A cucumber on the board that still counts as stock, because nothing was cut off yet.</summary>
        public bool HasUncutCucumber => HasCucumber && Mathf.Approximately(cutEnd, view.RightEnd);

        /// <summary>Raised when a cucumber arrives, is cut or is gone.</summary>
        public event Action BoardChanged;

        private void Awake()
        {
            detector = new SwipeCutDetector(view.HalfHeight);
            detector.Crossed += HandleCrossed;
            knife.Handle.Bind(TryBeginKnife, MoveKnife, _ => knife.PutBack(), knife.PutBack);
            // Swiping directly on the board works too: the knife jumps to the finger.
            boardHandle.Bind(TryBeginKnife, MoveKnife, _ => knife.PutBack(), knife.PutBack);
        }

        private void OnEnable() => game.NewGameStarted += ClearBoard;

        private void OnDisable() => game.NewGameStarted -= ClearBoard;

        // ---- bringing a cucumber to the board

        public override bool CanHandle(IngredientData ingredient) => ingredient.Handling == IngredientHandling.CutFirst;

        public override string GetHint(IngredientData ingredient) => $"Kéo {ingredient.InlineName} vào thớt";

        public override bool BeginIngredientDrag(IngredientData ingredient, PointerEventData pointer)
        {
            if (cooking.IsLocked) return false;
            if (HasCucumber)
            {
                interaction.ShowStation(CookingStation.Cutting);
                interaction.ShowHint("Cắt xong quả dưa leo trên thớt đã");
                return false;
            }
            if (inventory.GetQuantity(ingredient) <= 0)
            {
                interaction.ShowHint($"Hết {ingredient.InlineName} rồi! Mua thêm ở cửa hàng nhé");
                return false;
            }

            carried = ingredient;
            origin = pointer.pointerDrag.transform.position;
            interaction.ShowStation(CookingStation.Cutting);
            interaction.PlaySound(CookingSound.PickUp);
            ghost.Show(wholeSprite, view.Rect.rect.size, view.Rect, Color.white, pointer);
            boardHighlight.Show();
            return true;
        }

        public override void MoveIngredientDrag(PointerEventData pointer)
        {
            ghost.Follow(pointer);
            boardHighlight.SetHovered(UIPointer.IsOver(boardZone, pointer));
        }

        public override void EndIngredientDrag(PointerEventData pointer)
        {
            boardHighlight.Hide();
            if (!UIPointer.IsOver(boardZone, pointer) || !inventory.TryConsume(carried))
            {
                ghost.ReturnTo(origin);
                return;
            }

            HasCucumber = true;
            cutEnd = view.RightEnd;
            BoardChanged?.Invoke();
            ghost.ReturnTo(view.Rect.position, ShowCucumber);
            interaction.PlaySound(CookingSound.Place);
            interaction.ShowHint("Vuốt dao cắt ngang quả dưa leo");
        }

        public override void CancelIngredientDrag()
        {
            boardHighlight.Hide();
            ghost.ReturnTo(origin);
        }

        // ---- cutting

        private bool TryBeginKnife(PointerEventData pointer)
        {
            if (!HasCucumber)
            {
                interaction.ShowHint("Kéo dưa leo vào thớt trước đã");
                return false;
            }
            knife.PickUp(pointer);
            detector.Begin(ToCucumber(pointer.pressPosition, pointer));
            detector.MoveTo(UIPointer.ToLocal(view.Rect, pointer));
            return true;
        }

        private void MoveKnife(PointerEventData pointer)
        {
            knife.Follow(pointer);
            detector.MoveTo(UIPointer.ToLocal(view.Rect, pointer));
        }

        private Vector2 ToCucumber(Vector2 screenPoint, PointerEventData pointer)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(view.Rect, screenPoint, pointer.pressEventCamera,
                out Vector2 local);
            return local;
        }

        private void HandleCrossed(float x, float slant)
        {
            // Swipes beside the cucumber are just movement.
            if (!HasCucumber || x >= cutEnd || x <= view.LeftEnd) return;

            float thickness = cutEnd - x;
            if (slant > settings.MaxSlant * upgrades.GetStat(ShopStat.CuttingTolerance)) Reject("Cắt thẳng nhé!");
            else if (thickness < settings.MinThickness) Reject("Mỏng quá!");
            else if (thickness > settings.MaxThickness) Reject("Dày quá!");
            else Cut(x, thickness);
        }

        private void Cut(float x, float thickness)
        {
            Vector3 sliceStart = view.Rect.TransformPoint(new Vector3((x + cutEnd) * 0.5f, 0f));
            cutEnd = x;
            bowl.AddCutSlice(thickness, sliceStart);
            interaction.ReportAction(CookingAction.Cut, bowl.SliceIngredient);
            interaction.PlaySound(CookingSound.Cut);
            view.ShowFeedback(settings.GetQuality(thickness) == CutQuality.Good ? "Lát cắt hoàn hảo!" : "Tốt lắm!", goodColor);

            if (cutEnd - view.LeftEnd > settings.Leftover)
            {
                ShowCucumber();
                BoardChanged?.Invoke();
                return;
            }
            // Only the stem end is left.
            ClearBoard();
            interaction.ShowHint("Cắt xong rồi! Kéo lát dưa từ tô ra nhé");
        }

        private void Reject(string reason)
        {
            interaction.PlaySound(CookingSound.CutMissed);
            view.ShowFeedback(reason, badColor);
        }

        private void ShowCucumber()
        {
            if (HasCucumber) view.Show(cutEnd, cutEnd - settings.IdealThickness);
        }

        private void ClearBoard()
        {
            HasCucumber = false;
            view.Hide();
            BoardChanged?.Invoke();
        }
    }
}
