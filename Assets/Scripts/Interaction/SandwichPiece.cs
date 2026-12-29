using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>One ingredient lying on the bread. Can be picked up again.</summary>
    public class SandwichPiece : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private DragHandle handle;

        private Coroutine animationRoutine;

        public IngredientData Ingredient { get; private set; }
        public RectTransform Rect => image.rectTransform;
        public Image Image => image;

        public void Setup(IngredientData ingredient, DragCoordinator coordinator,
            Func<SandwichPiece, PointerEventData, bool> tryBegin, Action<PointerEventData> moved,
            Action<PointerEventData> ended, Action cancelled)
        {
            Ingredient = ingredient;
            name = "Piece_" + ingredient.Id;
            image.sprite = ingredient.LayerSprite;
            image.SetNativeSize();
            Rect.sizeDelta *= ingredient.LayerScale;
            handle.SetCoordinator(coordinator);
            handle.Bind(pointer => tryBegin(this, pointer), moved, ended, cancelled);
        }

        public void PlaceAt(Vector2 localPosition, float degrees)
        {
            Rect.anchoredPosition = localPosition;
            Rect.localRotation = Quaternion.Euler(0f, 0f, degrees);
            transform.SetAsLastSibling();
            SetVisible(true);
            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = StartCoroutine(LandRoutine());
        }

        /// <summary>Hidden while its ghost is being dragged.</summary>
        public void SetVisible(bool visible) => image.enabled = visible;

        private IEnumerator LandRoutine()
        {
            yield return UITween.Run(0.2f, t =>
            {
                float squash = Mathf.Sin(t * Mathf.PI) * 0.22f;
                Rect.localScale = new Vector3(1f + squash, 1f - squash, 1f);
            });
            animationRoutine = null;
        }
    }
}
