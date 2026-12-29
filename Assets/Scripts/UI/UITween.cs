using System;
using System.Collections;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Tiny coroutine tween helpers, so the project needs no third-party tween package.</summary>
    public static class UITween
    {
        /// <summary>Calls <paramref name="step"/> each frame with 0..1 progress, always ending on exactly 1.</summary>
        public static IEnumerator Run(float duration, Action<float> step)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                step(elapsed / duration);
                yield return null;
            }
            step(1f);
        }

        /// <summary>Scales from <paramref name="from"/> to full size with a slight overshoot.</summary>
        public static IEnumerator Pop(Transform target, float from, float duration)
        {
            return Run(duration, t => target.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1f, EaseOutBack(t)));
        }

        /// <summary>Quick scale pulse that returns to full size.</summary>
        public static IEnumerator Punch(Transform target, float strength = 0.12f, float duration = 0.18f)
        {
            return Run(duration, t => target.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * strength));
        }

        /// <summary>Side-to-side tilt used to signal "no". Rotation is safe inside layout groups.</summary>
        public static IEnumerator Shake(Transform target, float degrees = 6f, float duration = 0.3f)
        {
            return Run(duration, t => target.localRotation =
                Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 6f) * degrees * (1f - t)));
        }

        public static float EaseIn(float t) => t * t;

        public static float EaseInOut(float t) => t * t * (3f - 2f * t);

        public static float EaseOutBack(float t)
        {
            const float overshoot = 1.70158f;
            float p = t - 1f;
            return 1f + (overshoot + 1f) * p * p * p + overshoot * p * p;
        }
    }
}
