using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>A knife carried by its tip. Shows what is on the blade and returns to its rest.</summary>
    public class KnifeTool : MonoBehaviour
    {
        [SerializeField] private DragHandle handle;
        [SerializeField] private RectTransform knife;
        [SerializeField, Tooltip("Optional: butter or pate on the blade.")] private Image load;
        [SerializeField] private RectTransform dragLayer;
        [SerializeField] private float carriedAngle = -38f;
        [SerializeField, Min(0.1f)] private float carriedScale = 0.95f;

        private Transform rest;
        private Vector2 restPosition;
        private Quaternion restRotation;
        private Vector3 restScale;
        private Coroutine returnRoutine;

        public DragHandle Handle => handle;

        private void Awake()
        {
            rest = knife.parent;
            restPosition = knife.anchoredPosition;
            restRotation = knife.localRotation;
            restScale = knife.localScale;
            SetLoad(Color.clear, 0f);
        }

        public void PickUp(PointerEventData pointer)
        {
            if (returnRoutine != null) StopCoroutine(returnRoutine);
            returnRoutine = null;
            // Above the ingredient panel, where the knife is dipped.
            knife.SetParent(dragLayer, true);
            knife.localRotation = Quaternion.Euler(0f, 0f, carriedAngle);
            knife.localScale = Vector3.one * carriedScale;
            Follow(pointer);
        }

        // Follows exactly, without smoothing: the trail has to appear right under the tip.
        public void Follow(PointerEventData pointer) => knife.position = UIPointer.ToWorld(dragLayer, pointer);

        public void PutBack()
        {
            if (returnRoutine != null) StopCoroutine(returnRoutine);
            returnRoutine = StartCoroutine(PutBackRoutine());
        }

        /// <param name="amount">0..1, how much is left on the blade.</param>
        public void SetLoad(Color color, float amount)
        {
            if (load == null) return;
            load.enabled = amount > 0f;
            load.color = color;
            load.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1f, amount);
        }

        private IEnumerator PutBackRoutine()
        {
            knife.SetParent(rest, true);
            Vector2 position = knife.anchoredPosition;
            Quaternion rotation = knife.localRotation;
            Vector3 scale = knife.localScale;
            yield return UITween.Run(0.18f, t =>
            {
                float eased = UITween.EaseInOut(t);
                knife.anchoredPosition = Vector2.Lerp(position, restPosition, eased);
                knife.localRotation = Quaternion.Slerp(rotation, restRotation, eased);
                knife.localScale = Vector3.Lerp(scale, restScale, eased);
            });
            returnRoutine = null;
        }
    }
}
