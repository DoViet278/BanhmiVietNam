using System.Collections;
using UnityEngine;

namespace BanhMi
{
    /// <summary>One slice as cut by the player. The rim shows how thick it is.</summary>
    public class CucumberSlice : MonoBehaviour
    {
        private const float RimPerThickness = 0.28f;

        [SerializeField] private RectTransform rect;
        [SerializeField] private RectTransform rim;

        private Coroutine motion;

        public float Thickness { get; private set; }

        public void Setup(float thickness)
        {
            Thickness = thickness;
            rim.anchoredPosition = Vector2.down * (thickness * RimPerThickness);
        }

        public void SetRestPose(Vector2 position, float degrees)
        {
            StopMotion();
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, degrees);
            rect.localScale = Vector3.one;
        }

        /// <summary>Falls over on the board, then hops to its place in the bowl.</summary>
        public void FlyFrom(Vector3 worldStart, Vector2 restPosition, float degrees)
        {
            StopMotion();
            rect.position = worldStart;
            Vector2 start = rect.anchoredPosition;
            motion = StartCoroutine(FlyRoutine(start, restPosition, degrees));
        }

        private IEnumerator FlyRoutine(Vector2 start, Vector2 end, float degrees)
        {
            Vector2 fallen = start + new Vector2(46f, -14f);
            yield return UITween.Run(0.14f, t =>
            {
                rect.anchoredPosition = Vector2.Lerp(start, fallen, t);
                rect.localRotation = Quaternion.Euler(0f, 0f, -40f * t);
                rect.localScale = new Vector3(Mathf.Lerp(0.4f, 1.15f, t), 1.15f, 1f);
            });
            yield return new WaitForSeconds(0.1f);
            yield return UITween.Run(0.32f, t =>
            {
                float eased = UITween.EaseInOut(t);
                rect.anchoredPosition = Vector2.Lerp(fallen, end, eased) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 90f);
                rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-40f, degrees, eased));
                rect.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, eased);
            });
            SetRestPose(end, degrees);
        }

        private void StopMotion()
        {
            if (motion != null) StopCoroutine(motion);
            motion = null;
        }
    }
}
