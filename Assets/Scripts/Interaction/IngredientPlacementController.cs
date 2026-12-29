using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BanhMi
{
    /// <summary>
    /// Places ingredients exactly where the player lets go of them, and lets the player move them
    /// around or drag them off the bread. Stock and portion rules stay in <see cref="CookingManager"/>.
    /// </summary>
    public class IngredientPlacementController : IngredientDragReceiver, IQualityDataSource
    {
        [SerializeField] private CookingManager cooking;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private DragCoordinator drags;
        [SerializeField] private BreadToastingController toasting;
        [SerializeField] private DragGhost ghost;
        [SerializeField] private BreadSurface bread;
        [SerializeField] private DropHighlight breadHighlight;
        [SerializeField] private RectTransform pieceContainer;
        [SerializeField] private SandwichPiece piecePrefab;
        [SerializeField, Min(0f), Tooltip("How far the centre of a piece must stay from the bread edge.")]
        private float edgeMargin = 16f;
        [SerializeField, Range(0f, 45f)] private float randomTilt = 14f;

        // In drawing order: the last piece lies on top.
        private readonly List<SandwichPiece> pieces = new List<SandwichPiece>();
        private IngredientData carried;
        private SandwichPiece carriedPiece;
        private Vector3 origin;

        public IReadOnlyList<SandwichPiece> Pieces => pieces;

        public void WriteQualityData(CookingQualityData data)
        {
            data.BreadWidth = bread.Rect.rect.width;
            data.Pieces = new List<PlacedPiece>();
            foreach (SandwichPiece piece in pieces)
            {
                data.Pieces.Add(new PlacedPiece
                {
                    Ingredient = piece.Ingredient, Position = piece.Rect.anchoredPosition, InsideShare = GetInsideShare(piece)
                });
            }
        }

        /// <summary>Tests a grid of points on the piece against the outline of the bread.</summary>
        private float GetInsideShare(SandwichPiece piece)
        {
            const int steps = 5;
            Vector2 size = piece.Rect.rect.size;
            Quaternion rotation = piece.Rect.localRotation;
            int inside = 0;
            for (int x = 0; x < steps; x++)
            {
                for (int y = 0; y < steps; y++)
                {
                    var offset = new Vector2(((x + 0.5f) / steps - 0.5f) * size.x, ((y + 0.5f) / steps - 0.5f) * size.y);
                    // The container has the same place and size as the bread face.
                    if (bread.Contains(piece.Rect.anchoredPosition + (Vector2)(rotation * offset))) inside++;
                }
            }
            return inside / (float)(steps * steps);
        }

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

        public override bool CanHandle(IngredientData ingredient) => ingredient.Handling == IngredientHandling.Place;

        public override string GetHint(IngredientData ingredient) => $"Kéo {ingredient.InlineName} lên bánh mì";

        public override bool BeginIngredientDrag(IngredientData ingredient, PointerEventData pointer)
        {
            if (!toasting.CheckReadyForFillings()) return false;
            if (cooking.CheckAdd(ingredient) != CookingResult.Success) return false;

            carried = ingredient;
            carriedPiece = null;
            origin = pointer.pointerDrag != null ? pointer.pointerDrag.transform.position : Vector3.zero;
            BeginCarry(pointer);
            return true;
        }

        public override void MoveIngredientDrag(PointerEventData pointer)
        {
            ghost.Follow(pointer);
            breadHighlight.SetHovered(IsOverBread(pointer, out _));
        }

        public override void EndIngredientDrag(PointerEventData pointer)
        {
            breadHighlight.Hide();
            if (IsOverBread(pointer, out Vector2 position) && cooking.AddIngredient(carried) == CookingResult.Success)
            {
                ghost.Hide();
                SpawnPiece(carried, position);
                interaction.PlaySound(CookingSound.Place);
                interaction.ReportAction(CookingAction.Place, carried);
            }
            else
            {
                ghost.ReturnTo(origin);
            }
            carried = null;
        }

        public override void CancelIngredientDrag()
        {
            breadHighlight.Hide();
            ghost.ReturnTo(origin);
            carried = null;
        }

        // ---- pieces already on the bread

        private bool TryBeginPieceDrag(SandwichPiece piece, PointerEventData pointer)
        {
            if (cooking.IsLocked) return false;

            carried = piece.Ingredient;
            carriedPiece = piece;
            origin = piece.transform.position;
            piece.SetVisible(false);
            BeginCarry(pointer);
            return true;
        }

        private void EndPieceDrag(PointerEventData pointer)
        {
            SandwichPiece piece = carriedPiece;
            carriedPiece = null;
            breadHighlight.Hide();
            if (piece == null) return;

            if (IsOverBread(pointer, out Vector2 position))
            {
                ghost.Hide();
                pieces.Remove(piece);
                pieces.Add(piece);
                piece.PlaceAt(position, RandomTilt());
                interaction.PlaySound(CookingSound.Place);
                interaction.ReportAction(CookingAction.Place, carried);
                return;
            }

            // Dropped off the bread: take it out of the sandwich and return it to stock.
            ghost.Vanish();
            IngredientData ingredient = piece.Ingredient;
            DestroyPiece(piece);
            cooking.RemoveIngredient(ingredient);
            interaction.PlaySound(CookingSound.Remove);
        }

        private void CancelPieceDrag()
        {
            SandwichPiece piece = carriedPiece;
            carriedPiece = null;
            breadHighlight.Hide();
            ghost.ReturnTo(origin, () =>
            {
                if (piece != null) piece.SetVisible(true);
            });
        }

        // ---- shared

        private void BeginCarry(PointerEventData pointer)
        {
            interaction.ShowStation(CookingStation.Sandwich);
            Sprite sprite = carried.LayerSprite;
            ghost.Show(sprite, sprite.rect.size * carried.LayerScale, pieceContainer, Color.white, pointer);
            breadHighlight.Show();
            interaction.PlaySound(CookingSound.PickUp);
        }

        private bool IsOverBread(PointerEventData pointer, out Vector2 containerPosition)
        {
            containerPosition = UIPointer.ToLocal(pieceContainer, pointer);
            return bread.Contains(UIPointer.ToLocal(bread.Rect, pointer), edgeMargin);
        }

        private void SpawnPiece(IngredientData ingredient, Vector2 position)
        {
            SandwichPiece piece = Instantiate(piecePrefab, pieceContainer);
            piece.Setup(ingredient, drags, TryBeginPieceDrag, MoveIngredientDrag, EndPieceDrag, CancelPieceDrag);
            piece.PlaceAt(position, RandomTilt());
            pieces.Add(piece);
        }

        private float RandomTilt() => Random.Range(-randomTilt, randomTilt);

        // Also covers removal from the contents strip: drop the newest pieces until the counts agree.
        private void HandlePortionRemoved(IngredientData ingredient, int count)
        {
            int extra = -count;
            foreach (SandwichPiece piece in pieces) if (piece.Ingredient == ingredient) extra++;

            for (int i = pieces.Count - 1; i >= 0 && extra > 0; i--)
            {
                if (pieces[i].Ingredient != ingredient) continue;
                DestroyPiece(pieces[i]);
                extra--;
            }
        }

        private void HandleSandwichCleared()
        {
            for (int i = pieces.Count - 1; i >= 0; i--) DestroyPiece(pieces[i]);
        }

        private void DestroyPiece(SandwichPiece piece)
        {
            pieces.Remove(piece);
            Destroy(piece.gameObject);
        }
    }
}
