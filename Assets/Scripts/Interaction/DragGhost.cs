using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Picture of the carried object. Follows the pointer smoothly, above all other UI.</summary>
    public class DragGhost : MonoBehaviour
    {
        private const float FollowSpeed = 28f;
        private const float LiftScale = 1.12f;

        [SerializeField] private RectTransform layer;
        [SerializeField] private Image image;

        private Vector3 target;
        private Coroutine routine;
        private Action pendingCompletion;

        private void Awake() => image.enabled = false;

        /// <param name="size">Size in world units of <paramref name="sizeReference"/>, so it matches the real object.</param>
        public void Show(Sprite sprite, Vector2 size, Transform sizeReference, Color color, PointerEventData pointer)
        {
            StopMotion();
            SetPose(new Vector2(0.5f, 0.5f), 0f);
            image.sprite = sprite;
            image.color = color;
            image.enabled = true;

            float scale = sizeReference.lossyScale.x / layer.lossyScale.x;
            image.rectTransform.sizeDelta = size * scale;
            image.rectTransform.localScale = Vector3.one * LiftScale;
            Follow(pointer);
            image.rectTransform.position = target;
            routine = StartCoroutine(FollowRoutine());
        }

        /// <summary>Holds the object by another point than its centre, and rotated.</summary>
        public void SetPose(Vector2 pivot, float degrees)
        {
            image.rectTransform.pivot = pivot;
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }

        public void Follow(PointerEventData pointer) => target = UIPointer.ToWorld(layer, pointer);

        public void Hide()
        {
            StopMotion();
            image.enabled = false;
        }

        /// <summary>Glides back to where the object came from, then hides.</summary>
        public void ReturnTo(Vector3 worldPosition, Action completed = null)
        {
            StopMotion();
            pendingCompletion = completed;
            Vector3 start = image.rectTransform.position;
            routine = StartCoroutine(FinishRoutine(0.18f, t =>
                image.rectTransform.position = Vector3.Lerp(start, worldPosition, UITween.EaseInOut(t))));
        }

        /// <summary>Shrinks away on the spot, used when something is thrown out.</summary>
        public void Vanish()
        {
            StopMotion();
            routine = StartCoroutine(FinishRoutine(0.16f, t =>
                image.rectTransform.localScale = Vector3.one * (LiftScale * (1f - t))));
        }

        private IEnumerator FollowRoutine()
        {
            while (true)
            {
                // Frame-rate independent smoothing.
                float blend = 1f - Mathf.Exp(-FollowSpeed * Time.deltaTime);
                image.rectTransform.position = Vector3.Lerp(image.rectTransform.position, target, blend);
                yield return null;
            }
        }

        private IEnumerator FinishRoutine(float duration, Action<float> step)
        {
            yield return UITween.Run(duration, step);
            routine = null;
            image.enabled = false;
            CompletePending();
        }

        private void StopMotion()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            // A new drag may interrupt a return animation; its owner must still get its object back.
            CompletePending();
        }

        private void CompletePending()
        {
            Action completed = pendingCompletion;
            pendingCompletion = null;
            completed?.Invoke();
        }
    }
}
