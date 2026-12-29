using UnityEngine;
using UnityEngine.EventSystems;

namespace BanhMi
{
    /// <summary>
    /// A cooking mechanic that takes over when a matching ingredient is dragged out of the ingredient panel.
    /// </summary>
    public abstract class IngredientDragReceiver : MonoBehaviour
    {
        public abstract bool CanHandle(IngredientData ingredient);

        /// <summary>Shown when the player taps the ingredient instead of dragging it.</summary>
        public abstract string GetHint(IngredientData ingredient);

        /// <summary>Returns false to refuse the drag, for example when stock is empty.</summary>
        public abstract bool BeginIngredientDrag(IngredientData ingredient, PointerEventData pointer);

        public abstract void MoveIngredientDrag(PointerEventData pointer);

        public abstract void EndIngredientDrag(PointerEventData pointer);

        public abstract void CancelIngredientDrag();
    }
}
