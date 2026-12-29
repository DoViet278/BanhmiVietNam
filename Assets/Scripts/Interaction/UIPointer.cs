using UnityEngine;
using UnityEngine.EventSystems;

namespace BanhMi
{
    /// <summary>Pointer position conversions that work for any canvas render mode.</summary>
    public static class UIPointer
    {
        public static Vector2 ToLocal(RectTransform rect, PointerEventData pointer)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, pointer.position,
                pointer.pressEventCamera, out Vector2 local);
            return local;
        }

        public static Vector3 ToWorld(RectTransform rect, PointerEventData pointer)
        {
            RectTransformUtility.ScreenPointToWorldPointInRectangle(rect, pointer.position,
                pointer.pressEventCamera, out Vector3 world);
            return world;
        }

        public static bool IsOver(RectTransform rect, PointerEventData pointer)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(rect, pointer.position, pointer.pressEventCamera);
        }
    }
}
